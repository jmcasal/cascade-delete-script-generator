namespace CascadeDeleteScriptGenerator.Configuration
{
    /// <summary>
    /// Configuración principal de la aplicación
    /// </summary>
    public class AppSettings
    {
        /// <summary>
        /// Configuración de la base de datos
        /// </summary>
        public DatabaseSettings Database { get; set; } = new DatabaseSettings();

        /// <summary>
        /// Configuración de generación de scripts
        /// </summary>
        public ScriptSettings Script { get; set; } = new ScriptSettings();

        /// <summary>
        /// Configuración de logging
        /// </summary>
        public LoggingSettings Logging { get; set; } = new LoggingSettings();

        /// <summary>
        /// Configuración de rutas
        /// </summary>
        public PathSettings Paths { get; set; } = new PathSettings();

        /// <summary>
        /// Configuración específica del tenant
        /// </summary>
        public TenantSettings Tenant { get; set; } = new TenantSettings();
    }

    /// <summary>
    /// Configuración de base de datos
    /// </summary>
    public class DatabaseSettings
    {
        /// <summary>
        /// Tipo de base de datos: SqlServer, MongoDB
        /// </summary>
        public string Type { get; set; } = "SqlServer";

        /// <summary>
        /// Cadena de conexión
        /// </summary>
        public string ConnectionString { get; set; } = string.Empty;

        /// <summary>
        /// Schema por defecto (SQL Server) o Database (MongoDB)
        /// </summary>
        public string DefaultSchema { get; set; } = "dbo";

        /// <summary>
        /// Schema/Database de destino para escenario 1
        /// </summary>
        public string TargetSchema { get; set; } = "Historico";

        /// <summary>
        /// Timeout para operaciones en segundos
        /// </summary>
        public int TimeoutSeconds { get; set; } = 300;
    }

    /// <summary>
    /// Configuración de generación de scripts
    /// </summary>
    public class ScriptSettings
    {
        /// <summary>
        /// Escenario por defecto: 1 (Mover tabla) o 2 (Eliminar registros)
        /// </summary>
        public int DefaultScenario { get; set; } = 2;

        /// <summary>
        /// Usar transacciones en los scripts generados
        /// </summary>
        public bool UseTransactions { get; set; } = true;

        /// <summary>
        /// Incluir comentarios explicativos
        /// </summary>
        public bool IncludeComments { get; set; } = true;

        /// <summary>
        /// Tamaño de lote para operaciones masivas (MongoDB)
        /// </summary>
        public int BatchSize { get; set; } = 1000;

        /// <summary>
        /// Formato de fecha para nombres de archivos
        /// </summary>
        public string OutputFileTimestampFormat { get; set; } = "yyyyMMdd_HHmmss";

        /// <summary>
        /// Prefijo para archivos generados
        /// </summary>
        public string OutputFilePrefix { get; set; } = "cascade_delete";
    }

    /// <summary>
    /// Configuración de logging
    /// </summary>
    public class LoggingSettings
    {
        /// <summary>
        /// Nivel de log: Debug, Info, Warning, Error
        /// </summary>
        public string Level { get; set; } = "Info";

        /// <summary>
        /// Habilitar log en archivo
        /// </summary>
        public bool EnableFileLogging { get; set; } = true;

        /// <summary>
        /// Habilitar log en consola
        /// </summary>
        public bool EnableConsoleLogging { get; set; } = true;

        /// <summary>
        /// Ruta del archivo de log
        /// </summary>
        public string LogFilePath { get; set; } = "logs/app.log";
    }

    /// <summary>
    /// Configuración de rutas
    /// </summary>
    public class PathSettings
    {
        /// <summary>
        /// Directorio de salida para scripts generados
        /// </summary>
        public string OutputDirectory { get; set; } = "output";

        /// <summary>
        /// Directorio de backups
        /// </summary>
        public string BackupDirectory { get; set; } = "backups";

        /// <summary>
        /// Directorio de templates
        /// </summary>
        public string TemplateDirectory { get; set; } = "templates";
    }

    /// <summary>
    /// Configuración específica del tenant
    /// </summary>
    public class TenantSettings
    {
        /// <summary>
        /// Código del tenant
        /// </summary>
        public string Code { get; set; } = string.Empty;

        /// <summary>
        /// Nombre del tenant
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Tablas específicas del tenant a procesar
        /// </summary>
        public List<TableConfiguration> Tables { get; set; } = new List<TableConfiguration>();

        /// <summary>
        /// Configuración personalizada adicional
        /// </summary>
        public Dictionary<string, string> CustomSettings { get; set; } = new Dictionary<string, string>();
    }

    /// <summary>
    /// Configuración de una tabla específica
    /// </summary>
    public class TableConfiguration
    {
        /// <summary>
        /// Schema de la tabla
        /// </summary>
        public string Schema { get; set; } = "dbo";

        /// <summary>
        /// Nombre de la tabla
        /// </summary>
        public string TableName { get; set; } = string.Empty;

        /// <summary>
        /// Clave primaria
        /// </summary>
        public string PrimaryKey { get; set; } = "Id";

        /// <summary>
        /// Claves foráneas
        /// </summary>
        public List<ForeignKeyConfiguration> ForeignKeys { get; set; } = new List<ForeignKeyConfiguration>();

        /// <summary>
        /// Condición WHERE para escenario 2
        /// </summary>
        public string WhereCondition { get; set; } = string.Empty;
    }

    /// <summary>
    /// Configuración de una clave foránea
    /// </summary>
    public class ForeignKeyConfiguration
    {
        /// <summary>
        /// Nombre del constraint
        /// </summary>
        public string ConstraintName { get; set; } = string.Empty;

        /// <summary>
        /// Columna de la clave foránea
        /// </summary>
        public string Column { get; set; } = string.Empty;

        /// <summary>
        /// Tabla referenciada
        /// </summary>
        public string ReferencedTable { get; set; } = string.Empty;

        /// <summary>
        /// Schema de la tabla referenciada
        /// </summary>
        public string ReferencedSchema { get; set; } = "dbo";

        /// <summary>
        /// Columna referenciada
        /// </summary>
        public string ReferencedColumn { get; set; } = "Id";
    }
}
