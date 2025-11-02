using System.Text;
using CascadeDeleteScriptGenerator.Models;

namespace CascadeDeleteScriptGenerator.Generators
{
    /// <summary>
    /// Genera scripts MongoDB (JavaScript) para eliminar datos en cascada
    /// </summary>
    public class MongoDbScriptGenerator
    {
        private readonly ScriptGenerationOptions _options;

        public MongoDbScriptGenerator(ScriptGenerationOptions options)
        {
            _options = options ?? throw new ArgumentNullException(nameof(options));
        }

        /// <summary>
        /// Genera el script completo según el escenario seleccionado
        /// </summary>
        public string GenerateScript(TableMetadata headerCollection, Dictionary<string, TableMetadata> allCollections)
        {
            var sb = new StringBuilder();

            if (_options.IncludeComments)
            {
                sb.AppendLine("// ================================================================");
                sb.AppendLine($"// Script generado: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
                sb.AppendLine($"// Colección principal: {headerCollection.TableName}");
                sb.AppendLine($"// Escenario: {_options.Scenario}");
                sb.AppendLine("// ================================================================");
                sb.AppendLine();
            }

            // Conectar a la base de datos
            sb.AppendLine($"// Conectar a la base de datos");
            sb.AppendLine($"const db = db.getSiblingDB('{headerCollection.Schema}');");
            sb.AppendLine();

            if (_options.UseTransactions)
            {
                sb.AppendLine("// Iniciar sesión para transacción");
                sb.AppendLine("const session = db.getMongo().startSession();");
                sb.AppendLine("session.startTransaction();");
                sb.AppendLine();
                sb.AppendLine("try {");
                sb.AppendLine();
            }

            switch (_options.Scenario)
            {
                case ScenarioType.MoveCompleteTable:
                    sb.Append(GenerateMoveCollectionScript(headerCollection, allCollections));
                    break;
                case ScenarioType.DeleteSpecificRecords:
                    sb.Append(GenerateDeleteDocumentsScript(headerCollection, allCollections));
                    break;
            }

            if (_options.UseTransactions)
            {
                sb.AppendLine();
                sb.AppendLine("    // Confirmar transacción");
                sb.AppendLine("    session.commitTransaction();");
                sb.AppendLine("    print('Operación completada exitosamente.');");
                sb.AppendLine("} catch (error) {");
                sb.AppendLine("    // Revertir transacción en caso de error");
                sb.AppendLine("    session.abortTransaction();");
                sb.AppendLine("    print('Error: ' + error.message);");
                sb.AppendLine("    throw error;");
                sb.AppendLine("} finally {");
                sb.AppendLine("    session.endSession();");
                sb.AppendLine("}");
            }

            return sb.ToString();
        }

        /// <summary>
        /// Escenario 1: Mover colección completa a otra base de datos
        /// </summary>
        private string GenerateMoveCollectionScript(TableMetadata headerCollection, Dictionary<string, TableMetadata> allCollections)
        {
            var sb = new StringBuilder();
            var dependentCollections = GetDependentCollections(headerCollection, allCollections);
            string indent = _options.UseTransactions ? "    " : "";

            if (_options.IncludeComments)
            {
                sb.AppendLine($"{indent}// ESCENARIO 1: Mover colecciones completas");
                sb.AppendLine($"{indent}// Se moverán {dependentCollections.Count + 1} colecciones a la base de datos '{_options.TargetSchema}'");
                sb.AppendLine();
            }

            sb.AppendLine($"{indent}// Conectar a la base de datos destino");
            sb.AppendLine($"{indent}const targetDb = db.getSiblingDB('{_options.TargetSchema}');");
            sb.AppendLine();

            // Mover colección principal
            sb.Append(GenerateCollectionMove(headerCollection, indent));

            // Mover colecciones dependientes
            foreach (var collection in dependentCollections)
            {
                sb.Append(GenerateCollectionMove(collection, indent));
            }

            // Eliminar colecciones originales
            sb.AppendLine($"{indent}// Eliminar colecciones originales");
            sb.AppendLine($"{indent}db.{headerCollection.TableName}.drop();");
            sb.AppendLine($"{indent}print('Colección {headerCollection.TableName} eliminada de la base de datos original');");
            sb.AppendLine();

            foreach (var collection in dependentCollections)
            {
                sb.AppendLine($"{indent}db.{collection.TableName}.drop();");
                sb.AppendLine($"{indent}print('Colección {collection.TableName} eliminada de la base de datos original');");
                sb.AppendLine();
            }

            return sb.ToString();
        }

        /// <summary>
        /// Escenario 2: Eliminar documentos específicos en cascada
        /// </summary>
        private string GenerateDeleteDocumentsScript(TableMetadata headerCollection, Dictionary<string, TableMetadata> allCollections)
        {
            var sb = new StringBuilder();
            var dependentCollections = GetDependentCollectionsOrdered(headerCollection, allCollections);
            string indent = _options.UseTransactions ? "    " : "";

            if (_options.IncludeComments)
            {
                sb.AppendLine($"{indent}// ESCENARIO 2: Eliminar documentos específicos en cascada");
                sb.AppendLine($"{indent}// Condición: {_options.WhereCondition}");
                sb.AppendLine($"{indent}// Se eliminarán datos de {dependentCollections.Count + 1} colecciones");
                sb.AppendLine();
            }

            // Convertir la condición WHERE SQL a query MongoDB
            string mongoQuery = ConvertWhereToMongoQuery(_options.WhereCondition);

            // 1. Obtener IDs a eliminar
            sb.AppendLine($"{indent}// Obtener IDs de documentos a eliminar");
            sb.AppendLine($"{indent}const idsToDelete = db.{headerCollection.TableName}.find(");
            sb.AppendLine($"{indent}    {mongoQuery}");
            sb.AppendLine($"{indent}).map(doc => doc.{headerCollection.PrimaryKey});");
            sb.AppendLine();
            sb.AppendLine($"{indent}print('Documentos a eliminar de colección principal: ' + idsToDelete.length);");
            sb.AppendLine();

            sb.AppendLine($"{indent}if (idsToDelete.length === 0) {{");
            sb.AppendLine($"{indent}    print('No se encontraron documentos que cumplan la condición.');");
            if (_options.UseTransactions)
            {
                sb.AppendLine($"{indent}    session.abortTransaction();");
                sb.AppendLine($"{indent}    session.endSession();");
            }
            sb.AppendLine($"{indent}    quit();");
            sb.AppendLine($"{indent}}}");
            sb.AppendLine();

            // 2. Eliminar en cascada (colecciones dependientes)
            foreach (var collection in dependentCollections.AsEnumerable().Reverse())
            {
                sb.Append(GenerateDeleteStatement(collection, headerCollection, indent));
            }

            // 3. Eliminar de la colección principal
            sb.AppendLine($"{indent}// Eliminar de la colección principal: {headerCollection.TableName}");
            sb.AppendLine($"{indent}const mainDeleteResult = db.{headerCollection.TableName}.deleteMany({{");
            sb.AppendLine($"{indent}    {headerCollection.PrimaryKey}: {{ $in: idsToDelete }}");
            sb.AppendLine($"{indent}}});");
            sb.AppendLine($"{indent}print('Documentos eliminados de {headerCollection.TableName}: ' + mainDeleteResult.deletedCount);");
            sb.AppendLine();

            return sb.ToString();
        }

        private string GenerateCollectionMove(TableMetadata collection, string indent)
        {
            var sb = new StringBuilder();

            sb.AppendLine($"{indent}// Copiar colección: {collection.TableName}");
            sb.AppendLine($"{indent}{{");
            sb.AppendLine($"{indent}    const cursor = db.{collection.TableName}.find().batchSize({_options.BatchSize});");
            sb.AppendLine($"{indent}    let count = 0;");
            sb.AppendLine($"{indent}    const batch = [];");
            sb.AppendLine();
            sb.AppendLine($"{indent}    cursor.forEach(doc => {{");
            sb.AppendLine($"{indent}        batch.push(doc);");
            sb.AppendLine($"{indent}        if (batch.length >= {_options.BatchSize}) {{");
            sb.AppendLine($"{indent}            targetDb.{collection.TableName}.insertMany(batch);");
            sb.AppendLine($"{indent}            count += batch.length;");
            sb.AppendLine($"{indent}            batch.length = 0;");
            sb.AppendLine($"{indent}            print('Procesados ' + count + ' documentos de {collection.TableName}...');");
            sb.AppendLine($"{indent}        }}");
            sb.AppendLine($"{indent}    }});");
            sb.AppendLine();
            sb.AppendLine($"{indent}    // Insertar el último lote");
            sb.AppendLine($"{indent}    if (batch.length > 0) {{");
            sb.AppendLine($"{indent}        targetDb.{collection.TableName}.insertMany(batch);");
            sb.AppendLine($"{indent}        count += batch.length;");
            sb.AppendLine($"{indent}    }}");
            sb.AppendLine();
            sb.AppendLine($"{indent}    print('Colección {collection.TableName} copiada: ' + count + ' documentos');");
            sb.AppendLine();

            // Copiar índices
            sb.AppendLine($"{indent}    // Copiar índices");
            sb.AppendLine($"{indent}    const indexes = db.{collection.TableName}.getIndexes();");
            sb.AppendLine($"{indent}    indexes.forEach(index => {{");
            sb.AppendLine($"{indent}        if (index.name !== '_id_') {{");
            sb.AppendLine($"{indent}            const indexSpec = {{}};");
            sb.AppendLine($"{indent}            indexSpec[index.key] = 1;");
            sb.AppendLine($"{indent}            targetDb.{collection.TableName}.createIndex(index.key, {{ name: index.name }});");
            sb.AppendLine($"{indent}        }}");
            sb.AppendLine($"{indent}    }});");
            sb.AppendLine($"{indent}}}");
            sb.AppendLine();

            return sb.ToString();
        }

        private string GenerateDeleteStatement(TableMetadata collection, TableMetadata headerCollection, string indent)
        {
            var sb = new StringBuilder();

            // Encontrar la referencia que apunta a la colección principal
            var refToHeader = collection.ForeignKeys.FirstOrDefault(fk =>
                fk.ReferencedTable.Equals(headerCollection.TableName, StringComparison.OrdinalIgnoreCase));

            if (refToHeader == null)
            {
                sb.AppendLine($"{indent}// Eliminar de colección dependiente: {collection.TableName}");
                sb.AppendLine($"{indent}// NOTA: Requiere análisis manual de la relación con {headerCollection.TableName}");
                sb.AppendLine();
                return sb.ToString();
            }

            sb.AppendLine($"{indent}// Eliminar de colección dependiente: {collection.TableName}");
            sb.AppendLine($"{indent}const delete{collection.TableName}Result = db.{collection.TableName}.deleteMany({{");
            sb.AppendLine($"{indent}    {refToHeader.ForeignKeyColumn}: {{ $in: idsToDelete }}");
            sb.AppendLine($"{indent}}});");
            sb.AppendLine($"{indent}print('Documentos eliminados de {collection.TableName}: ' + delete{collection.TableName}Result.deletedCount);");
            sb.AppendLine();

            return sb.ToString();
        }

        /// <summary>
        /// Convierte una condición WHERE SQL simple a query MongoDB
        /// </summary>
        private string ConvertWhereToMongoQuery(string whereCondition)
        {
            if (string.IsNullOrWhiteSpace(whereCondition))
                return "{}";

            // Conversiones básicas (esto es una implementación simplificada)
            string query = whereCondition.Trim();

            // Operador de igualdad: campo = 'valor'
            if (query.Contains("=") && !query.Contains(">") && !query.Contains("<"))
            {
                var parts = query.Split('=');
                if (parts.Length == 2)
                {
                    string field = parts[0].Trim();
                    string value = parts[1].Trim().Trim('\'', '"');
                    
                    // Intentar convertir a número si es posible
                    if (int.TryParse(value, out int numValue))
                        return $"{{ {field}: {numValue} }}";
                    else
                        return $"{{ {field}: '{value}' }}";
                }
            }

            // Para queries más complejas, devolver como comentario para ajuste manual
            return $"{{ /* TODO: Ajustar query manualmente: {query} */ }}";
        }

        private List<TableMetadata> GetDependentCollections(TableMetadata headerCollection, Dictionary<string, TableMetadata> allCollections)
        {
            var visited = new HashSet<string>();
            var result = new List<TableMetadata>();

            void CollectDependencies(TableMetadata collection)
            {
                foreach (var referencedBy in collection.ReferencedBy)
                {
                    string dependentKey = referencedBy.ReferencedFullName;

                    if (!visited.Contains(dependentKey) && allCollections.ContainsKey(dependentKey))
                    {
                        visited.Add(dependentKey);
                        var dependentCollection = allCollections[dependentKey];
                        result.Add(dependentCollection);
                        CollectDependencies(dependentCollection);
                    }
                }
            }

            CollectDependencies(headerCollection);
            return result;
        }

        private List<TableMetadata> GetDependentCollectionsOrdered(TableMetadata headerCollection, Dictionary<string, TableMetadata> allCollections)
        {
            var result = new List<TableMetadata>();
            var visited = new HashSet<string>();

            void VisitCollection(TableMetadata collection, int depth)
            {
                if (visited.Contains(collection.FullName))
                    return;

                visited.Add(collection.FullName);

                foreach (var reference in collection.ReferencedBy)
                {
                    var key = $"{reference.ReferencedSchema}.{reference.ReferencedTable}";
                    if (allCollections.ContainsKey(key))
                    {
                        VisitCollection(allCollections[key], depth + 1);
                    }
                }

                if (collection.FullName != headerCollection.FullName)
                {
                    result.Add(collection);
                }
            }

            foreach (var reference in headerCollection.ReferencedBy)
            {
                var key = $"{reference.ReferencedSchema}.{reference.ReferencedTable}";
                if (allCollections.ContainsKey(key))
                {
                    VisitCollection(allCollections[key], 1);
                }
            }

            return result;
        }
    }
}
