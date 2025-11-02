namespace CascadeDeleteScriptGenerator.Models
{
    /// <summary>
    /// Representa los metadatos de una tabla/colección
    /// </summary>
    public class TableMetadata
    {
        public string Schema { get; set; }
        public string TableName { get; set; }
        public string PrimaryKey { get; set; }
        public List<ForeignKeyRelation> ForeignKeys { get; set; } = new List<ForeignKeyRelation>();
        public List<ForeignKeyRelation> ReferencedBy { get; set; } = new List<ForeignKeyRelation>();

        public string FullName => string.IsNullOrEmpty(Schema) 
            ? TableName 
            : $"{Schema}.{TableName}";
    }

    /// <summary>
    /// Representa una relación de clave foránea
    /// </summary>
    public class ForeignKeyRelation
    {
        public string ConstraintName { get; set; }
        public string ForeignKeyColumn { get; set; }
        public string ReferencedSchema { get; set; }
        public string ReferencedTable { get; set; }
        public string ReferencedColumn { get; set; }
        
        public string ReferencedFullName => string.IsNullOrEmpty(ReferencedSchema) 
            ? ReferencedTable 
            : $"{ReferencedSchema}.{ReferencedTable}";
    }

    /// <summary>
    /// Opciones para la generación de scripts
    /// </summary>
    public class ScriptGenerationOptions
    {
        /// <summary>
        /// Escenario 1: Mover/renombrar tabla completa
        /// Escenario 2: Eliminar registros específicos
        /// </summary>
        public ScenarioType Scenario { get; set; }
        
        /// <summary>
        /// Para escenario 1: nombre del schema/base de datos destino
        /// </summary>
        public string TargetSchema { get; set; }
        
        /// <summary>
        /// Para escenario 2: condición WHERE para filtrar registros
        /// Ejemplo: "Id = 123" o "FechaCreacion < '2020-01-01'"
        /// </summary>
        public string WhereCondition { get; set; }
        
        /// <summary>
        /// Genera scripts con transacciones
        /// </summary>
        public bool UseTransactions { get; set; } = true;
        
        /// <summary>
        /// Incluye comentarios explicativos en los scripts
        /// </summary>
        public bool IncludeComments { get; set; } = true;
        
        /// <summary>
        /// Para MongoDB: tamaño del lote para operaciones masivas
        /// </summary>
        public int BatchSize { get; set; } = 1000;
    }

    public enum ScenarioType
    {
        /// <summary>
        /// Mover/renombrar tabla completa con todas sus dependencias
        /// </summary>
        MoveCompleteTable = 1,
        
        /// <summary>
        /// Eliminar registros específicos en cascada
        /// </summary>
        DeleteSpecificRecords = 2
    }

    public enum DatabaseType
    {
        SqlServer,
        MongoDB
    }
}
