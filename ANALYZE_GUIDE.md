# Guía de Análisis de Base de Datos

## Comandos de Análisis

La herramienta incluye un analizador de base de datos que te ayuda a:
1. **Generar reportes** de dependencias de una tabla
2. **Generar configuración JSON** lista para copiar a appsettings

## 1. Generar Reporte de Dependencias

Este comando analiza una tabla y muestra todas sus dependencias:

### Uso Básico

```powershell
dotnet run -- --report `
    --table Pedidos `
    --schema dbo `
    -c "Server=localhost;Database=MyDB;Trusted_Connection=True;"
```

### Usando ConnectionString desde appsettings

```powershell
dotnet run -- --report --table Pedidos -e Development
```

### Ejemplo de Salida

```
╔══════════════════════════════════════════════════════════════╗
║  REPORTE DE DEPENDENCIAS: dbo.Pedidos
╚══════════════════════════════════════════════════════════════╝

📌 Clave Primaria: PedidoId

🔗 Esta tabla REFERENCIA a 2 tabla(s):
   ├─ ClienteId → dbo.Clientes.ClienteId
   │  (Constraint: FK_Pedidos_Clientes)
   ├─ EmpleadoId → dbo.Empleados.EmpleadoId
   │  (Constraint: FK_Pedidos_Empleados)

⬅️  3 tabla(s) REFERENCIAN a esta:
   ├─ dbo.DetallesPedido
   │  └─ PedidoId → PedidoId
   ├─ dbo.Pagos
   │  └─ PedidoId → PedidoId
   ├─ dbo.Envios
   │  └─ PedidoId → PedidoId

═══════════════════════════════════════════════════════════════
ORDEN DE ELIMINACIÓN (Escenario 2):
═══════════════════════════════════════════════════════════════
1. dbo.DetallesPedido
2. dbo.Pagos
3. dbo.Envios
4. dbo.Pedidos (Tabla principal)
```

## 2. Generar Configuración JSON

Este comando genera la configuración JSON lista para copiar a tu appsettings:

### Uso Básico

```powershell
dotnet run -- --analyze `
    --table Pedidos `
    --schema dbo `
    -c "Server=localhost;Database=MyDB;Trusted_Connection=True;" `
    -o "config_pedidos.json"
```

### Sin especificar archivo (muestra en consola)

```powershell
dotnet run -- --analyze --table Pedidos --schema dbo -e Development
```

### Ejemplo de Salida (config_pedidos.json)

```json
// ================================================================
// Configuración generada para tabla: dbo.Pedidos
// Fecha: 2025-11-02 10:30:00
// ================================================================
// NOTA: Esta configuración incluye:
//   - Tabla principal: dbo.Pedidos
//   - Tablas que referencian a Pedidos: 3
//
// INSTRUCCIONES:
// 1. Actualice 'Code' y 'Name' en la sección Tenant
// 2. Agregue 'WhereCondition' en la tabla principal si necesita escenario 2
// 3. Copie esta sección 'Tenant' a su archivo appsettings.{Environment}.{TenantCode}.json
// ================================================================

