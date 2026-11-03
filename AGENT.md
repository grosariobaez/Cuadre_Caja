# PUNTOAPARTE — CUADRE DE CAJA (EasyPOS)

Estado: Fase 2 completa (interfaz WPF con 3 vistas + persistencia SQL Server propia).

## Estructura
- `src/Cuadre.Data` — acceso de solo lectura a EasyPOS (5 tablas, consultas parametrizadas, sin NOLOCK) + motor de conciliación + persistencia propia en SQL Server (esquema `Cuadre`: sesiones, denominaciones, movimientos, cuadres, auditoría) + tipos de dominio.
- `src/Cuadre.Wpf` — aplicación WPF .NET 10 con 3 vistas (shell con navegación).
- `src/Cuadre.Tests` — xUnit con repositorio falso en memoria (12 pruebas, todas pasando).

## Fase 1 — lectura y conciliación (commit previo)
- 5 tablas EasyPOS de solo lectura: `TICKET`, `MONTOS_TICKET`, `FORMAS_PAGO_TICKET`, `DESGLOCE_TARJETA`, `DESGLOCE_TRANF`.
- Agregación por ticket antes de conciliar (no multiplica filas).
- Efectivo neto = EFE (Pagado − Devuelta, excluye créditos); DESGLOCE_* solo verificación.
- Reglas no verificadas marcadas BLOCKED en el código.

## Fase 2 — entregado
- Persistencia propia en SQL Server (esquema `Cuadre`, no toca tablas de EasyPOS): `SesionesCaja`, `DenominacionesFondo`, `MovimientosCaja`, `Cuadres`, `Auditoria`. Consultas parametrizadas (SqlClient).
- Vista 1 — Apertura y movimientos: fondo, denominaciones, desembolsos/retiros/entradas, control de sesión única por caja+turno.
- Vista 2 — Cuadre individual: ventas desde EasyPOS (conciliación por día), conteo final, efectivo esperado vs contado, sobrante/faltante, guarda cuadre, volante térmico 80 mm (preview + PrintDialog).
- Vista 3 — Supervisión: cuadres pendientes (aprobar/rechazar con supervisor), consolidado aprobados con totales, reporte A4 (preview + PrintDialog).
- Roles implícitos: cajera abre/cierra, supervisor aprueba. Historial de auditoría inalterable.

## Build
`dotnet build src/Cuadre.slnx -c Release` → 0 errores (solo warnings NU1903 benignes).

## Pruebas
`dotnet test src/Cuadre.slnx -c Release` → 12/12 pasando.

## Configuración
- `CUADRE_EASYPOS_CONN`: cadena SQL Server de EasyPOS (solo lectura).
- `CUADRE_CONN`: cadena SQL Server de la base propia (o igual que EasyPOS, esquema `Cuadre`).
- Valores por defecto: `(localdb)\MSSQLLocalDB;Integrated Security=true;`.

## Próximo paso (Fase 3)
- Autenticación explícita (roles Cajera/Supervisor), credenciales seguras, validaciones de negocio, pruebas de integración contra SQL Server real, ajuste de reglas BLOCKED (descuento, códigos de forma reales).
