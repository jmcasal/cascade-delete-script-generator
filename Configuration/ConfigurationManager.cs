using Microsoft.Extensions.Configuration;
using CascadeDeleteScriptGenerator.Models;

namespace CascadeDeleteScriptGenerator.Configuration
{
    /// <summary>
    /// Gestor de configuración con soporte para múltiples archivos appsettings
    /// Precedencia: appsettings.json < appsettings.{Environment}.json < appsettings.{Environment}.{TenantCode}.json < Línea de comandos
    /// </summary>
    public class ConfigurationManager
    {
        private readonly IConfiguration _configuration;
        private readonly AppSettings _appSettings;
        private readonly CommandLineOptions _commandLineOptions;

        public AppSettings AppSettings => _appSettings;
        public CommandLineOptions CommandLineOptions => _commandLineOptions;

        public ConfigurationManager(CommandLineOptions commandLineOptions, string? basePath = null)
        {
            _commandLineOptions = commandLineOptions ?? throw new ArgumentNullException(nameof(commandLineOptions));
            
            basePath ??= Directory.GetCurrentDirectory();

            // Construir la configuración con precedencia
            var configBuilder = new ConfigurationBuilder()
                .SetBasePath(basePath);

            // 1. Archivo base: appsettings.json
            configBuilder.AddJsonFile("appsettings.json", optional: false, reloadOnChange: false);

            // 2. Archivo específico del entorno: appsettings.{Environment}.json
            if (!string.IsNullOrWhiteSpace(commandLineOptions.Environment))
            {
                string envFile = $"appsettings.{commandLineOptions.Environment}.json";
                configBuilder.AddJsonFile(envFile, optional: true, reloadOnChange: false);
            }

            // 3. Archivo específico del entorno y tenant: appsettings.{Environment}.{TenantCode}.json
            if (!string.IsNullOrWhiteSpace(commandLineOptions.Environment) && 
                !string.IsNullOrWhiteSpace(commandLineOptions.TenantCode))
            {
                string tenantFile = $"appsettings.{commandLineOptions.Environment}.{commandLineOptions.TenantCode}.json";
                configBuilder.AddJsonFile(tenantFile, optional: true, reloadOnChange: false);
            }

            // 4. Archivo de configuración personalizado (si se especifica)
            if (!string.IsNullOrWhiteSpace(commandLineOptions.ConfigFile))
            {
                configBuilder.AddJsonFile(commandLineOptions.ConfigFile, optional: false, reloadOnChange: false);
            }

            // 5. Variables de entorno
            configBuilder.AddEnvironmentVariables();

            _configuration = configBuilder.Build();

            // Cargar AppSettings desde la configuración
            _appSettings = new AppSettings();
            _configuration.Bind(_appSettings);

            // Sobrescribir con valores de línea de comandos
            ApplyCommandLineOverrides();

            // Validar configuración
            ValidateConfiguration();
        }

        /// <summary>
        /// Aplica sobrescrituras desde la línea de comandos
        /// </summary>
        private void ApplyCommandLineOverrides()
        {
            // Sobrescribir tipo de base de datos
            if (!string.IsNullOrWhiteSpace(_commandLineOptions.DatabaseType))
            {
                _appSettings.Database.Type = _commandLineOptions.DatabaseType;
            }

            // Sobrescribir cadena de conexión
            if (!string.IsNullOrWhiteSpace(_commandLineOptions.ConnectionString))
            {
                _appSettings.Database.ConnectionString = _commandLineOptions.ConnectionString;
            }

            // Sobrescribir escenario
            if (_commandLineOptions.Scenario > 0)
            {
                _appSettings.Script.DefaultScenario = _commandLineOptions.Scenario;
            }

            // Sobrescribir schema destino
            if (!string.IsNullOrWhiteSpace(_commandLineOptions.TargetSchema))
            {
                _appSettings.Database.TargetSchema = _commandLineOptions.TargetSchema;
            }

            // Sobrescribir directorio de salida
            if (!string.IsNullOrWhiteSpace(_commandLineOptions.OutputPath))
            {
                _appSettings.Paths.OutputDirectory = Path.GetDirectoryName(_commandLineOptions.OutputPath) 
                    ?? _appSettings.Paths.OutputDirectory;
            }

            // Sobrescribir batch size
            if (_commandLineOptions.BatchSize > 0)
            {
                _appSettings.Script.BatchSize = _commandLineOptions.BatchSize;
            }

            // Sobrescribir transacciones
            if (_commandLineOptions.NoTransaction)
            {
                _appSettings.Script.UseTransactions = false;
            }

            // Sobrescribir comentarios
            if (_commandLineOptions.NoComments)
            {
                _appSettings.Script.IncludeComments = false;
            }

            // Aplicar tenant code
            if (!string.IsNullOrWhiteSpace(_commandLineOptions.TenantCode))
            {
                _appSettings.Tenant.Code = _commandLineOptions.TenantCode;
            }

            // Aplicar nivel de logging si es verbose
            if (_commandLineOptions.Verbose)
            {
                _appSettings.Logging.Level = "Debug";
            }
        }

