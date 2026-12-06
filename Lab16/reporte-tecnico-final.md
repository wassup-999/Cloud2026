# Reporte técnico final — Cloud2026

**Estado:** corte local del 6 de diciembre de 2026. Las mediciones históricas citadas por la guía no equivalen a pruebas repetidas en este corte.

## Seguridad
Compras, combate, eventos y economía se deciden en Cloud Code y el estado principal se escribe en Protected Cloud Save con write-lock. El cliente envía identificadores de operación/equipo y consume resultados del servidor; precio y cantidad del bono se determinan en servidor. Se añadió consentimiento antes de Analytics. La autenticación de CLI usa `ugs login` local; secretos no se colocan en repositorio.

Pendiente de evidencia de servicio: intento de escritura directa a Protected, revisión de Dashboard de roles, última rotación y auditoría de logs del entorno activo. El código actual tiene logs en cliente que pueden incluir identificador opaco PlayerId en rutas preexistentes; revisar si se conserva según política del curso.

## Escalabilidad
Conteos analíticos del código para sesión de p combates: CS reads 4 + 2p, RC reads 1 + 2p, CS writes p + 1 compra, leaderboard p, Cloud Code invocaciones 2 + p. No están confirmados por logs estructurados: el módulo aún carece de wrapper Metricas instrumentado en los tres endpoints. Para tres combates/10 000 sesiones resulta 100 000 lecturas CS, 40 000 escrituras CS, 70 000 lecturas RC y 50 000 invocaciones Cloud Code, sin sumar otros servicios ni almacenamiento. No se hizo prueba de carga.

## Resiliencia
Las compras y combates aceptan idOperacion y conservan recibos limitados a 20 operaciones; la repetición puede recuperar resultado, pero la ventana de 20 operaciones es un límite explícito. La escritura de ranking va después del estado protegido y no forma transacción global. Unity EditMode pasó 43/43 pruebas el 6 de diciembre de 2026; esto no valida la suite NUnit independiente de Cloud Code, que aún requiere diagnóstico. No se midió latencia, pérdida, concurrencia ni arranque en frío.

## Deuda y acciones para cerrar
1. Diagnosticar y ejecutar la suite NUnit independiente de Cloud Code; conectar test gate con el pipeline.
2. Completar 6 llaves RC ausentes de S05/S06 y añadir verificación segura de versión/REST en development.
3. Implementar y medir Metricas sin player IDs, añadir bot de carga y definir retención temporal de recibos.
4. En Dashboard comprobar Access Control, roles, logs, Analytics schemas y configuración de overrides.
5. Probar procedimiento de rollback con compatibilidad de datos y entorno development.

## Guion de demostración
1. Ejecutar combate y repetirlo; comparar semilla y resultado.
2. Intentar agregar parámetros manipulados de daño/precio desde el cliente y mostrar que no son autoridad.
3. Enseñar estado Protected y rechazo de escritura directa al token de jugador.
4. Activar evento programado y mostrar refresco del cliente, una vez desplegado y habilitado en Dashboard.
5. Mostrar métricas/carga una vez ejecutadas en development; declarar límites medidos y no medidos.

## Presentación — cinco bloques
1. Problema: integridad de economía y evolución del juego.
2. Arquitectura: cliente, Cloud Code autoritativo, Protected Cloud Save, Remote Config, Analytics consentido.
3. Demo: combate determinista, reintento, protección de saldo y evento.
4. Mediciones: solo valores del corte local; resultados cloud y p95 permanecen pendientes.
5. Decisiones futuras: observabilidad, retención temporal, CI, pruebas de carga, acceso mínimo.
