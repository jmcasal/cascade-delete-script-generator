// Copyright (c) 2025 jmcasal
// Licensed under the MIT License. See LICENSE file in the project root for full license information.

using CascadeDeleteScriptGenerator;
using CascadeDeleteScriptGenerator.Models;
using CascadeDeleteScriptGenerator.Configuration;
using CascadeDeleteScriptGenerator.Tools;
using CommandLine;

namespace Examples
{
    /// <summary>
    /// Ejemplos de uso del generador de scripts de eliminación en cascada
    /// </summary>
    public class UsageExamples
    {
        /// <summary>
        /// Ejemplo 1: SQL Server - Mover tabla completa a otro schema
        /// </summary>
        public static void SqlServer_Escenario1_MoverTablaCompleta()
        {
            Console.WriteLine("=== EJEMPLO 1: SQL Server - Mover Tabla Completa ===\n");

            // 1. Definir la tabla principal (Pedidos)
            var pedidos = new TableMetadataBuilder("Pedidos", "dbo")
                .WithPrimaryKey("PedidoId")
                .AddReferencedBy("FK_DetallesPedido_Pedidos", "PedidoId", "DetallesPedido", "PedidoId", "dbo")
                .AddReferencedBy("FK_Pagos_Pedidos", "PedidoId", "Pagos", "PedidoId", "dbo")
                .Build();

            // 2. Definir tablas dependientes
            var detallesPedido = new TableMetadataBuilder("DetallesPedido", "dbo")
                .WithPrimaryKey("DetalleId")
                .AddForeignKey("FK_DetallesPedido_Pedidos", "PedidoId", "Pedidos", "PedidoId", "dbo")
                .Build();

            var pagos = new TableMetadataBuilder("Pagos", "dbo")
                .WithPrimaryKey("PagoId")
                .AddForeignKey("FK_Pagos_Pedidos", "PedidoId", "Pedidos", "PedidoId", "dbo")
                .Build();

            // 3. Crear diccionario con todas las tablas
            var allTables = new Dictionary<string, TableMetadata>
            {
                { "dbo.Pedidos", pedidos },
                { "dbo.DetallesPedido", detallesPedido },
                { "dbo.Pagos", pagos }
            };

            // 4. Configurar opciones para mover a schema 'Historico'
            var options = new ScriptGenerationOptions
            {
                Scenario = ScenarioType.MoveCompleteTable,
                TargetSchema = "Historico",
                UseTransactions = true,
                IncludeComments = true
            };

            // 5. Generar script
            var orchestrator = CascadeDeleteOrchestrator.ForSqlServer(options);
            string script = orchestrator.GenerateScript(pedidos, allTables);

            // 6. Guardar en archivo
            string outputPath = @"output\sql_escenario1_mover_tabla.sql";
            orchestrator.GenerateScriptToFile(pedidos, allTables, outputPath);

            Console.WriteLine($"Script generado en: {outputPath}");
            Console.WriteLine("\nVista previa del script:");
            Console.WriteLine(new string('-', 80));
            Console.WriteLine(script.Substring(0, Math.Min(500, script.Length)) + "...");
            Console.WriteLine(new string('-', 80));
        }

        /// <summary>
        /// Ejemplo 2: SQL Server - Eliminar registros específicos
        /// </summary>
        public static void SqlServer_Escenario2_EliminarRegistrosEspecificos()
        {
            Console.WriteLine("\n=== EJEMPLO 2: SQL Server - Eliminar Registros Específicos ===\n");

            // 1. Definir estructura (igual que ejemplo 1)
            var pedidos = new TableMetadataBuilder("Pedidos", "dbo")
                .WithPrimaryKey("PedidoId")
                .AddReferencedBy("FK_DetallesPedido_Pedidos", "PedidoId", "DetallesPedido", "PedidoId", "dbo")
                .AddReferencedBy("FK_Pagos_Pedidos", "PedidoId", "Pagos", "PedidoId", "dbo")
                .Build();

            var detallesPedido = new TableMetadataBuilder("DetallesPedido", "dbo")
                .WithPrimaryKey("DetalleId")
                .AddForeignKey("FK_DetallesPedido_Pedidos", "PedidoId", "Pedidos", "PedidoId", "dbo")
                .Build();

            var pagos = new TableMetadataBuilder("Pagos", "dbo")
                .WithPrimaryKey("PagoId")
                .AddForeignKey("FK_Pagos_Pedidos", "PedidoId", "Pedidos", "PedidoId", "dbo")
                .Build();

            var allTables = new Dictionary<string, TableMetadata>
            {
                { "dbo.Pedidos", pedidos },
                { "dbo.DetallesPedido", detallesPedido },
                { "dbo.Pagos", pagos }
            };

            // 2. Configurar opciones para eliminar pedidos antiguos
            var options = new ScriptGenerationOptions
            {
                Scenario = ScenarioType.DeleteSpecificRecords,
                WhereCondition = "FechaCreacion < '2020-01-01' AND Estado = 'CANCELADO'",
                UseTransactions = true,
                IncludeComments = true
            };

            // 3. Generar script
            var orchestrator = CascadeDeleteOrchestrator.ForSqlServer(options);
            string outputPath = @"output\sql_escenario2_eliminar_registros.sql";
            orchestrator.GenerateScriptToFile(pedidos, allTables, outputPath);

            Console.WriteLine($"Script generado en: {outputPath}");
        }

