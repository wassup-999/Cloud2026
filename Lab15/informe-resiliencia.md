# Lab 15 — Informe de pruebas y resiliencia

Fecha del intento: 2026-12-06. Entorno: pruebas locales; no se llamó al backend.

## Cobertura local
La suite existente incluye repetición determinista por semilla, no mutación del equipo, estabilidad de orden, daño mínimo, límite de rondas y estructura del resultado. Añadí casos para equipo vacío (entrada inválida), empate por límite y selección/vida de objetivos. Estos cubren reglas puras y no acreditan integración de Cloud Save.

## Ejecución
Comando: `dotnet test Tienda/TestProject/TestProject.csproj -c Release --no-restore -v m`. Compiló Tienda y TestProject e identificó el ensamblado de pruebas, pero el runner quedó detenido tras “1 archivos de prueba … coincidieron”; se interrumpió tras 40 s. No hay conteo de pruebas aprobadas ni se afirma que la suite pasó.

## Resultados de red/concurrencia
Pendiente: latencia 2000 ms/pérdida 30 %, reintentos reales, retención de recibos con 21 operaciones, 50 llamadas simultáneas y 20 carreras de compra. No hay credencial/configuración confirmada ni bot de carga en este checkout; no se ejecutaron peticiones de prueba en la nube ni se inventaron tiempos, percentiles o conteos.

## Riesgos que deben cerrarse
- No afirmar idempotencia concurrente hasta medir estado final del jugador bajo reintentos y colisiones de write-lock.
- Definir retención por tiempo/cantidad y documentar qué ocurre al vencer; la implementación actual limita operaciones a 20.
- Usar usuarios efímeros de development y no guardar tokens en scripts o salidas.
- Para carga, detener el ensayo ante 429/errores de autenticación y registrar p50, p95, peor caso y tasa de error.
