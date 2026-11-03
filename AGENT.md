# PUNTOAPARTE — CUADRE DE CAJA (EasyPOS)

Estado: Fase 1 completa (integración de lectura + conciliación por ticket + pruebas).

## Estructura
- `src/Cuadre.Data` — acceso de solo lectura a EasyPOS (`Microsoft.Data.SqlClient`, consultas parametrizadas, sin NOLOCK, sin modificar tablas operativas) + motor de conciliación + tipos de dominio (`Cuadre.Core.*` namespaces dentro del proyecto Data).
- `src/Cuadre.Wpf` — aplicación WPF .NET 10 (referencia a Data).
- `src/Cuadre.Tests` — xUnit con repositorio falso en memoria (13 pruebas, todas pasando).

## Fase 1 — entregado
- 5 tablas EasyPOS de solo lectura: `TICKET`, `MONTOS_TICKET`, `FORMAS_PAGO_TICKET`, `DESGLOCE_TARJETA`, `DESGLOCE_TRANF`.
- Consultas por intervalo `[inicio, fin)`, filtrado opcional por `IDCOMPANIA`, parámetros SQL (no concatenación).
- Agregación por ticket ANTES de conciliar (no multiplica filas por joins entre tablas de detalle).
- `ReconciliacionService.ReconciliarTicket` y `ReconciliarDia`.
- Reglas aplicadas: efectivo neto = EFE (Pagado - Devuelta, sin créditos); DESGLOCE_TARJETA/TRANF son solo verificación, no se suman dos veces; créditos no son efectivo; `TICKET` no se asume globalmente único (clave Caja+Fecha+Ticket).
- Descuentos, anulaciones, vueltas, pagos mixtos y transferencias: diferencias detectadas y causas expuestas; no se declara cuadrado sin explicación.
- Reglas no verificadas (tratamiento de `DESCUENTO` vs `TOTAL`, códigos reales de FORMA, pagos mixtos reales) marcadas con `BLOCKED` en el código, no se inventan fórmulas.

## Próximo paso (Fase 2)
- Interfaz WPF: 3 vistas (Apertura/movimientos, Cuadre individual, Supervisión).
- Fondos iniciales, denominaciones, desembolsos/retiros, conteo final, sobrante/faltante.
- Persistencia en esquema propio (cuadres, movimientos, auditoría), volante térmico 80 mm.

## Build
`dotnet build src/Cuadre.slnx -c Release` → 0 errores (solo warnings NU1903 benignes de paquete transitorio de SqlClient).

## Pruebas
`dotnet test src/Cuadre.slnx -c Release` → 13/13 pasando.

## Seguridad pendiente
- Roles Cajera/Supervisor, conexión con usuario SQL de mínimos permisos, credenciales fuera de código/logs, historial inalterable.