        /// <summary>
        /// Ejemplo 3: MongoDB - Mover colección completa
        /// </summary>
        public static void MongoDB_Escenario1_MoverColeccion()
        {
            Console.WriteLine("\n=== EJEMPLO 3: MongoDB - Mover Colección Completa ===\n");

            // 1. Definir la colección principal
            var pedidos = new TableMetadataBuilder("pedidos", "tienda")
                .WithPrimaryKey("_id")
                .AddReferencedBy("ref_pedidos", "pedidoId", "detallesPedido", "_id", "tienda")
                .AddReferencedBy("ref_pagos", "pedidoId", "pagos", "_id", "tienda")
                .Build();

            // 2. Definir colecciones dependientes
            var detallesPedido = new TableMetadataBuilder("detallesPedido", "tienda")
                .WithPrimaryKey("_id")
                .AddForeignKey("ref_pedidos", "pedidoId", "pedidos", "_id", "tienda")
                .Build();

            var pagos = new TableMetadataBuilder("pagos", "tienda")
                .WithPrimaryKey("_id")
                .AddForeignKey("ref_pagos", "pedidoId", "pedidos", "_id", "tienda")
                .Build();

            var allCollections = new Dictionary<string, TableMetadata>
            {
                { "tienda.pedidos", pedidos },
                { "tienda.detallesPedido", detallesPedido },
                { "tienda.pagos", pagos }
            };

            // 3. Configurar opciones
            var options = new ScriptGenerationOptions
            {
                Scenario = ScenarioType.MoveCompleteTable,
                TargetSchema = "tienda_historico",
                UseTransactions = true,
                IncludeComments = true,
                BatchSize = 1000
            };

            // 4. Generar script
            var orchestrator = CascadeDeleteOrchestrator.ForMongoDB(options);
            string outputPath = @"output\mongo_escenario1_mover_coleccion.js";
            orchestrator.GenerateScriptToFile(pedidos, allCollections, outputPath);

            Console.WriteLine($"Script generado en: {outputPath}");
        }

        /// <summary>
        /// Ejemplo 4: MongoDB - Eliminar documentos específicos
        /// </summary>
        public static void MongoDB_Escenario2_EliminarDocumentos()
        {
            Console.WriteLine("\n=== EJEMPLO 4: MongoDB - Eliminar Documentos Específicos ===\n");

            // 1. Definir estructura (igual que ejemplo 3)
            var pedidos = new TableMetadataBuilder("pedidos", "tienda")
                .WithPrimaryKey("_id")
                .AddReferencedBy("ref_pedidos", "pedidoId", "detallesPedido", "_id", "tienda")
                .AddReferencedBy("ref_pagos", "pedidoId", "pagos", "_id", "tienda")
                .Build();

            var detallesPedido = new TableMetadataBuilder("detallesPedido", "tienda")
                .WithPrimaryKey("_id")
                .AddForeignKey("ref_pedidos", "pedidoId", "pedidos", "_id", "tienda")
                .Build();

            var pagos = new TableMetadataBuilder("pagos", "tienda")
                .WithPrimaryKey("_id")
                .AddForeignKey("ref_pagos", "pedidoId", "pedidos", "_id", "tienda")
                .Build();

            var allCollections = new Dictionary<string, TableMetadata>
            {
                { "tienda.pedidos", pedidos },
                { "tienda.detallesPedido", detallesPedido },
                { "tienda.pagos", pagos }
            };

            // 2. Configurar opciones
            var options = new ScriptGenerationOptions
            {
                Scenario = ScenarioType.DeleteSpecificRecords,
                WhereCondition = "estado = 'CANCELADO'",
                UseTransactions = true,
                IncludeComments = true,
                BatchSize = 500
            };

            // 3. Generar script
            var orchestrator = CascadeDeleteOrchestrator.ForMongoDB(options);
            string outputPath = @"output\mongo_escenario2_eliminar_documentos.js";
            orchestrator.GenerateScriptToFile(pedidos, allCollections, outputPath);

            Console.WriteLine($"Script generado en: {outputPath}");
        }

