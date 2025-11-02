# Estructura del Proyecto

```
CascadeDeleteScriptGenerator/
│
├── 📁 Configuration/              # Sistema de configuración
│   ├── AppSettings.cs            # Modelos de configuración
│   ├── CommandLineOptions.cs    # Opciones de línea de comandos
│   └── ConfigurationManager.cs  # Gestor de configuración con precedencia
│
├── 📁 Models/                     # Modelos de dominio
│   └── TableMetadata.cs          # Metadatos de tablas y opciones
│
├── 📁 Generators/                 # Generadores de scripts
│   ├── SqlScriptGenerator.cs     # Generador para SQL Server
│   └── MongoDbScriptGenerator.cs # Generador para MongoDB
│
├── 📁 Examples/                   # Ejemplos de uso
│   └── Program.cs                # Punto de entrada y ejemplos
│
├── 📁 output/                     # Scripts generados (auto-creado)
│   ├── dev/
│   ├── prod/
│   │   ├── tenantA/
│   │   └── tenantB/
│   └── ...
│
├── 📁 logs/                       # Archivos de log (auto-creado)
│   ├── app.log
│   ├── dev.log
│   └── prod_tenantA.log
│
├── 📁 backups/                    # Backups (auto-creado)
│   └── ...
│
├── 📄 appsettings.json                          # Configuración base
├── 📄 appsettings.Development.json              # Configuración Development
├── 📄 appsettings.Production.json               # Configuración Production
├── 📄 appsettings.Production.TENANT_A.json      # Tenant A específico
├── 📄 appsettings.Production.TENANT_B.json      # Tenant B específico
│
├── 📄 CascadeDeleteOrchestrator.cs              # Orquestador principal
├── 📄 CascadeDeleteScriptGenerator.csproj       # Archivo de proyecto
│
├── 📄 README.md                   # Documentación principal
├── 📄 CONFIGURATION_GUIDE.md      # Guía de configuración
├── 📄 QUICK_REFERENCE.md          # Referencia rápida de comandos
│
├── 📄 run-example.bat             # Script de ejemplo (Windows CMD)
└── 📄 run-example.ps1             # Script de ejemplo (PowerShell)
```

## Componentes Principales

### 1. Sistema de Configuración

#### `Configuration/AppSettings.cs`
Define la estructura de configuración con estas secciones:
- **Database**: Tipo, conexión, schemas
- **Script**: Opciones de generación
- **Logging**: Configuración de logs
- **Paths**: Directorios de salida
- **Tenant**: Configuración específica por cliente

#### `Configuration/CommandLineOptions.cs`
Define todos los parámetros de línea de comandos disponibles.

#### `Configuration/ConfigurationManager.cs`
Gestiona la carga de configuración con esta precedencia:
1. appsettings.json
2. appsettings.{Environment}.json
3. appsettings.{Environment}.{TenantCode}.json
4. Variables de entorno
5. Línea de comandos

### 2. Modelos de Dominio

#### `Models/TableMetadata.cs`
- `TableMetadata`: Representa una tabla/colección
- `ForeignKeyRelation`: Representa una relación FK
- `ScriptGenerationOptions`: Opciones de generación
- `ScenarioType`: Enum de escenarios (1=Mover, 2=Eliminar)
- `DatabaseType`: Enum de tipos de BD (SqlServer, MongoDB)
- `TableConfiguration`: Config desde appsettings
- `ForeignKeyConfiguration`: Config de FK desde appsettings

### 3. Generadores de Scripts

#### `Generators/SqlScriptGenerator.cs`
Genera scripts SQL Server:
- **Escenario 1**: Mover tabla completa a otro schema
  - Crea schema destino
  - Deshabilita constraints
  - Copia datos
  - Recrea constraints
  - Elimina originales
  
- **Escenario 2**: Eliminar registros específicos
  - Tabla temporal con IDs
  - Elimina en cascada (dependientes primero)
  - Elimina tabla principal
  - Limpia temporales

#### `Generators/MongoDbScriptGenerator.cs`
Genera scripts MongoDB (JavaScript):
- **Escenario 1**: Mover colección
  - Copia documentos en lotes
  - Copia índices
  - Elimina originales
  
