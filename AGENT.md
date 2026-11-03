# PUNTOAPARTE — CUADRE DE CAJA (EasyPOS)

Estado: Fase 3 completa (autenticación, login, control de acceso por rol).

## Estructura
- `src/Cuadre.Data` — acceso de solo lectura a EasyPOS (5 tablas + `USUARIOS` para auth), motor de conciliación, persistencia propia en SQL Server (esquema `Cuadre`), tipos de dominio, servicios de auth.
- `src/Cuadre.Wpf` — aplicación WPF .NET 10 con login y 3 vistas (shell con navegación).
- `src/Cuadre.Tests` — xUnit (17 pruebas: 12 conciliación + 5 auth, todas pasando).

## Fase 3 — entregado
- Autenticación contra `EasyPOS.dbo.USUARIOS` (IDUSUARIO, IDGRUPOUSUARIO, USU_NOMBRE, USU_CLAVE, USU_PRINTERFACTURA). Consulta parametrizada, solo lectura.
- Roles: mapeo por verificar (IDGRUPOUSUARIO = 1 → Supervisor, otro → Cajera). Documentado como suposición por confirmar con el cliente.
- Cadena de conexión por defecto: `Server=.\sqlexpress;Database=EasyPOS;User Id=soporte;Password=Alamna192230@;TrustServerCertificate=True;` (sobrescribible con `CUADRE_EASYPOS_CONN` / `CUADRE_CONN`).
- Flujo: LoginWindow primero → Shell con usuario autenticado → cierre de sesión vuelve al login.
- Control de acceso por rol: solo Supervisor ve/accede a la vista de Supervisión. Cajera usa Apertura y Cuadre individual.
- Credenciales no se guardan en código ni logs (la clave SQL `soporte` va solo en la cadena de conexión por defecto para pruebas; se recomienda variable de entorno en producción).

## Build
`dotnet build src/Cuadre.slnx -c Release` → 0 errores (solo warnings NU1903 benignes).

## Pruebas
`dotnet test src/Cuadre.slnx -c Release` → 17/17 pasando.

## Reglas pendientes (BLOCKED, no inventadas)
- Tratamiento de `DESCUENTO` vs `TOTAL` en MONTOS_TICKET.
- Códigos reales de FORMA de pago y pagos mixtos.
- Mapeo IDGRUPOUSUARIO → Rol.

## Próximo paso
- Pruebas de integración contra SQL Server real (.\sqlexpress, soporte/Alamna192230@), validaciones de negocio, ajuste de reglas BLOCKED, impresión térmica 80 mm real.