        /// <summary>
        /// Ejemplo completo con un escenario más realista
        /// </summary>
        public static void EjemploCompleto_SistemaFacturacion()
        {
            Console.WriteLine("\n=== EJEMPLO COMPLETO: Sistema de Facturación ===\n");

            // Estructura compleja: Clientes -> Facturas -> LineasFactura
            //                                           -> Pagos

            var clientes = new TableMetadataBuilder("Clientes", "ventas")
                .WithPrimaryKey("ClienteId")
                .AddReferencedBy("FK_Facturas_Clientes", "ClienteId", "Facturas", "ClienteId", "ventas")
                .Build();

            var facturas = new TableMetadataBuilder("Facturas", "ventas")
                .WithPrimaryKey("FacturaId")
                .AddForeignKey("FK_Facturas_Clientes", "ClienteId", "Clientes", "ClienteId", "ventas")
                .AddReferencedBy("FK_LineasFactura_Facturas", "FacturaId", "LineasFactura", "FacturaId", "ventas")
                .AddReferencedBy("FK_Pagos_Facturas", "FacturaId", "Pagos", "FacturaId", "ventas")
                .Build();

            var lineasFactura = new TableMetadataBuilder("LineasFactura", "ventas")
                .WithPrimaryKey("LineaId")
                .AddForeignKey("FK_LineasFactura_Facturas", "FacturaId", "Facturas", "FacturaId", "ventas")
                .Build();

            var pagos = new TableMetadataBuilder("Pagos", "ventas")
                .WithPrimaryKey("PagoId")
                .AddForeignKey("FK_Pagos_Facturas", "FacturaId", "Facturas", "FacturaId", "ventas")
                .Build();

            var allTables = new Dictionary<string, TableMetadata>
            {
                { "ventas.Clientes", clientes },
                { "ventas.Facturas", facturas },
                { "ventas.LineasFactura", lineasFactura },
                { "ventas.Pagos", pagos }
            };

            // Escenario: Eliminar todas las facturas de un cliente específico
            var options = new ScriptGenerationOptions
            {
                Scenario = ScenarioType.DeleteSpecificRecords,
                WhereCondition = "ClienteId = 12345",
                UseTransactions = true,
                IncludeComments = true
            };

            var orchestrator = CascadeDeleteOrchestrator.ForSqlServer(options);
            string outputPath = @"output\ejemplo_completo_cliente_12345.sql";
            orchestrator.GenerateScriptToFile(clientes, allTables, outputPath);

            Console.WriteLine($"Script generado en: {outputPath}");
            Console.WriteLine("\nEste script eliminará:");
            Console.WriteLine("- El cliente con ID 12345");
            Console.WriteLine("- Todas sus facturas");
            Console.WriteLine("- Todas las líneas de factura asociadas");
            Console.WriteLine("- Todos los pagos de esas facturas");
        }
    }

    /// <summary>
    /// Programa principal para ejecutar los ejemplos o generar scripts con configuración
    /// </summary>
    class Program
    {
        static int Main(string[] args)
        {
            Console.WriteLine("╔══════════════════════════════════════════════════════════════╗");
            Console.WriteLine("║  Generador de Scripts de Eliminación en Cascada             ║");
            Console.WriteLine("║  v1.0                                                        ║");
            Console.WriteLine("╚══════════════════════════════════════════════════════════════╝");
            Console.WriteLine();

            // Si no hay argumentos, ejecutar ejemplos
            if (args.Length == 0)
            {
                return RunExamples();
            }

            // Parsear argumentos de línea de comandos
            return Parser.Default.ParseArguments<CommandLineOptions>(args)
                .MapResult(
                    options => RunWithConfiguration(options),
                    errors => HandleParseErrors(errors)
                );
        }

