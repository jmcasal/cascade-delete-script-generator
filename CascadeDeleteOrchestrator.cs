using CascadeDeleteScriptGenerator.Generators;
using CascadeDeleteScriptGenerator.Models;

namespace CascadeDeleteScriptGenerator
{
    /// <summary>
    /// Clase principal que orquesta la generación de scripts para eliminación en cascada
    /// </summary>
    public class CascadeDeleteOrchestrator
    {
        private readonly DatabaseType _databaseType;
        private readonly ScriptGenerationOptions _options;

        public CascadeDeleteOrchestrator(DatabaseType databaseType, ScriptGenerationOptions options)
        {
            _databaseType = databaseType;
            _options = options ?? throw new ArgumentNullException(nameof(options));
            ValidateOptions();
        }

        /// <summary>
        /// Genera el script de eliminación en cascada
        /// </summary>
        /// <param name="headerTable">Tabla/colección principal (cabecera)</param>
        /// <param name="allTables">Diccionario con todas las tablas y sus metadatos</param>
        /// <returns>Script generado listo para ejecutar</returns>
        public string GenerateScript(TableMetadata headerTable, Dictionary<string, TableMetadata> allTables)
        {
            if (headerTable == null)
                throw new ArgumentNullException(nameof(headerTable));
            if (allTables == null || allTables.Count == 0)
                throw new ArgumentException("Debe proporcionar al menos la tabla principal", nameof(allTables));

            switch (_databaseType)
            {
                case DatabaseType.SqlServer:
                    var sqlGenerator = new SqlScriptGenerator(_options);
                    return sqlGenerator.GenerateScript(headerTable, allTables);

                case DatabaseType.MongoDB:
                    var mongoGenerator = new MongoDbScriptGenerator(_options);
                    return mongoGenerator.GenerateScript(headerTable, allTables);

                default:
                    throw new NotSupportedException($"Tipo de base de datos no soportado: {_databaseType}");
            }
        }

        /// <summary>
        /// Genera el script y lo guarda en un archivo
        /// </summary>
        public void GenerateScriptToFile(
            TableMetadata headerTable, 
            Dictionary<string, TableMetadata> allTables, 
            string outputPath)
        {
            string script = GenerateScript(headerTable, allTables);
            
            // Crear directorio si no existe
            string directory = Path.GetDirectoryName(outputPath);
            if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
            {
                Directory.CreateDirectory(directory);
            }

            // Guardar script
            File.WriteAllText(outputPath, script);
        }

        /// <summary>
        /// Crea una instancia con configuración para SQL Server
        /// </summary>
        public static CascadeDeleteOrchestrator ForSqlServer(ScriptGenerationOptions options)
        {
            return new CascadeDeleteOrchestrator(DatabaseType.SqlServer, options);
        }

        /// <summary>
        /// Crea una instancia con configuración para MongoDB
        /// </summary>
        public static CascadeDeleteOrchestrator ForMongoDB(ScriptGenerationOptions options)
        {
            return new CascadeDeleteOrchestrator(DatabaseType.MongoDB, options);
        }

        private void ValidateOptions()
        {
            switch (_options.Scenario)
            {
                case ScenarioType.MoveCompleteTable:
                    if (string.IsNullOrWhiteSpace(_options.TargetSchema))
                        throw new ArgumentException("Para el escenario 1 (mover tabla), debe especificar TargetSchema");
                    break;

                case ScenarioType.DeleteSpecificRecords:
                    if (string.IsNullOrWhiteSpace(_options.WhereCondition))
                        throw new ArgumentException("Para el escenario 2 (eliminar registros), debe especificar WhereCondition");
                    break;
            }
        }
    }

    /// <summary>
    /// Builder para facilitar la construcción de metadatos de tablas
    /// </summary>
    public class TableMetadataBuilder
    {
        private readonly TableMetadata _table;

        public TableMetadataBuilder(string tableName, string schema = "dbo")
        {
            _table = new TableMetadata
            {
                TableName = tableName,
                Schema = schema
            };
        }

        public TableMetadataBuilder WithPrimaryKey(string primaryKey)
        {
            _table.PrimaryKey = primaryKey;
            return this;
        }

        public TableMetadataBuilder AddForeignKey(
            string constraintName,
            string foreignKeyColumn,
            string referencedTable,
            string referencedColumn,
            string referencedSchema = "dbo")
        {
            _table.ForeignKeys.Add(new ForeignKeyRelation
            {
                ConstraintName = constraintName,
                ForeignKeyColumn = foreignKeyColumn,
                ReferencedTable = referencedTable,
                ReferencedColumn = referencedColumn,
                ReferencedSchema = referencedSchema
            });
            return this;
        }

        public TableMetadataBuilder AddReferencedBy(
            string constraintName,
            string foreignKeyColumn,
            string referencingTable,
            string referencingColumn,
            string referencingSchema = "dbo")
        {
            _table.ReferencedBy.Add(new ForeignKeyRelation
            {
                ConstraintName = constraintName,
                ForeignKeyColumn = foreignKeyColumn,
                ReferencedTable = referencingTable,
                ReferencedColumn = referencingColumn,
                ReferencedSchema = referencingSchema
            });
            return this;
        }

        public TableMetadata Build()
        {
            if (string.IsNullOrWhiteSpace(_table.PrimaryKey))
                throw new InvalidOperationException("Debe especificar una clave primaria");
            
            return _table;
        }
    }
}
