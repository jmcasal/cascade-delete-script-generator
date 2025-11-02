# Referencia Rápida de Comandos

## Compilar el Proyecto

```powershell
dotnet build
```

## Restaurar Paquetes NuGet

```powershell
dotnet restore
```

## Ejecutar sin Argumentos (Ejemplos)

```powershell
dotnet run
```

## Ver Ayuda

```powershell
dotnet run -- --help
```

## Analizar Base de Datos

### Generar reporte de dependencias de una tabla

```powershell
dotnet run -- --report --table Pedidos --schema dbo -c "Server=localhost;Database=MyDB;Trusted_Connection=True;"
```

### Generar configuración JSON de una tabla para appsettings

```powershell
dotnet run -- --analyze --table Pedidos --schema dbo -c "Server=localhost;Database=MyDB;Trusted_Connection=True;" -o "config_pedidos.json"
```

### Analizar usando connectionString desde appsettings

```powershell
dotnet run -- --analyze --table Pedidos -e Production
```

## Comandos Comunes

### 1. Development - Eliminar registros de prueba

```powershell
dotnet run -- -e Development -t "" --table TestPedidos -s 2 -w "FechaCreacion < DATEADD(day, -7, GETDATE())"
```

### 2. Production - Eliminar datos de cliente específico

```powershell
dotnet run -- -e Production -t TENANT_A --table Pedidos -s 2 -w "ClienteId = 12345"
```

### 3. Mover tabla a histórico

```powershell
dotnet run -- -e Production --table Pedidos -s 1 --targetSchema Historico
```

### 4. MongoDB - Eliminar documentos cancelados

```powershell
dotnet run -- -e Production -t TENANT_B -d MongoDB --table pedidos -s 2 -w "estado = 'CANCELADO'"
```

### 5. Dry-Run (preview sin guardar)

```powershell
dotnet run -- -e Development --table Pedidos -s 2 -w "Estado = 'TEST'" --dryRun
```

### 6. Con salida personalizada

```powershell
dotnet run -- -e Production --table Pedidos -s 2 -o "C:\Scripts\eliminar_pedidos.sql"
```

### 7. Sobrescribir todo desde línea de comandos

```powershell
dotnet run -- `
    -d SqlServer `
    -c "Server=localhost;Database=MyDB;Trusted_Connection=True;" `
    --table Pedidos `
    --schema dbo `
    -s 2 `
    -w "Estado = 'CANCELADO'" `
    --noTransaction `
    --noComments
```

### 8. Verbose (debug)

```powershell
dotnet run -- -e Production -t TENANT_A --table Pedidos -v
```

## Ejecutar Scripts de Ejemplo

### Windows (CMD)

```cmd
run-example.bat
```

### PowerShell

```powershell
.\run-example.ps1
```

### Linux/Mac

```bash
chmod +x run-example.ps1
./run-example.ps1
```

## Crear Nuevo Archivo de Configuración para Tenant

```powershell
# Copiar plantilla
Copy-Item appsettings.Production.TENANT_A.json appsettings.Production.MI_TENANT.json

# Editar
notepad appsettings.Production.MI_TENANT.json

# Usar
dotnet run -- -e Production -t MI_TENANT --table Pedidos
```

## Variables de Entorno

### PowerShell

```powershell
$env:DB_PASSWORD = "mi_password"
dotnet run -- -e Production
```

### CMD

```cmd
set DB_PASSWORD=mi_password
dotnet run -- -e Production
```

### Linux/Mac

```bash
export DB_PASSWORD="mi_password"
dotnet run -- -e Production
```

## Publicar para Producción

### Windows x64

```powershell
dotnet publish -c Release -r win-x64 --self-contained -o publish\win-x64
```

### Linux x64

```powershell
dotnet publish -c Release -r linux-x64 --self-contained -o publish\linux-x64
```

### Ejecutable único

```powershell
dotnet publish -c Release -r win-x64 --self-contained -p:PublishSingleFile=true -o publish\single-file
```

## Verificar Configuración sin Ejecutar

```powershell
dotnet run -- -e Production -t TENANT_A --table Pedidos -v --dryRun
```

## Generar Scripts para Múltiples Tenants

### PowerShell

```powershell
$tenants = @("TENANT_A", "TENANT_B", "TENANT_C")
foreach ($tenant in $tenants) {
    Write-Host "Generando para $tenant..."
    dotnet run -- -e Production -t $tenant --table Pedidos -s 2
}
```

## Limpiar Outputs

```powershell
Remove-Item -Recurse -Force output\*, logs\*, bin\*, obj\*
```

## Abreviaturas de Parámetros

| Completo | Abreviatura |
|----------|-------------|
| `--environment` | `-e` |
| `--tenantCode` | `-t` |
| `--scenario` | `-s` |
| `--database` | `-d` |
| `--connectionString` | `-c` |
| `--where` | `-w` |
| `--output` | `-o` |
| `--verbose` | `-v` |

## Troubleshooting

### Ver errores de configuración

```powershell
dotnet run -- -e Production -t TENANT_A -v
```

### Limpiar y reconstruir

```powershell
dotnet clean
dotnet restore
dotnet build
```

### Ver versión de .NET

```powershell
dotnet --version
```

### Listar archivos appsettings disponibles

```powershell
Get-ChildItem -Filter "appsettings*.json"
```