        /// <summary>
        /// Ejecuta los ejemplos predefinidos
        /// </summary>
        static int RunExamples()
        {
            Console.WriteLine("Modo Ejemplos (sin argumentos de línea de comandos)");
            Console.WriteLine("Para usar con configuración, ejecuta con --help");
            Console.WriteLine();

            try
            {
                // Ejecutar todos los ejemplos
                UsageExamples.SqlServer_Escenario1_MoverTablaCompleta();
                UsageExamples.SqlServer_Escenario2_EliminarRegistrosEspecificos();
                UsageExamples.MongoDB_Escenario1_MoverColeccion();
                UsageExamples.MongoDB_Escenario2_EliminarDocumentos();
                UsageExamples.EjemploCompleto_SistemaFacturacion();

                Console.WriteLine("\n╔══════════════════════════════════════════════════════════════╗");
                Console.WriteLine("║  Todos los scripts generados exitosamente                    ║");
                Console.WriteLine("║  Revisa la carpeta 'output' para ver los archivos            ║");
                Console.WriteLine("╚══════════════════════════════════════════════════════════════╝");
                
                return 0; // Success
            }
            catch (Exception ex)
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine($"\n❌ Error: {ex.Message}");
                if (ex.InnerException != null)
                    Console.WriteLine($"   Detalle: {ex.InnerException.Message}");
                Console.ResetColor();
                
                return 1; // Error
            }
        }

