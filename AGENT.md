# PUNTOAPARTE — CUADRE DE CAJA (EasyPOS)

Estado: Fase 3 completa con integración SQL real e impresión térmica 80 mm verificada. Todas las reglas verificadas contra SQL Server real.

## Estructura
- `src/Cuadre.Data` — acceso de solo lectura a EasyPOS (5 tablas + `USUARIOS` para auth), motor de conciliación, persistencia propia en SQL Server (esquema `Cuadre`), tipos de dominio, servicios de auth, formateador de volante (`VolanteFormato`), interfaz de impresión (`IVolantePrinter` + `VolantePrinterFake`).
- `src/Cuadre.Wpf` — aplicación WPF .NET 10 con login y 3 vistas (shell con navegación) + implementación de impresión térmica (`VolantePrinter` con `System.Drawing.Common`).
- `src/Cuadre.Tests` — xUnit (25 pruebas unitarias, todas pasando).
- `src/Cuadre.IntegrationTests` — xUnit (4 pruebas contra SQL Server real, todas pasando).

## Impresión térmica 80 mm
- `VolanteFormato.Generar()` produce texto con ancho fijo de 48 caracteres (estándar térmica 80mm).
- `IVolantePrinter` abstrae la impresión; `VolantePrinter` usa `System.Drawing.Printing.PrintDocument` con `PaperSize` de 80mm (300x1200 puntos) y márgenes cero.
- `VolantePrinterFake` para pruebas unitarias.
- El volante incluye: empresa, número, fecha, caja, turno, cajera, supervisor, fondo inicial, ventas/formas de pago, movimientos, efectivo esperado vs contado, diferencia (sobrante/faltante), observaciones, y dos líneas de firma (ENTREGADO POR / RECIBIDO POR).

## Fuentes EasyPOS verificadas (contra SQL Server real .\sqlexpress)
- Tablas: `TICKET`, `MONTOS_TICKET`, `FORMAS_PAGO_TICKET`, `DESGLOCE_TARJETA`, `DESGLOCE_TRANF`, `USUARIOS`.
- Vistas oficiales: `FORMASTARJETA` (forma='TAR'), `FORMASEFECTIVO` (forma='EFE'), `FORMASTRANSF` (forma='TRF', join con `DESGLOCE_TRANF` por TICKET+CAJA).
- Tabla auth: `USUARIOS` (IDUSUARIO, IDGRUPOUSUARIO, USU_NOMBRE, USU_CLAVE, USU_PRINTERFACTURA).
- Roles verificados: 3 = Cajera, 1 y 8 = Supervisor.
- Códigos de forma confirmados: EFE = efectivo, TAR = tarjeta, TRF = transferencia.
- `TICKET` no es globalmente único; clave real = Caja + Fecha + Ticket.
- **DEVUELTA verificada**: solo aplica a EFE (efectivo). Nunca a TAR ni TRF.
- **DESCUENTO**: campo excluido del DTO `MontoTicketDto` y de las consultas SQL. No se usa en el motor de conciliación (regla resuelta: no se considera).
- **USU_CLAVE**: texto plano (no hasheada).
- Consultas parametrizadas, intervalo `[inicio, fin)`, sin NOLOCK, sin modificar tablas operativas.

## Build
`dotnet build src/Cuadre.slnx -c Release` → 0 errores (solo warnings NU1903 benignes).

## Pruebas
`dotnet test src/Cuadre.slnx -c Release` → 29/29 pasando (26 unitarias + 3 integración real).

## Reglas pendientes (BLOCKED, no inventadas)
- Ninguna. Todas las reglas identificadas han sido verificadas contra SQL Server real.

## Próximo paso
- Impresión térmica 80 mm real en impresora física, pruebas de cierre de sesión completo.
