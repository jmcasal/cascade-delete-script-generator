using Microsoft.Data.SqlClient;
using System.Text;
using System.Text.Json;
using CascadeDeleteScriptGenerator.Configuration;
using CascadeDeleteScriptGenerator.Models;

namespace CascadeDeleteScriptGenerator.Tools
{
    /// <summary>
    /// Herramienta para analizar una base de datos y generar configuración JSON de dependencias
    /// </summary>
    public class DatabaseAnalyzer
    {
        private readonly string _connectionString;
        private readonly DatabaseType _databaseType;

        public DatabaseAnalyzer(string connectionString, DatabaseType databaseType)
        {
            _connectionString = connectionString ?? throw new ArgumentNullException(nameof(connectionString));
            _databaseType = databaseType;
        }

        /// <summary>
        /// Analiza una tabla y genera la configuración JSON con todas sus dependencias
        /// </summary>
        public async Task<string> GenerateTableConfigurationAsync(string schemaName, string tableName)
        {
            return _databaseType switch
            {
                DatabaseType.SqlServer => await GenerateSqlServerConfigurationAsync(schemaName, tableName),
                DatabaseType.MongoDB => await GenerateMongoDBConfigurationAsync(schemaName, tableName),
                _ => throw new NotSupportedException($"Database type {_databaseType} not supported")
            };
        }

        /// <summary>
        /// Analiza SQL Server y genera configuración JSON
        /// </summary>
        private async Task<string> GenerateSqlServerConfigurationAsync(string schemaName, string tableName)
        {
            var tableConfig = new TableConfiguration
            {
                Schema = schemaName,
                TableName = tableName
            };

            using var connection = new SqlConnection(_connectionString);
            await connection.OpenAsync();

            // 1. Obtener clave primaria
            tableConfig.PrimaryKey = await GetPrimaryKeyAsync(connection, schemaName, tableName);

            // 2. Obtener claves foráneas que esta tabla tiene (referencias a otras tablas)
            tableConfig.ForeignKeys = await GetForeignKeysAsync(connection, schemaName, tableName);

            // 3. Obtener tablas que referencian a esta tabla
            var referencingTables = await GetReferencingTablesAsync(connection, schemaName, tableName);

            // 4. Crear estructura completa con tablas dependientes
            var fullConfig = new
            {
                Tenant = new
                {
                    Code = "YOUR_TENANT_CODE",
                    Name = "Your Tenant Name",
                    Tables = new[] { tableConfig }.Concat(referencingTables).ToArray()
                }
            };

            var options = new JsonSerializerOptions
            {
                WriteIndented = true,
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
                DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull
            };

            var json = JsonSerializer.Serialize(fullConfig, options);

            // Agregar comentarios explicativos
            var sb = new StringBuilder();
            sb.AppendLine("// ================================================================");
            sb.AppendLine($"// Configuración generada para tabla: {schemaName}.{tableName}");
            sb.AppendLine($"// Fecha: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
            sb.AppendLine("// ================================================================");
            sb.AppendLine("// NOTA: Esta configuración incluye:");
            sb.AppendLine($"//   - Tabla principal: {schemaName}.{tableName}");
            sb.AppendLine($"//   - Tablas que referencian a {tableName}: {referencingTables.Count}");
            sb.AppendLine("//");
            sb.AppendLine("// INSTRUCCIONES:");
            sb.AppendLine("// 1. Actualice 'Code' y 'Name' en la sección Tenant");
            sb.AppendLine("// 2. Agregue 'WhereCondition' en la tabla principal si necesita escenario 2");
            sb.AppendLine("// 3. Copie esta sección 'Tenant' a su archivo appsettings.{Environment}.{TenantCode}.json");
            sb.AppendLine("// ================================================================");
            sb.AppendLine();
            sb.AppendLine(json);

            return sb.ToString();
        }

        /// <summary>
        /// Obtiene la clave primaria de una tabla
        /// </summary>
        private async Task<string> GetPrimaryKeyAsync(SqlConnection connection, string schema, string table)
        {
            const string query = @"
                SELECT COLUMN_NAME
                FROM INFORMATION_SCHEMA.KEY_COLUMN_USAGE
                WHERE OBJECTPROPERTY(OBJECT_ID(CONSTRAINT_SCHEMA + '.' + CONSTRAINT_NAME), 'IsPrimaryKey') = 1
                  AND TABLE_SCHEMA = @Schema
                  AND TABLE_NAME = @TableName
                ORDER BY ORDINAL_POSITION";

            using var command = new SqlCommand(query, connection);
            command.Parameters.AddWithValue("@Schema", schema);
            command.Parameters.AddWithValue("@TableName", table);

            var result = await command.ExecuteScalarAsync();
            return result?.ToString() ?? "Id"; // Default a "Id" si no se encuentra
        }

        /// <summary>
        /// Obtiene todas las claves foráneas de una tabla
        /// </summary>
        private async Task<List<ForeignKeyConfiguration>> GetForeignKeysAsync(SqlConnection connection, string schema, string table)
        {
            const string query = @"
                SELECT 
                    fk.name AS ConstraintName,
                    COL_NAME(fkc.parent_object_id, fkc.parent_column_id) AS ColumnName,
                    OBJECT_SCHEMA_NAME(fk.referenced_object_id) AS ReferencedSchema,
                    OBJECT_NAME(fk.referenced_object_id) AS ReferencedTable,
                    COL_NAME(fkc.referenced_object_id, fkc.referenced_column_id) AS ReferencedColumn
                FROM sys.foreign_keys fk
                INNER JOIN sys.foreign_key_columns fkc 
                    ON fk.object_id = fkc.constraint_object_id
                WHERE OBJECT_SCHEMA_NAME(fk.parent_object_id) = @Schema
                  AND OBJECT_NAME(fk.parent_object_id) = @TableName
                ORDER BY fk.name";

            var foreignKeys = new List<ForeignKeyConfiguration>();

            using var command = new SqlCommand(query, connection);
            command.Parameters.AddWithValue("@Schema", schema);
            command.Parameters.AddWithValue("@TableName", table);

            using var reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                foreignKeys.Add(new ForeignKeyConfiguration
                {
                    ConstraintName = reader.GetString(0),
                    Column = reader.GetString(1),
                    ReferencedSchema = reader.GetString(2),
                    ReferencedTable = reader.GetString(3),
                    ReferencedColumn = reader.GetString(4)
                });
            }

            return foreignKeys;
        }