        /// <summary>
        /// Valida la configuración cargada
        /// </summary>
        private void ValidateConfiguration()
        {
            var errors = new List<string>();

            // Validar tipo de base de datos
            if (string.IsNullOrWhiteSpace(_appSettings.Database.Type))
            {
                errors.Add("Database.Type es requerido");
            }
            else if (_appSettings.Database.Type != "SqlServer" && _appSettings.Database.Type != "MongoDB")
            {
                errors.Add($"Database.Type '{_appSettings.Database.Type}' no es válido. Use 'SqlServer' o 'MongoDB'");
            }

            // Validar escenario
            if (_appSettings.Script.DefaultScenario < 1 || _appSettings.Script.DefaultScenario > 2)
            {
                errors.Add($"Script.DefaultScenario debe ser 1 o 2, pero es {_appSettings.Script.DefaultScenario}");
            }

            // Validar configuración específica del escenario
            if (_appSettings.Script.DefaultScenario == 1)
            {
                if (string.IsNullOrWhiteSpace(_appSettings.Database.TargetSchema))
                {
                    errors.Add("Database.TargetSchema es requerido para el escenario 1");
                }
            }

            if (errors.Any())
            {
                throw new InvalidOperationException(
                    $"Errores en la configuración:{Environment.NewLine}{string.Join(Environment.NewLine, errors)}");
            }
        }

        /// <summary>
        /// Crea ScriptGenerationOptions desde la configuración
        /// </summary>
        public ScriptGenerationOptions CreateScriptGenerationOptions()
        {
            var options = new ScriptGenerationOptions
            {
                Scenario = (ScenarioType)_appSettings.Script.DefaultScenario,
                TargetSchema = _appSettings.Database.TargetSchema,
                WhereCondition = _commandLineOptions.WhereCondition,
                UseTransactions = _appSettings.Script.UseTransactions,
                IncludeComments = _appSettings.Script.IncludeComments,
                BatchSize = _appSettings.Script.BatchSize
            };

            return options;
        }

        /// <summary>
        /// Obtiene el tipo de base de datos
        /// </summary>
        public DatabaseType GetDatabaseType()
        {
            return _appSettings.Database.Type.ToLowerInvariant() switch
            {
                "sqlserver" => DatabaseType.SqlServer,
                "mongodb" => DatabaseType.MongoDB,
                _ => throw new NotSupportedException($"Tipo de base de datos no soportado: {_appSettings.Database.Type}")
            };
        }

        /// <summary>
        /// Genera el nombre de archivo de salida
        /// </summary>
        public string GenerateOutputFileName(string? customFileName = null)
        {
            if (!string.IsNullOrWhiteSpace(customFileName))
            {
                return customFileName;
            }

            var timestamp = DateTime.Now.ToString(_appSettings.Script.OutputFileTimestampFormat);
            var extension = GetDatabaseType() == DatabaseType.SqlServer ? "sql" : "js";
            
            var fileName = $"{_appSettings.Script.OutputFilePrefix}_{_appSettings.Tenant.Code}_{timestamp}.{extension}";
            
            // Limpiar caracteres inválidos
            fileName = fileName.Replace("__", "_").TrimStart('_');

            return Path.Combine(_appSettings.Paths.OutputDirectory, fileName);
        }

