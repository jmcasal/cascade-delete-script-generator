using System.Text;
using CascadeDeleteScriptGenerator.Models;

namespace CascadeDeleteScriptGenerator.Generators
{
    /// <summary>
    /// Genera scripts SQL para eliminar datos en cascada respetando claves foráneas
    /// </summary>
    public class SqlScriptGenerator
    {
        private readonly ScriptGenerationOptions _options;

        public SqlScriptGenerator(ScriptGenerationOptions options)
        {
            _options = options ?? throw new ArgumentNullException(nameof(options));
        }

        /// <summary>
        /// Genera el script completo según el escenario seleccionado
        /// </summary>
        public string GenerateScript(TableMetadata headerTable, Dictionary<string, TableMetadata> allTables)
        {
            var sb = new StringBuilder();

            if (_options.IncludeComments)
            {
                sb.AppendLine("-- ================================================================");
                sb.AppendLine($"-- Script generado: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
                sb.AppendLine($"-- Tabla principal: {headerTable.FullName}");
                sb.AppendLine($"-- Escenario: {_options.Scenario}");
                sb.AppendLine("-- ================================================================");
                sb.AppendLine();
            }

            if (_options.UseTransactions)
            {
                sb.AppendLine("BEGIN TRANSACTION;");
                sb.AppendLine("BEGIN TRY");
                sb.AppendLine();
            }

            switch (_options.Scenario)
            {
                case ScenarioType.MoveCompleteTable:
                    sb.Append(GenerateMoveTableScript(headerTable, allTables));
                    break;
                case ScenarioType.DeleteSpecificRecords:
                    sb.Append(GenerateDeleteRecordsScript(headerTable, allTables));
                    break;
            }

            if (_options.UseTransactions)
            {
                sb.AppendLine();
                sb.AppendLine("    COMMIT TRANSACTION;");
                sb.AppendLine("    PRINT 'Operación completada exitosamente.';");
                sb.AppendLine("END TRY");
                sb.AppendLine("BEGIN CATCH");
                sb.AppendLine("    ROLLBACK TRANSACTION;");
                sb.AppendLine("    DECLARE @ErrorMessage NVARCHAR(4000) = ERROR_MESSAGE();");
                sb.AppendLine("    DECLARE @ErrorSeverity INT = ERROR_SEVERITY();");
                sb.AppendLine("    DECLARE @ErrorState INT = ERROR_STATE();");
                sb.AppendLine("    RAISERROR(@ErrorMessage, @ErrorSeverity, @ErrorState);");
                sb.AppendLine("END CATCH;");
            }

            return sb.ToString();
        }

        /// <summary>
        /// Escenario 1: Mover tabla completa a otro schema
        /// </summary>
        private string GenerateMoveTableScript(TableMetadata headerTable, Dictionary<string, TableMetadata> allTables)
        {
            var sb = new StringBuilder();
            var tablesToMove = GetDependentTables(headerTable, allTables);

            if (_options.IncludeComments)
            {
                sb.AppendLine("-- ESCENARIO 1: Mover tablas completas");
                sb.AppendLine($"-- Se moverán {tablesToMove.Count + 1} tablas al schema '{_options.TargetSchema}'");
                sb.AppendLine();
            }

            // 1. Crear schema destino si no existe
            sb.AppendLine($"-- Crear schema destino si no existe");
            sb.AppendLine($"IF NOT EXISTS (SELECT * FROM sys.schemas WHERE name = '{_options.TargetSchema}')");
            sb.AppendLine("BEGIN");
            sb.AppendLine($"    EXEC('CREATE SCHEMA [{_options.TargetSchema}]');");
            sb.AppendLine("END;");
            sb.AppendLine();

            // 2. Deshabilitar constraints de claves foráneas
            sb.AppendLine("-- Deshabilitar constraints de claves foráneas");
            foreach (var table in tablesToMove.Concat(new[] { headerTable }))
            {
                foreach (var fk in table.ForeignKeys)
                {
                    sb.AppendLine($"ALTER TABLE {table.FullName} NOCHECK CONSTRAINT [{fk.ConstraintName}];");
                }
            }
            sb.AppendLine();

            // 3. Transferir datos a nuevas tablas
            sb.AppendLine("-- Crear y poblar tablas en el nuevo schema");
            
            // Primero la tabla cabecera
            sb.Append(GenerateTableCopy(headerTable, _options.TargetSchema));
            
            // Luego las tablas dependientes en orden
            foreach (var table in tablesToMove)
            {
                sb.Append(GenerateTableCopy(table, _options.TargetSchema));
            }

            // 4. Recrear constraints en las nuevas tablas
            sb.AppendLine("-- Recrear constraints en las nuevas tablas");
            foreach (var table in tablesToMove.Concat(new[] { headerTable }))
            {
                foreach (var fk in table.ForeignKeys)
                {
                    string newTableName = $"{_options.TargetSchema}.{table.TableName}";
                    string newRefTable = $"{_options.TargetSchema}.{fk.ReferencedTable}";
                    
                    sb.AppendLine($"ALTER TABLE {newTableName}");
                    sb.AppendLine($"    ADD CONSTRAINT [{fk.ConstraintName}]");
                    sb.AppendLine($"    FOREIGN KEY ([{fk.ForeignKeyColumn}])");
                    sb.AppendLine($"    REFERENCES {newRefTable}([{fk.ReferencedColumn}]);");
                    sb.AppendLine();
                }
            }

            // 5. Eliminar tablas originales
            sb.AppendLine("-- Eliminar tablas originales (en orden inverso por dependencias)");
            foreach (var table in tablesToMove.Reverse<TableMetadata>())
            {
                sb.AppendLine($"DROP TABLE {table.FullName};");
            }
            sb.AppendLine($"DROP TABLE {headerTable.FullName};");
            sb.AppendLine();

            return sb.ToString();
        }

        /// <summary>
        /// Escenario 2: Eliminar registros específicos en cascada
        /// </summary>
        private string GenerateDeleteRecordsScript(TableMetadata headerTable, Dictionary<string, TableMetadata> allTables)
        {
            var sb = new StringBuilder();
            var dependentTables = GetDependentTablesOrdered(headerTable, allTables);

            if (_options.IncludeComments)
            {
                sb.AppendLine("-- ESCENARIO 2: Eliminar registros específicos en cascada");
                sb.AppendLine($"-- Condición: {_options.WhereCondition}");
                sb.AppendLine($"-- Se eliminarán datos de {dependentTables.Count + 1} tablas");
                sb.AppendLine();
            }

            // 1. Crear tabla temporal con IDs a eliminar
            sb.AppendLine("-- Crear tabla temporal con registros a eliminar");
            sb.AppendLine("CREATE TABLE #IdsToDelete (");
            sb.AppendLine($"    [{headerTable.PrimaryKey}] INT PRIMARY KEY");
            sb.AppendLine(");");
            sb.AppendLine();

            sb.AppendLine("-- Poblar IDs a eliminar");
            sb.AppendLine($"INSERT INTO #IdsToDelete ([{headerTable.PrimaryKey}])");
            sb.AppendLine($"SELECT [{headerTable.PrimaryKey}]");
            sb.AppendLine($"FROM {headerTable.FullName}");
            sb.AppendLine($"WHERE {_options.WhereCondition};");
            sb.AppendLine();

            sb.AppendLine($"DECLARE @RecordsToDelete INT = (SELECT COUNT(*) FROM #IdsToDelete);");
            sb.AppendLine("PRINT 'Registros a eliminar de tabla principal: ' + CAST(@RecordsToDelete AS VARCHAR(10));");
            sb.AppendLine();

            // 2. Eliminar en orden inverso (de dependientes a principal)
            foreach (var table in dependentTables.AsEnumerable().Reverse())
            {
                sb.Append(GenerateDeleteStatement(table, headerTable));
            }

            // 3. Eliminar de la tabla principal
            sb.AppendLine($"-- Eliminar de la tabla principal: {headerTable.FullName}");
            sb.AppendLine($"DELETE FROM {headerTable.FullName}");
            sb.AppendLine($"WHERE [{headerTable.PrimaryKey}] IN (SELECT [{headerTable.PrimaryKey}] FROM #IdsToDelete);");
            sb.AppendLine($"PRINT 'Registros eliminados de {headerTable.TableName}: ' + CAST(@@ROWCOUNT AS VARCHAR(10));");
            sb.AppendLine();

            // 4. Limpiar tabla temporal
            sb.AppendLine("DROP TABLE #IdsToDelete;");
            sb.AppendLine();

            return sb.ToString();
        }

        private string GenerateTableCopy(TableMetadata table, string targetSchema)
        {
            var sb = new StringBuilder();
            string targetTable = $"{targetSchema}.{table.TableName}";

            sb.AppendLine($"-- Copiar tabla: {table.FullName} -> {targetTable}");
            sb.AppendLine($"SELECT * INTO {targetTable}");
            sb.AppendLine($"FROM {table.FullName};");
            sb.AppendLine($"PRINT 'Tabla {table.TableName} copiada: ' + CAST(@@ROWCOUNT AS VARCHAR(10)) + ' registros';");
            sb.AppendLine();

            return sb.ToString();
        }

        private string GenerateDeleteStatement(TableMetadata table, TableMetadata headerTable)
        {
            var sb = new StringBuilder();
            
            // Encontrar la FK que apunta a la tabla principal
            var fkToHeader = table.ForeignKeys.FirstOrDefault(fk => 
                fk.ReferencedTable.Equals(headerTable.TableName, StringComparison.OrdinalIgnoreCase));

            if (fkToHeader == null)
            {
                // Buscar recursivamente a través de otras tablas
                sb.AppendLine($"-- Eliminar de tabla dependiente: {table.FullName}");
                sb.AppendLine($"-- NOTA: Requiere análisis manual de la relación con {headerTable.TableName}");
                sb.AppendLine();
                return sb.ToString();
            }

            sb.AppendLine($"-- Eliminar de tabla dependiente: {table.FullName}");
            sb.AppendLine($"DELETE FROM {table.FullName}");
            sb.AppendLine($"WHERE [{fkToHeader.ForeignKeyColumn}] IN (");
            sb.AppendLine($"    SELECT [{headerTable.PrimaryKey}] FROM #IdsToDelete");
            sb.AppendLine(");");
            sb.AppendLine($"PRINT 'Registros eliminados de {table.TableName}: ' + CAST(@@ROWCOUNT AS VARCHAR(10));");
            sb.AppendLine();

            return sb.ToString();
        }

        /// <summary>
        /// Obtiene todas las tablas dependientes (directas e indirectas)
        /// </summary>
        private List<TableMetadata> GetDependentTables(TableMetadata headerTable, Dictionary<string, TableMetadata> allTables)
        {
            var visited = new HashSet<string>();
            var result = new List<TableMetadata>();

            void CollectDependencies(TableMetadata table)
            {
                foreach (var referencedBy in table.ReferencedBy)
                {
                    string dependentKey = referencedBy.ReferencedFullName;
                    
                    if (!visited.Contains(dependentKey) && allTables.ContainsKey(dependentKey))
                    {
                        visited.Add(dependentKey);
                        var dependentTable = allTables[dependentKey];
                        result.Add(dependentTable);
                        CollectDependencies(dependentTable);
                    }
                }
            }

            CollectDependencies(headerTable);
            return result;
        }

        /// <summary>
        /// Obtiene tablas dependientes en orden de eliminación (de más a menos dependiente)
        /// </summary>
        private List<TableMetadata> GetDependentTablesOrdered(TableMetadata headerTable, Dictionary<string, TableMetadata> allTables)
        {
            var result = new List<TableMetadata>();
            var visited = new HashSet<string>();

            void VisitTable(TableMetadata table, int depth)
            {
                if (visited.Contains(table.FullName))
                    return;

                visited.Add(table.FullName);

                // Primero procesar las tablas que dependen de esta
                foreach (var reference in table.ReferencedBy)
                {
                    var key = $"{reference.ReferencedSchema}.{reference.ReferencedTable}";
                    if (allTables.ContainsKey(key))
                    {
                        VisitTable(allTables[key], depth + 1);
                    }
                }

                // Luego agregar la tabla actual
                if (table.FullName != headerTable.FullName)
                {
                    result.Add(table);
                }
            }

            // Empezar desde la tabla principal
            foreach (var reference in headerTable.ReferencedBy)
            {
                var key = $"{reference.ReferencedSchema}.{reference.ReferencedTable}";
                if (allTables.ContainsKey(key))
                {
                    VisitTable(allTables[key], 1);
                }
            }

            return result;
        }
    }
}
