# Generador de Scripts de Eliminación en Cascada

Solución en C# para generar scripts de eliminación en cascada respetando claves foráneas, tanto para **SQL Server** como **MongoDB**.

## � Licencia

**Copyright (c) 2025 jmcasal**

Este proyecto está licenciado bajo la **Licencia MIT**, una de las licencias más permisivas disponibles.

Esto significa que puedes:
- ✅ Usar el código comercialmente
- ✅ Modificar el código
- ✅ Distribuir el código
- ✅ Usar el código en proyectos privados
- ✅ Sublicenciar el código

Ver el archivo [LICENSE](LICENSE) para más detalles.

## �📋 Características

- ✅ **Dos escenarios soportados:**
  - **Escenario 1:** Mover/renombrar tabla completa a otro schema/base de datos
  - **Escenario 2:** Eliminar registros específicos en cascada

- ✅ **Dos motores de base de datos:**
  - SQL Server
  - MongoDB

- ✅ **Analizador de Base de Datos:**
  - **Generar reportes** de dependencias de una tabla
  - **Generar configuración JSON** automáticamente para appsettings
  - Detecta claves primarias y foráneas automáticamente
  - Muestra orden de eliminación en cascada

- ✅ **Características adicionales:**
  - Manejo de transacciones
  - Comentarios explicativos en los scripts
  - Validación de relaciones y claves foráneas
  - Builder pattern para facilitar la construcción de metadatos
  - Sistema de configuración por capas (appsettings + línea de comandos)

## 🏗️ Estructura del Proyecto

```
CascadeDeleteScriptGenerator/
├── Models/
│   └── TableMetadata.cs           # Modelos de datos y opciones
├── Generators/
│   ├── SqlScriptGenerator.cs      # Generador para SQL Server
│   └── MongoDbScriptGenerator.cs  # Generador para MongoDB
├── CascadeDeleteOrchestrator.cs   # Clase orquestadora principal
└── Examples/
    └── Program.cs                  # Ejemplos de uso
```

## 🚀 Uso Rápido

### Paso 1: Analizar tu Base de Datos (Nuevo!)

```powershell
# Generar reporte de dependencias de una tabla
dotnet run -- --report --table Pedidos -e Development

# Generar configuración JSON para appsettings
dotnet run -- --analyze --table Pedidos -e Development -o "config.json"
```

Ver [ANALYZE_GUIDE.md](ANALYZE_GUIDE.md) para más detalles.

### Paso 2: Generar Scripts

```powershell
# Ejecutar con configuración de Production y Tenant específico
dotnet run -- --environment Production --tenantCode TENANT_A --table Pedidos --scenario 2

# Ver todas las opciones
dotnet run -- --help
```

Ver [CONFIGURATION_GUIDE.md](CONFIGURATION_GUIDE.md) para más detalles.

### Opción B: Uso Programático

### Escenario 1: SQL Server - Mover tabla completa

```csharp
// 1. Definir la tabla principal
var pedidos = new TableMetadataBuilder("Pedidos", "dbo")
    .WithPrimaryKey("PedidoId")
    .AddReferencedBy("FK_DetallesPedido_Pedidos", "PedidoId", "DetallesPedido", "PedidoId")
    .Build();

// 2. Definir tablas dependientes
var detallesPedido = new TableMetadataBuilder("DetallesPedido", "dbo")
    .WithPrimaryKey("DetalleId")
    .AddForeignKey("FK_DetallesPedido_Pedidos", "PedidoId", "Pedidos", "PedidoId")
    .Build();

// 3. Crear diccionario con todas las tablas
var allTables = new Dictionary<string, TableMetadata>
{
    { "dbo.Pedidos", pedidos },
    { "dbo.DetallesPedido", detallesPedido }
};

// 4. Configurar opciones
var options = new ScriptGenerationOptions
{
    Scenario = ScenarioType.MoveCompleteTable,
    TargetSchema = "Historico",
    UseTransactions = true,
    IncludeComments = true
};

// 5. Generar script
var orchestrator = CascadeDeleteOrchestrator.ForSqlServer(options);
orchestrator.GenerateScriptToFile(pedidos, allTables, "output/script.sql");
```

### Escenario 2: SQL Server - Eliminar registros específicos

```csharp
var options = new ScriptGenerationOptions
{
    Scenario = ScenarioType.DeleteSpecificRecords,
    WhereCondition = "FechaCreacion < '2020-01-01' AND Estado = 'CANCELADO'",
    UseTransactions = true,
    IncludeComments = true
};

var orchestrator = CascadeDeleteOrchestrator.ForSqlServer(options);
orchestrator.GenerateScriptToFile(pedidos, allTables, "output/delete_old_records.sql");
```

### MongoDB - Mover colección

```csharp
var pedidos = new TableMetadataBuilder("pedidos", "tienda")
    .WithPrimaryKey("_id")
    .AddReferencedBy("ref_pedidos", "pedidoId", "detallesPedido", "_id")
    .Build();

var options = new ScriptGenerationOptions
{
    Scenario = ScenarioType.MoveCompleteTable,
    TargetSchema = "tienda_historico",
    UseTransactions = true,
    BatchSize = 1000
};

var orchestrator = CascadeDeleteOrchestrator.ForMongoDB(options);
orchestrator.GenerateScriptToFile(pedidos, allCollections, "output/move_collection.js");
```