{
  "tenant": {
    "code": "YOUR_TENANT_CODE",
    "name": "Your Tenant Name",
    "tables": [
      {
        "schema": "dbo",
        "tableName": "Pedidos",
        "primaryKey": "PedidoId",
        "whereCondition": "",
        "foreignKeys": [
          {
            "constraintName": "FK_Pedidos_Clientes",
            "column": "ClienteId",
            "referencedSchema": "dbo",
            "referencedTable": "Clientes",
            "referencedColumn": "ClienteId"
          },
          {
            "constraintName": "FK_Pedidos_Empleados",
            "column": "EmpleadoId",
            "referencedSchema": "dbo",
            "referencedTable": "Empleados",
            "referencedColumn": "EmpleadoId"
          }
        ]
      },
      {
        "schema": "dbo",
        "tableName": "DetallesPedido",
        "primaryKey": "DetalleId",
        "whereCondition": "",
        "foreignKeys": [
          {
            "constraintName": "FK_DetallesPedido_Pedidos",
            "column": "PedidoId",
            "referencedSchema": "dbo",
            "referencedTable": "Pedidos",
            "referencedColumn": "PedidoId"
          },
          {
            "constraintName": "FK_DetallesPedido_Productos",
            "column": "ProductoId",
            "referencedSchema": "dbo",
            "referencedTable": "Productos",
            "referencedColumn": "ProductoId"
          }
        ]
      },
      {
        "schema": "dbo",
        "tableName": "Pagos",
        "primaryKey": "PagoId",
        "whereCondition": "",
        "foreignKeys": [
          {
            "constraintName": "FK_Pagos_Pedidos",
            "column": "PedidoId",
            "referencedSchema": "dbo",
            "referencedTable": "Pedidos",
            "referencedColumn": "PedidoId"
          }
        ]
      },
      {
        "schema": "dbo",
        "tableName": "Envios",
        "primaryKey": "EnvioId",
        "whereCondition": "",
        "foreignKeys": [
          {
            "constraintName": "FK_Envios_Pedidos",
            "column": "PedidoId",
            "referencedSchema": "dbo",
            "referencedTable": "Pedidos",
            "referencedColumn": "PedidoId"
          }
        ]
      }
    ]
  }
}
```

## 3. Workflow Completo

### Paso 1: Analizar y generar reporte

```powershell
# Ver qué dependencias tiene la tabla
dotnet run -- --report --table Pedidos -e Production
```

### Paso 2: Generar configuración JSON

```powershell
# Generar el JSON de configuración
dotnet run -- --analyze --table Pedidos -e Production -o "temp_config.json"
```

### Paso 3: Copiar a appsettings

1. Abre `temp_config.json`
2. Edita `code` y `name` del tenant
3. Agrega `whereCondition` si necesitas escenario 2
4. Copia la sección `tenant` completa
5. Pégala en tu `appsettings.Production.MI_TENANT.json`

### Paso 4: Generar script

```powershell
dotnet run -- -e Production -t MI_TENANT --table Pedidos -s 2 -w "Estado = 'CANCELADO'"
```

## Ejemplos Prácticos

### Ejemplo 1: Analizar tabla de producción

```powershell
# 1. Reporte
dotnet run -- --report `
    --table Facturas `
    --schema ventas `
    -c "Server=prod-server;Database=ERP;User=sa;Password=Pass123;"

# 2. Generar config
dotnet run -- --analyze `
    --table Facturas `
    --schema ventas `
    -c "Server=prod-server;Database=ERP;User=sa;Password=Pass123;" `
    -o "facturas_config.json"
```

### Ejemplo 2: Múltiples tablas

```powershell
# Analizar varias tablas y guardar cada una
$tables = @("Pedidos", "Facturas", "Clientes")
foreach ($table in $tables) {
    dotnet run -- --analyze --table $table -e Production -o "config_$table.json"
}
```

### Ejemplo 3: MongoDB

```powershell
# Nota: MongoDB tiene limitaciones ya que no tiene FK formales
dotnet run -- --analyze `
    --table pedidos `
    --schema tienda `
    -d MongoDB `
    -c "mongodb://localhost:27017/tienda" `
    -o "mongo_config.json"
```

## Parámetros Disponibles

| Parámetro | Descripción | Requerido |
|-----------|-------------|-----------|
| `--report` | Genera reporte de dependencias | No |
| `--analyze` | Genera configuración JSON | No |
| `--table` | Nombre de la tabla | Sí |
| `--schema` | Schema de la tabla | No (default: dbo) |
| `-c` / `--connectionString` | Cadena de conexión | Sí* |
| `-d` / `--database` | Tipo de BD (SqlServer/MongoDB) | No |
| `-o` / `--output` | Archivo de salida | No |
| `-e` / `--environment` | Usar config de appsettings | No |

\* Si usas `-e`, puede tomar el connectionString de appsettings

## Troubleshooting

### Error: No se puede conectar a la BD

```
❌ Error: A network-related or instance-specific error...
```

**Solución:** Verifica la cadena de conexión y que el servidor esté accesible.

### Error: Tabla no encontrada

```
❌ Error: Invalid object name 'dbo.Pedidos'
```

**Solución:** Verifica que el schema y nombre de tabla sean correctos.

### Warning: No se encontró PK

```
⚠️ Usando PrimaryKey por defecto: Id
```

**Solución:** La tabla no tiene PK definida. Edita manualmente el JSON generado.

## Notas Importantes

1. **SQL Server**: El análisis es completo y detecta todas las FK automáticamente
2. **MongoDB**: El análisis es limitado ya que MongoDB no tiene FK formales
3. **Permisos**: Necesitas permisos de lectura en las tablas del sistema (INFORMATION_SCHEMA, sys.*)
4. **Performance**: El análisis puede tardar en bases de datos grandes
5. **Configuración Manual**: Siempre revisa y ajusta el JSON generado antes de usarlo
