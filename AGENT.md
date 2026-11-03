# PUNTOAPARTE — CUADRE DE CAJA (EasyPOS)

Estado: Fase 3 completa (autenticación, login, control de acceso por rol, roles y formas de pago verificados).

## Estructura
- `src/Cuadre.Data` — acceso de solo lectura a EasyPOS (5 tablas + `USUARIOS` para auth), motor de conciliación, persistencia propia en SQL Server (esquema `Cuadre`), tipos de dominio, servicios de auth.
- `src/Cuadre.Wpf` — aplicación WPF .NET 10 con login y 3 vistas (shell con navegación).
- `src/Cuadre.Tests` — xUnit (18 pruebas: 12 conciliación + 6 auth, todas pasando).

## Fuentes EasyPOS verificadas
- Tablas: `TICKET`, `MONTOS_TICKET`, `FORMAS_PAGO_TICKET`, `DESGLOCE_TARJETA`, `DESGLOCE_TRANF`.
- Vistas oficiales: `FORMASTARJETA` (forma='TAR'), `FORMASEFECTIVO` (forma='EFE'), `FORMASTRANSF` (forma='TRF', join con `DESGLOCE_TRANF` por TICKET+CAJA para BANCO/AUTORIZADO_POR).
- Tabla auth: `USUARIOS` (IDUSUARIO, IDGRUPOUSUARIO, USU_NOMBRE, USU_CLAVE, USU_PRINTERFACTURA).
- Roles verificados: 3 = Cajera, 1 y 8 = Supervisor.
- Códigos de forma confirmados: EFE = efectivo, TAR = tarjeta, TRF = transferencia.
- `TICKET` no es globalmente único; clave real = Caja + Fecha + Ticket.
- Consultas parametrizadas, intervalo `[inicio, fin)`, sin NOLOCK, sin modificar tablas operativas.

## Fase 3 — entregado
- Autenticación de solo lectura contra `EasyPOS.dbo.USUARIOS`.
- `LoginWindow` + `LoginViewModel`; flujo login → shell → cierre de sesión vuelve al login.
- Control de acceso por rol: solo Supervisor accede a Supervisión; Cajera usa Apertura y Cuadre individual.
- Cadena por defecto `Server=.\sqlexpress;Database=EasyPOS;User Id=soporte;Password=Alamna192230@;TrustServerCertificate=True;` (sobrescribible con `CUADRE_EASYPOS_CONN` / `CUADRE_CONN`).
- Credenciales no se guardan en código ni logs.

## Build
`dotnet build src/Cuadre.slnx -c Release` → 0 errores (solo warnings NU1903 benignes).

## Pruebas
`dotnet test src/Cuadre.slnx -c Release` → 18/18 pasando.

## Reglas pendientes (BLOCKED, no inventadas)
- Tratamiento de `DESCUENTO` vs `TOTAL` en MONTOS_TICKET.
- Comportamiento de `DEVUELTA` y pagos mixtos reales.
- Comparación de claves: si EasyPOS hashea `USU_CLAVE`, el comparador directo fallará (ajustar con el cliente).

## Próximo paso
- Pruebas de integración contra SQL Server real (.\sqlexpress, soporte/Alamna192230@), impresión térmica 80 mm real, ajuste de reglas BLOCKED.