        /// <summary>
        /// Imprime la configuración cargada (para debug)
        /// </summary>
        public void PrintConfiguration()
        {
            Console.WriteLine("═══════════════════════════════════════════════════════");
            Console.WriteLine("CONFIGURACIÓN CARGADA");
            Console.WriteLine("═══════════════════════════════════════════════════════");
            Console.WriteLine($"Entorno: {_commandLineOptions.Environment}");
            Console.WriteLine($"Tenant Code: {_appSettings.Tenant.Code}");
            Console.WriteLine($"Tenant Name: {_appSettings.Tenant.Name}");
            Console.WriteLine();
            Console.WriteLine("Base de Datos:");
            Console.WriteLine($"  Tipo: {_appSettings.Database.Type}");
            Console.WriteLine($"  Connection String: {MaskConnectionString(_appSettings.Database.ConnectionString)}");
            Console.WriteLine($"  Schema: {_appSettings.Database.DefaultSchema}");
            Console.WriteLine($"  Target Schema: {_appSettings.Database.TargetSchema}");
            Console.WriteLine();
            Console.WriteLine("Script:");
            Console.WriteLine($"  Escenario: {_appSettings.Script.DefaultScenario}");
            Console.WriteLine($"  Transacciones: {_appSettings.Script.UseTransactions}");
            Console.WriteLine($"  Comentarios: {_appSettings.Script.IncludeComments}");
            Console.WriteLine($"  Batch Size: {_appSettings.Script.BatchSize}");
            Console.WriteLine();
            Console.WriteLine("Rutas:");
            Console.WriteLine($"  Output: {_appSettings.Paths.OutputDirectory}");
            Console.WriteLine($"  Backup: {_appSettings.Paths.BackupDirectory}");
            Console.WriteLine($"  Logs: {_appSettings.Logging.LogFilePath}");
            Console.WriteLine("═══════════════════════════════════════════════════════");
            Console.WriteLine();
        }

        /// <summary>
        /// Enmascara la cadena de conexión para no mostrar contraseñas
        /// </summary>
        private string MaskConnectionString(string connectionString)
        {
            if (string.IsNullOrWhiteSpace(connectionString))
                return "[No configurado]";

            var masked = connectionString;
            
            // Enmascarar password en SQL Server
            if (masked.Contains("Password=", StringComparison.OrdinalIgnoreCase))
            {
                masked = System.Text.RegularExpressions.Regex.Replace(
                    masked, 
                    @"Password=([^;]+)", 
                    "Password=***", 
                    System.Text.RegularExpressions.RegexOptions.IgnoreCase);
            }

            // Enmascarar password en MongoDB
            if (masked.Contains("://") && masked.Contains("@"))
            {
                masked = System.Text.RegularExpressions.Regex.Replace(
                    masked, 
                    @"://([^:]+):([^@]+)@", 
                    "://$1:***@");
            }

            return masked;
        }

        /// <summary>
        /// Obtiene la configuración de una tabla específica desde appsettings
        /// </summary>
        public TableConfiguration? GetTableConfiguration(string tableName)
        {
            return _appSettings.Tenant.Tables
                .FirstOrDefault(t => t.TableName.Equals(tableName, StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>
        /// Crea metadatos de tabla desde la configuración
        /// </summary>
        public TableMetadata? CreateTableMetadataFromConfig(string tableName)
        {
            var tableConfig = GetTableConfiguration(tableName);
            if (tableConfig == null)
                return null;

            var builder = new TableMetadataBuilder(tableConfig.TableName, tableConfig.Schema)
                .WithPrimaryKey(tableConfig.PrimaryKey);

            foreach (var fk in tableConfig.ForeignKeys)
            {
                builder.AddForeignKey(
                    fk.ConstraintName,
                    fk.Column,
                    fk.ReferencedTable,
                    fk.ReferencedColumn,
                    fk.ReferencedSchema);
            }

            return builder.Build();
        }
    }
}
