#!/usr/bin/env pwsh
# ==============================================================================
# Script de ejemplo para ejecutar el generador de scripts de eliminación
# PowerShell Core (multiplataforma)
# ==============================================================================

Write-Host ""
Write-Host "======================================================================" -ForegroundColor Cyan
Write-Host "  Generador de Scripts de Eliminación en Cascada" -ForegroundColor Cyan
Write-Host "======================================================================" -ForegroundColor Cyan
Write-Host ""

# Configurar variables
$ENVIRONMENT = "Production"
$TENANT_CODE = "TENANT_A"
$TABLE_NAME = "Pedidos"
$SCENARIO = 2
$WHERE_CONDITION = "Estado = 'CANCELADO' AND FechaCreacion < '2023-01-01'"

# Mostrar configuración
Write-Host "Configuración:" -ForegroundColor Yellow
Write-Host "  Entorno: $ENVIRONMENT"
Write-Host "  Tenant: $TENANT_CODE"
Write-Host "  Tabla: $TABLE_NAME"
Write-Host "  Escenario: $SCENARIO"
Write-Host "  Condición: $WHERE_CONDITION"
Write-Host ""

# Preguntar confirmación
$confirm = Read-Host "¿Desea continuar? (S/N)"
if ($confirm -ne "S" -and $confirm -ne "s") {
    Write-Host "Operación cancelada." -ForegroundColor Red
    exit 0
}

Write-Host ""
Write-Host "Generando script..." -ForegroundColor Green
Write-Host ""

# Ejecutar el generador
dotnet run -- `
    --environment $ENVIRONMENT `
    --tenantCode $TENANT_CODE `
    --table $TABLE_NAME `
    --scenario $SCENARIO `
    --where $WHERE_CONDITION `
    --verbose

# Verificar resultado
if ($LASTEXITCODE -eq 0) {
    Write-Host ""
    Write-Host "======================================================================" -ForegroundColor Green
    Write-Host "  Script generado exitosamente" -ForegroundColor Green
    Write-Host "======================================================================" -ForegroundColor Green
} else {
    Write-Host ""
    Write-Host "======================================================================" -ForegroundColor Red
    Write-Host "  Error al generar el script" -ForegroundColor Red
    Write-Host "======================================================================" -ForegroundColor Red
    exit $LASTEXITCODE
}

Write-Host ""
Write-Host "Presione cualquier tecla para salir..."
$null = $Host.UI.RawUI.ReadKey("NoEcho,IncludeKeyDown")