### MongoDB - Eliminar documentos específicos

```csharp
var options = new ScriptGenerationOptions
{
    Scenario = ScenarioType.DeleteSpecificRecords,
    WhereCondition = "estado = 'CANCELADO'",
    UseTransactions = true,
    BatchSize = 500
};

var orchestrator = CascadeDeleteOrchestrator.ForMongoDB(options);
orchestrator.GenerateScriptToFile(pedidos, allCollections, "output/delete_docs.js");
```

## 📝 Modelos Principales

### TableMetadata
Representa los metadatos de una tabla/colección:
- `Schema`: Schema o base de datos
- `TableName`: Nombre de la tabla/colección
- `PrimaryKey`: Clave primaria
- `ForeignKeys`: Lista de claves foráneas que esta tabla tiene
- `ReferencedBy`: Lista de tablas que referencian a esta tabla

### ScriptGenerationOptions
Opciones para la generación de scripts:
- `Scenario`: Tipo de escenario (1 o 2)
- `TargetSchema`: Schema destino (escenario 1)
- `WhereCondition`: Condición para filtrar registros (escenario 2)
- `UseTransactions`: Usar transacciones
- `IncludeComments`: Incluir comentarios
- `BatchSize`: Tamaño del lote para MongoDB

## 🎯 Casos de Uso

### 1. Archivado de datos antiguos
Mover pedidos antiguos y sus relaciones a un schema de histórico:
```csharp
Scenario = ScenarioType.MoveCompleteTable,
TargetSchema = "Historico"
```

### 2. Limpieza de datos
Eliminar registros cancelados o inválidos con todas sus dependencias:
```csharp
Scenario = ScenarioType.DeleteSpecificRecords,
WhereCondition = "Estado = 'CANCELADO' OR EsInvalido = 1"
```

### 3. GDPR / Derecho al olvido
Eliminar todos los datos de un cliente específico:
```csharp
Scenario = ScenarioType.DeleteSpecificRecords,
WhereCondition = "ClienteId = 12345"
```

## ⚙️ Cómo funciona

### SQL Server - Escenario 1 (Mover tabla)
1. Crea el schema destino si no existe
2. Deshabilita constraints de claves foráneas
3. Copia datos a nuevas tablas en el schema destino
4. Recrea constraints en las nuevas tablas
5. Elimina tablas originales

### SQL Server - Escenario 2 (Eliminar registros)
1. Crea tabla temporal con IDs a eliminar
2. Elimina registros de tablas dependientes (en orden inverso)
3. Elimina registros de la tabla principal
4. Limpia tabla temporal

### MongoDB - Escenario 1 (Mover colección)
1. Conecta a base de datos origen y destino
2. Copia documentos en lotes (batch)
3. Copia índices
4. Elimina colecciones originales

### MongoDB - Escenario 2 (Eliminar documentos)
1. Obtiene IDs de documentos a eliminar
2. Elimina documentos de colecciones dependientes
3. Elimina documentos de la colección principal

## 🔍 Ejemplos incluidos

Ejecuta `Program.cs` para generar scripts de ejemplo:

1. **SQL Server - Mover tabla completa** → `sql_escenario1_mover_tabla.sql`
2. **SQL Server - Eliminar registros específicos** → `sql_escenario2_eliminar_registros.sql`
3. **MongoDB - Mover colección** → `mongo_escenario1_mover_coleccion.js`
4. **MongoDB - Eliminar documentos** → `mongo_escenario2_eliminar_documentos.js`
5. **Ejemplo completo** → `ejemplo_completo_cliente_12345.sql`

## ⚠️ Advertencias

- **IMPORTANTE:** Los scripts generados modificarán o eliminarán datos. Siempre revisa y prueba en un entorno de desarrollo primero.
- Realiza backups antes de ejecutar los scripts en producción.
- Los scripts incluyen transacciones por defecto para permitir rollback en caso de error.
- Para MongoDB, las transacciones requieren replica set.

## ⚙️ Configuración

El sistema soporta configuración por capas:

1. **appsettings.json** - Configuración base
2. **appsettings.{Environment}.json** - Configuración del entorno (Development, Production, etc.)
3. **appsettings.{Environment}.{TenantCode}.json** - Configuración específica del tenant
4. **Línea de comandos** - Sobrescribe todo lo anterior

### Ejemplo de uso con configuración:

```powershell
# Development
dotnet run -- --environment Development --table Pedidos --scenario 2 --where "Estado = 'CANCELADO'"

# Production con tenant específico
dotnet run -- --environment Production --tenantCode TENANT_A --table Pedidos

# Ver configuración cargada
dotnet run -- --environment Production --tenantCode TENANT_A --verbose
```

Ver [CONFIGURATION_GUIDE.md](CONFIGURATION_GUIDE.md) para documentación completa.

## 🛠️ Requisitos

- .NET 8.0
- Para SQL Server: SQL Server 2016+ (para transacciones)
- Para MongoDB: MongoDB 4.0+ con replica set (para transacciones)

## 📄 Licencia

Este código es de ejemplo y puede ser adaptado según tus necesidades.