        /// <summary>
        /// Obtiene todas las tablas que referencian a la tabla especificada
        /// </summary>
        private async Task<List<TableConfiguration>> GetReferencingTablesAsync(SqlConnection connection, string schema, string table)
        {
            const string query = @"
                SELECT DISTINCT
                    OBJECT_SCHEMA_NAME(fk.parent_object_id) AS ReferencingSchema,
                    OBJECT_NAME(fk.parent_object_id) AS ReferencingTable
                FROM sys.foreign_keys fk
                WHERE OBJECT_SCHEMA_NAME(fk.referenced_object_id) = @Schema
                  AND OBJECT_NAME(fk.referenced_object_id) = @TableName
                ORDER BY ReferencingSchema, ReferencingTable";

            var referencingTables = new List<TableConfiguration>();

            using var command = new SqlCommand(query, connection);
            command.Parameters.AddWithValue("@Schema", schema);
            command.Parameters.AddWithValue("@TableName", table);

            using var reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                string refSchema = reader.GetString(0);
                string refTable = reader.GetString(1);

                // Obtener clave primaria de la tabla referenciante
                string primaryKey = await GetPrimaryKeyAsync(connection, refSchema, refTable);

                // Obtener FKs de la tabla referenciante
                var foreignKeys = await GetForeignKeysAsync(connection, refSchema, refTable);

                referencingTables.Add(new TableConfiguration
                {
                    Schema = refSchema,
                    TableName = refTable,
                    PrimaryKey = primaryKey,
                    ForeignKeys = foreignKeys
                });
            }

            return referencingTables;
        }

