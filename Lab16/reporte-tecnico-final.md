# Reporte técnico final — Cloud2026

**Corte:** 6 de diciembre de 2026. Las mediciones históricas de las guías no equivalen a resultados repetidos en este corte.

## Seguridad

El código delega compras y combates en Cloud Code y usa Protected Cloud Save para el estado autoritativo. El usuario mostró autenticación de la cuenta de servicio y `development` seleccionado en PowerShell. La CLI del proceso aislado de Codex no accede a esas credenciales; no se ejecutaron auditorías REST desde aquí. Siguen pendientes el intento real de escritura directa a Protected, la auditoría de roles, la rotación registrada y una búsqueda histórica de secretos/logs.

En el Dashboard de Cloud Code, entorno `development`, se revisó el periodo disponible de los últimos siete días: no aparecen entradas. La página inicialmente también mostró cero registros en los últimos 30 minutos. Esto no prueba que no existan errores históricos ni completa el rango de dos semanas solicitado por la guía. La captura incluye el estado visible del panel y el periodo consultado.

## Escalabilidad

No hay wrapper `Metricas` en los tres endpoints principales, así que los conteos no están validados contra logs estructurados. Tampoco se ejecutó carga UGS en este corte. El resumen del Dashboard mostraba actividad acumulada en el mes, pero no permite atribuirla a una prueba de carga. La proyección debe etiquetarse como estimación por lectura del código, no como telemetría medida.

## Resiliencia

`dotnet test Tienda/TestProject/TestProject.csproj -c Release --no-restore` compiló el módulo y el ensamblado NUnit, pero no terminó ni produjo conteo de pruebas. Unity EditMode había pasado 43/43 en una ejecución previa del mismo día; eso solo valida el cliente. No se midieron latencia, pérdida, reintentos de red, 50 solicitudes simultáneas, carrera de compras, ni rollback de UGS.

El servidor conserva recibos de idempotencia con límite de 20 operaciones. La guía define el alcance y riesgos del límite, pero la retención temporal de producción continúa sin política aprobada.

## Evidencia disponible

- Lab15 incluye captura del `ugs status` del usuario. Confirma su sesión PowerShell y entorno `development`; no comparte el secreto.
- Figura 1 muestra Cloud Code → Logs del Dashboard en `development`, sin entradas durante los últimos siete días consultados. Se ocultó el nombre de cuenta del encabezado.
- No se adjuntan capturas ficticias de pruebas cloud, Protected, Access Control ni consola de roles.

## Deuda técnica para cerrar

1. Diagnosticar el bloqueo del runner NUnit, ejecutar la suite y probar el test gate con una mutación reversible.
2. Ejecutar en development las verificaciones REST de Protected/control, idempotencia, red mala, carga y carrera; recopilar métricas y logs sin secretos.
3. Auditar production por 14 días, clasificar errores recurrentes, revisar Access Control y documentar una rotación de clave.
4. Instrumentar `Metricas` sin player IDs; validar contadores y duraciones contra los registros reales.
5. Definir retención temporal de recibos y probar rollback con compatibilidad de datos.

## Guion de demostración

1. Ejecutar y repetir un combate con el mismo identificador de operación.
2. Intentar manipular daño/precio desde el cliente y comprobar que el servidor calcula el resultado.
3. Mostrar Protected y el rechazo de escritura directa, una vez completada la prueba de auditoría.
4. Mostrar métricas y carga después de ejecutarlas en development.
5. Explicar medidas verificadas, pendientes y límites de la evidencia.

## Presentación — cinco bloques

1. Problema: integridad de economía y evolución del juego.
2. Arquitectura: cliente, Cloud Code autoritativo, Protected Cloud Save, Remote Config y Analytics con consentimiento.
3. Demo: combate determinista, reintento, seguridad de saldo y evento.
4. Mediciones: separar cifras observadas, estimaciones y valores históricos.
5. Decisiones siguientes: observabilidad, retención, CI, carga y acceso mínimo.
