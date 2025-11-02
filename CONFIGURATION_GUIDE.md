# Guía de Uso con Configuración

## Estructura de Archivos de Configuración

El sistema soporta múltiples niveles de configuración con precedencia:

```
1. appsettings.json                                    (Base)
2. appsettings.{Environment}.json                      (Específico del entorno)
3. appsettings.{Environment}.{TenantCode}.json         (Específico del entorno y tenant)
4. Línea de comandos                                   (Mayor precedencia)
```

## Ejemplos de Uso

### 1. Ejecutar sin argumentos (Ejemplos predefinidos)

```powershell
dotnet run
```

### 2. Usar configuración de Development

```powershell
dotnet run -- --environment Development --table Pedidos --scenario 2 --where "Estado = 'CANCELADO'"
```

**Archivos cargados:**
- `appsettings.json`
- `appsettings.Development.json`

### 3. Usar configuración de Production con Tenant específico

```powershell
dotnet run -- --environment Production --tenantCode TENANT_A --table Pedidos --scenario 2
```

**Archivos cargados:**
- `appsettings.json`
- `appsettings.Production.json`
- `appsettings.Production.TENANT_A.json`

### 4. Escenario 1: Mover tabla completa

```powershell
dotnet run -- --environment Production `
              --tenantCode TENANT_B `
              --scenario 1 `
              --table pedidos `
              --targetSchema tienda_historico
```

### 5. Escenario 2: Eliminar registros con condición

```powershell
dotnet run -- --environment Production `
              --tenantCode TENANT_A `
              --scenario 2 `
              --table Pedidos `
              --where "ClienteId = 12345 AND Estado = 'CANCELADO'" `
              --output "C:\Scripts\eliminar_cliente_12345.sql"
```

### 6. Sobrescribir configuración con línea de comandos

```powershell
dotnet run -- --environment Production `
              --database MongoDB `
              --connectionString "mongodb://localhost:27017/mydb" `
              --table pedidos `
              --scenario 2 `
              --where "estado = 'CANCELADO'" `
              --noTransaction `
              --batchSize 5000
```

### 7. Modo Dry-Run (ver script sin guardarlo)

```powershell
dotnet run -- --environment Development `
              --table Pedidos `
              --scenario 2 `
              --where "Estado = 'TEST'" `
              --dryRun
```

### 8. Modo Verbose (debug)

```powershell
dotnet run -- --environment Production `
              --tenantCode TENANT_A `
              --table Pedidos `
              --verbose
```

### 9. Usar archivo de configuración personalizado

```powershell
dotnet run -- --configFile "C:\Configs\mi-config.json" `
              --table Pedidos `
              --scenario 2
```

## Parámetros de Línea de Comandos

| Parámetro | Alias | Descripción | Ejemplo |
|-----------|-------|-------------|---------|
| `--environment` | `-e` | Entorno (Development, Production, etc.) | `--environment Production` |
| `--tenantCode` | `-t` | Código del tenant | `--tenantCode TENANT_A` |
| `--scenario` | `-s` | Escenario (1=Mover, 2=Eliminar) | `--scenario 2` |
| `--database` | `-d` | Tipo de BD (SqlServer, MongoDB) | `--database SqlServer` |
| `--connectionString` | `-c` | Cadena de conexión | `--connectionString "Server=..."` |
| `--where` | `-w` | Condición WHERE | `--where "Id > 1000"` |
| `--targetSchema` | | Schema destino (Escenario 1) | `--targetSchema Historico` |
| `--output` | `-o` | Archivo de salida | `--output script.sql` |
| `--table` | | Tabla principal | `--table Pedidos` |
| `--schema` | | Schema de la tabla | `--schema dbo` |
| `--noTransaction` | | Deshabilitar transacciones | `--noTransaction` |
| `--noComments` | | Sin comentarios | `--noComments` |
| `--batchSize` | | Tamaño de lote (MongoDB) | `--batchSize 1000` |
| `--verbose` | `-v` | Salida detallada | `--verbose` |
| `--dryRun` | | No guardar archivo | `--dryRun` |
| `--configFile` | | Archivo config personalizado | `--configFile config.json` |

## Estructura de appsettings.json

```json
{
  "Database": {
    "Type": "SqlServer",
    "ConnectionString": "Server=...;Database=...;",
    "DefaultSchema": "dbo",
    "TargetSchema": "Historico",
    "TimeoutSeconds": 300
  },
  "Script": {
    "DefaultScenario": 2,
    "UseTransactions": true,
    "IncludeComments": true,
    "BatchSize": 1000,
    "OutputFileTimestampFormat": "yyyyMMdd_HHmmss",
    "OutputFilePrefix": "cascade_delete"
  },
  "Logging": {
    "Level": "Info",
    "EnableFileLogging": true,
    "EnableConsoleLogging": true,
    "LogFilePath": "logs/app.log"
  },
  "Paths": {
    "OutputDirectory": "output",
    "BackupDirectory": "backups",
    "TemplateDirectory": "templates"
  },
  "Tenant": {
    "Code": "",
    "Name": "Default",
    "Tables": [
      {
        "Schema": "dbo",
        "TableName": "Pedidos",
        "PrimaryKey": "PedidoId",
        "WhereCondition": "Estado = 'CANCELADO'",
        "ForeignKeys": []
      }
    ],
    "CustomSettings": {}
  }
}
```

## Configuración por Tenant

Para configurar un tenant específico, crea:

**appsettings.Production.MI_TENANT.json**

```json
{
  "Database": {
    "ConnectionString": "Server=tenant-server;Database=TenantDB;..."
  },
  "Tenant": {
    "Code": "MI_TENANT",
    "Name": "Mi Empresa S.A.",
    "Tables": [
      {
        "Schema": "dbo",
        "TableName": "Pedidos",
        "PrimaryKey": "PedidoId",
        "WhereCondition": "ClienteId = 999",
        "ForeignKeys": [
          {
            "ConstraintName": "FK_DetallesPedido_Pedidos",
            "Column": "PedidoId",
            "ReferencedTable": "DetallesPedido",
            "ReferencedSchema": "dbo",
            "ReferencedColumn": "PedidoId"
          }
        ]
      }
    ],
    "CustomSettings": {
      "NotificationEmail": "admin@miempresa.com"
    }
  }
}
```

Luego ejecuta:

```powershell
dotnet run -- --environment Production --tenantCode MI_TENANT --table Pedidos
```

## Variables de Entorno

Puedes usar variables de entorno para valores sensibles:

```json
{
  "Database": {
    "ConnectionString": "Server=...;Password=${DB_PASSWORD};..."
  }
}
```

Luego establece la variable:

```powershell
$env:DB_PASSWORD = "mi_password_seguro"
dotnet run -- --environment Production
```

## Ver Ayuda

```powershell
dotnet run -- --help
```

## Precedencia de Configuración

Si defines el mismo valor en múltiples lugares, se usa este orden (último gana):

1. `appsettings.json`
2. `appsettings.Development.json`
3. `appsettings.Development.TENANT_X.json`
4. Variables de entorno
5. Línea de comandos

**Ejemplo:**

- `appsettings.json` dice `"BatchSize": 1000`
- `appsettings.Production.json` dice `"BatchSize": 5000`
- Línea de comandos dice `--batchSize 10000`

**Resultado:** Se usa `10000`
