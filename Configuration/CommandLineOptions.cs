using CommandLine;

namespace CascadeDeleteScriptGenerator.Configuration
{
    /// <summary>
    /// Opciones de línea de comandos
    /// </summary>
    public class CommandLineOptions
    {
        [Option('e', "environment", Required = false, Default = "Development", 
            HelpText = "Entorno de ejecución (Development, Staging, Production, etc.)")]
        public string Environment { get; set; } = "Development";

        [Option('t', "tenantCode", Required = false, Default = "", 
            HelpText = "Código del tenant (opcional, para configuración específica por tenant)")]
        public string TenantCode { get; set; } = string.Empty;

        [Option('s', "scenario", Required = false, Default = 0, 
            HelpText = "Escenario: 1 = Mover tabla completa, 2 = Eliminar registros específicos")]
        public int Scenario { get; set; } = 0;

        [Option('d', "database", Required = false, Default = "", 
            HelpText = "Tipo de base de datos: SqlServer, MongoDB")]
        public string DatabaseType { get; set; } = string.Empty;

        [Option('c', "connectionString", Required = false, Default = "", 
            HelpText = "Cadena de conexión (sobrescribe la del appsettings)")]
        public string ConnectionString { get; set; } = string.Empty;

        [Option('w', "where", Required = false, Default = "", 
            HelpText = "Condición WHERE para el escenario 2")]
        public string WhereCondition { get; set; } = string.Empty;

        [Option("targetSchema", Required = false, Default = "", 
            HelpText = "Schema destino para el escenario 1")]
        public string TargetSchema { get; set; } = string.Empty;

        [Option('o', "output", Required = false, Default = "", 
            HelpText = "Ruta del archivo de salida")]
        public string OutputPath { get; set; } = string.Empty;

        [Option("table", Required = false, Default = "", 
            HelpText = "Nombre de la tabla principal")]
        public string TableName { get; set; } = string.Empty;

        [Option("schema", Required = false, Default = "dbo", 
            HelpText = "Schema de la tabla principal")]
        public string Schema { get; set; } = "dbo";

        [Option("noTransaction", Required = false, Default = false, 
            HelpText = "Deshabilitar transacciones en el script generado")]
        public bool NoTransaction { get; set; } = false;

        [Option("noComments", Required = false, Default = false, 
            HelpText = "No incluir comentarios en el script generado")]
        public bool NoComments { get; set; } = false;

        [Option("batchSize", Required = false, Default = 0, 
            HelpText = "Tamaño de lote para operaciones masivas (MongoDB)")]
        public int BatchSize { get; set; } = 0;

        [Option('v', "verbose", Required = false, Default = false, 
            HelpText = "Habilitar salida detallada")]
        public bool Verbose { get; set; } = false;

        [Option("dryRun", Required = false, Default = false, 
            HelpText = "Modo prueba: generar script pero no guardarlo")]
        public bool DryRun { get; set; } = false;

        [Option("configFile", Required = false, Default = "", 
            HelpText = "Ruta a un archivo de configuración JSON personalizado")]
        public string ConfigFile { get; set; } = string.Empty;

        [Option("analyze", Required = false, Default = false, 
            HelpText = "Analizar tabla y generar configuración JSON de dependencias")]
        public bool Analyze { get; set; } = false;

        [Option("report", Required = false, Default = false, 
            HelpText = "Generar reporte de dependencias de una tabla")]
        public bool Report { get; set; } = false;
    }
}
