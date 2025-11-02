@echo off
REM ==============================================================================
REM Script de ejemplo para ejecutar el generador de scripts de eliminación
REM ==============================================================================

echo.
echo ======================================================================
echo   Generador de Scripts de Eliminacion en Cascada
echo ======================================================================
echo.

REM Configurar variables
set ENVIRONMENT=Production
set TENANT_CODE=TENANT_A
set TABLE_NAME=Pedidos
set SCENARIO=2
set WHERE_CONDITION="Estado = 'CANCELADO' AND FechaCreacion < '2023-01-01'"

REM Mostrar configuración
echo Configuracion:
echo   Entorno: %ENVIRONMENT%
echo   Tenant: %TENANT_CODE%
echo   Tabla: %TABLE_NAME%
echo   Escenario: %SCENARIO%
echo   Condicion: %WHERE_CONDITION%
echo.

REM Preguntar confirmación
set /p CONFIRM="Desea continuar? (S/N): "
if /i not "%CONFIRM%"=="S" (
    echo Operacion cancelada.
    exit /b 0
)

echo.
echo Generando script...
echo.

REM Ejecutar el generador
dotnet run -- ^
    --environment %ENVIRONMENT% ^
    --tenantCode %TENANT_CODE% ^
    --table %TABLE_NAME% ^
    --scenario %SCENARIO% ^
    --where %WHERE_CONDITION% ^
    --verbose

REM Verificar resultado
if %ERRORLEVEL% equ 0 (
    echo.
    echo ======================================================================
    echo   Script generado exitosamente
    echo ======================================================================
) else (
    echo.
    echo ======================================================================
    echo   Error al generar el script
    echo ======================================================================
    exit /b %ERRORLEVEL%
)

pause