        /// <summary>
        /// Ejecuta con configuración desde appsettings y línea de comandos
        /// </summary>
        static int RunWithConfiguration(CommandLineOptions cmdOptions)
        {
            try
            {
                // Modo ANALYZE: Analizar tabla y generar JSON
                if (cmdOptions.Analyze || cmdOptions.Report)
                {
                    return RunAnalyzeMode(cmdOptions);
                }

                Console.WriteLine("Modo Configuración");
                Console.WriteLine();

                // Cargar configuración
                var configManager = new ConfigurationManager(cmdOptions);

                // Imprimir configuración si está en modo verbose
                if (cmdOptions.Verbose)
                {
                    configManager.PrintConfiguration();
                }

                // Validar que se haya especificado una tabla
                if (string.IsNullOrWhiteSpace(cmdOptions.TableName))
                {
                    Console.ForegroundColor = ConsoleColor.Yellow;
                    Console.WriteLine("⚠️  Advertencia: No se especificó una tabla con --table");
                    Console.WriteLine("   Buscando configuración de tabla en appsettings...");
                    Console.ResetColor();

                    // Intentar obtener la primera tabla configurada
                    var firstTable = configManager.AppSettings.Tenant.Tables.FirstOrDefault();
                    if (firstTable != null)
                    {
                        cmdOptions.TableName = firstTable.TableName;
                        cmdOptions.Schema = firstTable.Schema;
                        Console.WriteLine($"   ✓ Usando tabla: {firstTable.Schema}.{firstTable.TableName}");
                    }
                    else
                    {
                        Console.ForegroundColor = ConsoleColor.Red;
                        Console.WriteLine("❌ Error: No se encontró configuración de tabla");
                        Console.WriteLine("   Use --table para especificar una tabla o configure en appsettings");
                        Console.ResetColor();
                        return 1;
                    }
                }

                Console.WriteLine($"\n📋 Generando script para tabla: {cmdOptions.Schema}.{cmdOptions.TableName}");
                Console.WriteLine($"   Escenario: {configManager.AppSettings.Script.DefaultScenario}");
                Console.WriteLine($"   Base de datos: {configManager.AppSettings.Database.Type}");
                Console.WriteLine();

                // Crear metadatos de tabla
                var headerTable = configManager.CreateTableMetadataFromConfig(cmdOptions.TableName);
                if (headerTable == null)
                {
                    // Crear tabla básica si no está en configuración
                    headerTable = new TableMetadataBuilder(cmdOptions.TableName, cmdOptions.Schema)
                        .WithPrimaryKey("Id") // Asumir "Id" como PK por defecto
                        .Build();
                    
                    Console.ForegroundColor = ConsoleColor.Yellow;
                    Console.WriteLine("⚠️  Advertencia: Tabla no encontrada en configuración");
                    Console.WriteLine("   Usando metadatos básicos. Configure la tabla en appsettings para mejor precisión.");
                    Console.ResetColor();
                    Console.WriteLine();
                }

                // Por ahora, usar solo la tabla principal (en producción, cargarías todas las dependencias)
                var allTables = new Dictionary<string, TableMetadata>
                {
                    { headerTable.FullName, headerTable }
                };

                // Crear opciones de generación de script
                var scriptOptions = configManager.CreateScriptGenerationOptions();
                
                // Sobrescribir WhereCondition si viene de línea de comandos
                if (!string.IsNullOrWhiteSpace(cmdOptions.WhereCondition))
                {
                    scriptOptions.WhereCondition = cmdOptions.WhereCondition;
                }

                // Generar script
                var orchestrator = configManager.GetDatabaseType() == DatabaseType.SqlServer
                    ? CascadeDeleteOrchestrator.ForSqlServer(scriptOptions)
                    : CascadeDeleteOrchestrator.ForMongoDB(scriptOptions);

                string script = orchestrator.GenerateScript(headerTable, allTables);

                // Determinar ruta de salida
                string outputPath = string.IsNullOrWhiteSpace(cmdOptions.OutputPath)
                    ? configManager.GenerateOutputFileName()
                    : cmdOptions.OutputPath;

                if (cmdOptions.DryRun)
                {
                    Console.WriteLine("🔍 Modo Dry-Run: Script generado pero no guardado");
                    Console.WriteLine();
                    Console.WriteLine("═══════════════════════════════════════════════════════");
                    Console.WriteLine("SCRIPT GENERADO:");
                    Console.WriteLine("═══════════════════════════════════════════════════════");
                    Console.WriteLine(script);
                    Console.WriteLine("═══════════════════════════════════════════════════════");
                }
                else
                {
                    // Guardar script
                    orchestrator.GenerateScriptToFile(headerTable, allTables, outputPath);
                    
                    Console.ForegroundColor = ConsoleColor.Green;
                    Console.WriteLine($"✅ Script generado exitosamente!");
                    Console.ResetColor();
                    Console.WriteLine($"   Archivo: {Path.GetFullPath(outputPath)}");
                    Console.WriteLine($"   Tamaño: {new FileInfo(outputPath).Length} bytes");
                }

                Console.WriteLine();
                Console.WriteLine("═══════════════════════════════════════════════════════");
                Console.WriteLine("⚠️  ADVERTENCIA IMPORTANTE:");
                Console.WriteLine("   - Este script modificará o eliminará datos");
                Console.WriteLine("   - Revise el script antes de ejecutarlo");
                Console.WriteLine("   - Realice un backup antes de ejecutar en producción");
                Console.WriteLine("   - Pruebe en un entorno de desarrollo primero");
                Console.WriteLine("═══════════════════════════════════════════════════════");

                return 0; // Success
            }
            catch (Exception ex)
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine($"\n❌ Error al generar script:");
                Console.WriteLine($"   {ex.Message}");
                
                if (cmdOptions.Verbose && ex.InnerException != null)
                {
                    Console.WriteLine($"\n   Detalle:");
                    Console.WriteLine($"   {ex.InnerException.Message}");
                    Console.WriteLine($"\n   Stack Trace:");
                    Console.WriteLine($"   {ex.StackTrace}");
                }
                
                Console.ResetColor();
                return 1; // Error
            }
        }

        /// <summary>
        /// Modo de análisis: Analiza una tabla y genera configuración JSON
        /// </summary>
        static int RunAnalyzeMode(CommandLineOptions cmdOptions)
        {
            try
            {
                Console.WriteLine("═══════════════════════════════════════════════════════════════");
                Console.WriteLine("  MODO ANÁLISIS DE BASE DE DATOS");
                Console.WriteLine("═══════════════════════════════════════════════════════════════");
                Console.WriteLine();

                // Validar parámetros requeridos
                if (string.IsNullOrWhiteSpace(cmdOptions.TableName))
                {
                    Console.ForegroundColor = ConsoleColor.Red;
                    Console.WriteLine("❌ Error: Debe especificar --table");
                    Console.ResetColor();
                    return 1;
                }

                if (string.IsNullOrWhiteSpace(cmdOptions.ConnectionString))
                {
                    Console.ForegroundColor = ConsoleColor.Yellow;
                    Console.WriteLine("⚠️  Advertencia: No se especificó --connectionString");
                    Console.WriteLine("   Intentando cargar desde appsettings...");
                    Console.ResetColor();

                    // Cargar configuración para obtener connection string
                    var tempConfig = new ConfigurationManager(cmdOptions);
                    cmdOptions.ConnectionString = tempConfig.AppSettings.Database.ConnectionString;
                    
                    if (string.IsNullOrWhiteSpace(cmdOptions.ConnectionString))
                    {
                        Console.ForegroundColor = ConsoleColor.Red;
                        Console.WriteLine("❌ Error: No se encontró ConnectionString");
                        Console.WriteLine("   Use --connectionString o configure en appsettings");
                        Console.ResetColor();
                        return 1;
                    }

                    Console.ForegroundColor = ConsoleColor.Green;
                    Console.WriteLine($"   ✓ ConnectionString cargado desde configuración");
                    Console.ResetColor();
                    Console.WriteLine();
                }

                // Determinar tipo de BD
                var dbType = DatabaseType.SqlServer;
                if (!string.IsNullOrWhiteSpace(cmdOptions.DatabaseType))
                {
                    dbType = cmdOptions.DatabaseType.ToLowerInvariant() switch
                    {
                        "mongodb" => DatabaseType.MongoDB,
                        "sqlserver" => DatabaseType.SqlServer,
                        _ => DatabaseType.SqlServer
                    };
                }

                Console.WriteLine($"📋 Tabla: {cmdOptions.Schema}.{cmdOptions.TableName}");
                Console.WriteLine($"💾 Base de datos: {dbType}");
                Console.WriteLine();

                var analyzer = new DatabaseAnalyzer(cmdOptions.ConnectionString, dbType);

                if (cmdOptions.Report)
                {
                    // Modo REPORT: Generar reporte de dependencias
                    Console.WriteLine("Generando reporte de dependencias...");
                    Console.WriteLine();

                    var report = analyzer.GenerateDependencyReportAsync(
                        cmdOptions.Schema, 
                        cmdOptions.TableName).GetAwaiter().GetResult();

                    Console.WriteLine(report);
                }
                else
                {
                    // Modo ANALYZE: Generar configuración JSON
                    Console.WriteLine("Analizando tabla y generando configuración JSON...");
                    Console.WriteLine();

                    var jsonConfig = analyzer.GenerateTableConfigurationAsync(
                        cmdOptions.Schema, 
                        cmdOptions.TableName).GetAwaiter().GetResult();

                    // Guardar en archivo si se especificó output
                    if (!string.IsNullOrWhiteSpace(cmdOptions.OutputPath))
                    {
                        var directory = Path.GetDirectoryName(cmdOptions.OutputPath);
                        if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
                        {
                            Directory.CreateDirectory(directory);
                        }

                        File.WriteAllText(cmdOptions.OutputPath, jsonConfig);
                        
                        Console.ForegroundColor = ConsoleColor.Green;
                        Console.WriteLine($"✅ Configuración guardada en: {Path.GetFullPath(cmdOptions.OutputPath)}");
                        Console.ResetColor();
                    }
                    else
                    {
                        // Mostrar en consola
                        Console.WriteLine(jsonConfig);
                    }
                }

                Console.WriteLine();
                Console.WriteLine("═══════════════════════════════════════════════════════════════");
                Console.WriteLine("  Análisis completado");
                Console.WriteLine("═══════════════════════════════════════════════════════════════");

                return 0;
            }
            catch (Exception ex)
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine($"\n❌ Error al analizar la base de datos:");
                Console.WriteLine($"   {ex.Message}");
                
                if (cmdOptions.Verbose && ex.InnerException != null)
                {
                    Console.WriteLine($"\n   Detalle:");
                    Console.WriteLine($"   {ex.InnerException.Message}");
                }
                
                Console.ResetColor();
                return 1;
            }
        }

        /// <summary>
        /// Maneja errores de parseo de argumentos
        /// </summary>
        static int HandleParseErrors(IEnumerable<Error> errors)
        {
            var errorsList = errors.ToList();
            
            // Si solo es help o version, no es un error real
            if (errorsList.Any(e => e.Tag == ErrorType.HelpRequestedError || 
                                     e.Tag == ErrorType.VersionRequestedError))
            {
                return 0;
            }

            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine("❌ Error en los argumentos de línea de comandos");
            Console.ResetColor();
            
            return 1;
        }
    }
}