        /// <summary>
        /// Genera configuración para MongoDB (simplificada)
        /// </summary>
        private async Task<string> GenerateMongoDBConfigurationAsync(string database, string collection)
        {
            // Para MongoDB, la detección automática es más limitada
            // ya que no hay constraints de FK formales
            
            var tableConfig = new TableConfiguration
            {
                Schema = database,
                TableName = collection,
                PrimaryKey = "_id",
                ForeignKeys = new List<ForeignKeyConfiguration>()
            };

            var fullConfig = new
            {
                Tenant = new
                {
                    Code = "YOUR_TENANT_CODE",
                    Name = "Your Tenant Name",
                    Tables = new[] { tableConfig }
                }
            };

            var options = new JsonSerializerOptions
            {
                WriteIndented = true,
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase
            };

            var json = JsonSerializer.Serialize(fullConfig, options);

            var sb = new StringBuilder();
            sb.AppendLine("// ================================================================");
            sb.AppendLine($"// Configuración generada para colección MongoDB: {database}.{collection}");
            sb.AppendLine($"// Fecha: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
            sb.AppendLine("// ================================================================");
            sb.AppendLine("// NOTA: MongoDB no tiene constraints de FK formales.");
            sb.AppendLine("//       Debe agregar manualmente las referencias en ForeignKeys.");
            sb.AppendLine("// ================================================================");
            sb.AppendLine();
            sb.AppendLine(json);

            return await Task.FromResult(sb.ToString());
        }

        /// <summary>
        /// Genera un reporte completo de todas las dependencias (texto legible)
        /// </summary>
        public async Task<string> GenerateDependencyReportAsync(string schema, string tableName)
        {
            if (_databaseType != DatabaseType.SqlServer)
                throw new NotSupportedException("Dependency report only supported for SQL Server");

            using var connection = new SqlConnection(_connectionString);
            await connection.OpenAsync();

            var sb = new StringBuilder();
            sb.AppendLine("╔══════════════════════════════════════════════════════════════╗");
            sb.AppendLine($"║  REPORTE DE DEPENDENCIAS: {schema}.{tableName}");
            sb.AppendLine("╚══════════════════════════════════════════════════════════════╝");
            sb.AppendLine();

            // Clave primaria
            var pk = await GetPrimaryKeyAsync(connection, schema, tableName);
            sb.AppendLine($"📌 Clave Primaria: {pk}");
            sb.AppendLine();

            // Tablas que esta tabla referencia (FK salientes)
            var fks = await GetForeignKeysAsync(connection, schema, tableName);
            sb.AppendLine($"🔗 Esta tabla REFERENCIA a {fks.Count} tabla(s):");
            if (fks.Any())
            {
                foreach (var fk in fks)
                {
                    sb.AppendLine($"   ├─ {fk.Column} → {fk.ReferencedSchema}.{fk.ReferencedTable}.{fk.ReferencedColumn}");
                    sb.AppendLine($"   │  (Constraint: {fk.ConstraintName})");
                }
            }
            else
            {
                sb.AppendLine("   (Ninguna)");
            }
            sb.AppendLine();

            // Tablas que referencian a esta tabla (FK entrantes)
            var refTables = await GetReferencingTablesAsync(connection, schema, tableName);
            sb.AppendLine($"⬅️  {refTables.Count} tabla(s) REFERENCIAN a esta:");
            if (refTables.Any())
            {
                foreach (var refTable in refTables)
                {
                    sb.AppendLine($"   ├─ {refTable.Schema}.{refTable.TableName}");
                    foreach (var fk in refTable.ForeignKeys.Where(f => 
                        f.ReferencedTable.Equals(tableName, StringComparison.OrdinalIgnoreCase)))
                    {
                        sb.AppendLine($"   │  └─ {fk.Column} → {fk.ReferencedColumn}");
                    }
                }
            }
            else
            {
                sb.AppendLine("   (Ninguna - Esta es una tabla hoja)");
            }
            sb.AppendLine();

            sb.AppendLine("═══════════════════════════════════════════════════════════════");
            sb.AppendLine("ORDEN DE ELIMINACIÓN (Escenario 2):");
            sb.AppendLine("═══════════════════════════════════════════════════════════════");
            for (int i = 0; i < refTables.Count; i++)
            {
                sb.AppendLine($"{i + 1}. {refTables[i].Schema}.{refTables[i].TableName}");
            }
            sb.AppendLine($"{refTables.Count + 1}. {schema}.{tableName} (Tabla principal)");
            sb.AppendLine();

            return sb.ToString();
        }
    }
}