- **Escenario 2**: Eliminar documentos
  - Obtiene IDs a eliminar
  - Elimina en cascada
  - Elimina principales

### 4. Orquestador

#### `CascadeDeleteOrchestrator.cs`
- Coordina la generación de scripts
- Selecciona generador según tipo de BD
- Valida opciones
- Guarda scripts en archivos

#### `TableMetadataBuilder`
Builder pattern para construir metadatos de tablas de forma fluida.

### 5. Programa Principal

#### `Examples/Program.cs`
Punto de entrada que:
- Sin argumentos: Ejecuta ejemplos predefinidos
- Con argumentos: Usa sistema de configuración
- Parsea argumentos con CommandLineParser
- Carga configuración con precedencia
- Genera scripts según parámetros

## Flujo de Ejecución

```
1. Usuario ejecuta con argumentos
   ↓
2. CommandLineParser parsea argumentos
   ↓
3. ConfigurationManager carga archivos según Environment y TenantCode
   ↓
4. Se aplican sobrescrituras de línea de comandos
   ↓
5. Se valida la configuración
   ↓
6. Se crea ScriptGenerationOptions
   ↓
7. CascadeDeleteOrchestrator selecciona generador
   ↓
8. SqlScriptGenerator o MongoDbScriptGenerator genera script
   ↓
9. Script se guarda en disco (o se muestra si es --dryRun)
   ↓
10. Se muestra confirmación y advertencias
```

## Archivos de Configuración

### Jerarquía de Carga

```
appsettings.json                                  (Siempre se carga)
    ↓
appsettings.Development.json                      (Si --environment Development)
    ↓
appsettings.Development.TENANT_X.json             (Si --tenantCode TENANT_X)
    ↓
Variables de entorno                              (Sobrescribe propiedades)
    ↓
Línea de comandos                                 (Máxima precedencia)
```

### Ejemplo de Merge

**appsettings.json:**
```json
{
  "Database": {
    "Type": "SqlServer",
    "BatchSize": 1000
  }
}
```

**appsettings.Production.json:**
```json
{
  "Database": {
    "Type": "SqlServer",
    "BatchSize": 5000
  }
}
```

**appsettings.Production.TENANT_A.json:**
```json
{
  "Database": {
    "ConnectionString": "Server=tenant-server;..."
  }
}
```

**Comando:**
```powershell
dotnet run -- -e Production -t TENANT_A --batchSize 10000
```

**Resultado final:**
```json
{
  "Database": {
    "Type": "SqlServer",
    "BatchSize": 10000,  // ← De línea de comandos
    "ConnectionString": "Server=tenant-server;..."  // ← De TENANT_A
  }
}
```

## Extensibilidad

### Agregar Nuevo Tipo de Base de Datos

1. Agregar enum en `Models/TableMetadata.cs`:
   ```csharp
   public enum DatabaseType {
       SqlServer,
       MongoDB,
       PostgreSQL  // ← Nuevo
   }
   ```

2. Crear generador `Generators/PostgreSqlScriptGenerator.cs`

3. Actualizar `CascadeDeleteOrchestrator.cs`:
   ```csharp
   case DatabaseType.PostgreSQL:
       var pgGenerator = new PostgreSqlScriptGenerator(_options);
       return pgGenerator.GenerateScript(headerTable, allTables);
   ```

### Agregar Nueva Configuración

1. Agregar propiedad en `Configuration/AppSettings.cs`:
   ```csharp
   public class AppSettings {
       public NotificationSettings Notifications { get; set; }
   }
   ```

2. Agregar en `appsettings.json`:
   ```json
   {
       "Notifications": {
           "Email": "admin@example.com"
       }
   }
   ```

3. Usar en código:
   ```csharp
   var email = configManager.AppSettings.Notifications.Email;
   ```

## Compilación y Despliegue

### Desarrollo
```powershell
dotnet run
```

### Release
```powershell
dotnet publish -c Release -r win-x64 --self-contained
```

### Ejecutable Único
```powershell
dotnet publish -c Release -r win-x64 -p:PublishSingleFile=true
```

El ejecutable resultante incluye todas las dependencias y puede ejecutarse sin .NET SDK instalado.
