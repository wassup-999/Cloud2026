# Lab 15 — Informe de pruebas y resiliencia

Fecha de corte: 6 de diciembre de 2026. El desarrollo local se hizo sobre `Tienda`; las pruebas de red y carga contra UGS no se ejecutaron en este corte.

## Pruebas unitarias

La suite NUnit de Cloud Code contiene casos de combate, progresión, validación de rivales y recibos. `dotnet test Tienda/TestProject/TestProject.csproj -c Release --no-restore` compiló `Tienda.dll` y `TestProject.dll`, pero el runner se quedó después de anunciar que encontró un ensamblado. Se detuvo sin resumen de resultados. No se reporta como suite aprobada. Unity EditMode había pasado 43/43 en esta sesión anterior del 6 de diciembre; son pruebas del cliente Unity, no de Cloud Code.

## Configuración UGS observada

La captura suministrada por el usuario muestra `ugs status` usando una cuenta de servicio, el proyecto `78b3ed69-6fd6-4d8a-911c-2fd37ae72e33` y el entorno `development` seleccionado. Esta es evidencia de la PowerShell del usuario. La CLI disponible en el proceso aislado de Codex no hereda esas credenciales ni configuración, por lo que no se ejecutaron llamadas autenticadas a development.

## Pruebas de resiliencia pendientes

- Simular 2000 ms de latencia y 30 % de pérdida, registrar intentos y duración de la sesión.
- Repetir compra y combate con el mismo `idOperacion`; comprobar efectos en el estado del jugador.
- Confirmar el límite actual de 20 recibos y fijar una política temporal para producción.
- Ejecutar 50 peticiones concurrentes y dos compras simultáneas sobre un mismo jugador; medir media, p95, peor caso y errores.
- Capturar salidas reales de red, bot y Dashboard. No se agregaron métricas inventadas ni capturas de ejecuciones no realizadas.

## Riesgo y política

No afirmar idempotencia concurrente hasta comprobar el estado final en Cloud Save. En una prueba autorizada de carga, usar usuarios efímeros en development, detenerse ante 429 o errores de autenticación y nunca guardar tokens en el repositorio. El historial de 20 operaciones no es una retención temporal: un reintento fuera de la ventana puede procesarse como nuevo.
