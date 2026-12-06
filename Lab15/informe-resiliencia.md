# Lab 15 — Informe de pruebas y resiliencia

Fecha del intento: 2026-12-06. Entorno: pruebas locales; no se llamó al backend.

## Cobertura local
La suite existente incluye repetición determinista por semilla, no mutación del equipo, estabilidad de orden, daño mínimo, límite de rondas y estructura del resultado. Añadí casos para equipo vacío (entrada inválida), empate por límite y selección/vida de objetivos. Estos cubren reglas puras y no acreditan integración de Cloud Save.

## Ejecución
Unity EditMode pasó **43/43 pruebas** el 6 de diciembre de 2026 (job `2bde289d8b284de884fb382e05c5f945`). Esto valida reglas y componentes del cliente Unity. No es la suite NUnit de Cloud Code.

La suite NUnit de `Tienda/TestProject/TestProject.csproj` sigue pendiente. Un intento anterior identificó el ensamblado, pero quedó detenido tras “1 archivos de prueba … coincidieron” y se interrumpió a los 40 s. No se atribuye ese conteo a las 43 pruebas de Unity.

## Resultados de red/concurrencia
Pendiente: latencia 2000 ms/pérdida 30 %, reintentos reales, retención de recibos con 21 operaciones, 50 llamadas simultáneas y 20 carreras de compra. El usuario mostró autenticación de UGS CLI y despliegue exitoso a development en su consola; este checkout no tiene la configuración local de esa CLI ni un bot de carga, por lo que no se ejecutaron peticiones de prueba en la nube ni se inventaron tiempos, percentiles o conteos.

## Riesgos que deben cerrarse
- No afirmar idempotencia concurrente hasta medir estado final del jugador bajo reintentos y colisiones de write-lock.
- Definir retención por tiempo/cantidad y documentar qué ocurre al vencer; la implementación actual limita operaciones a 20.
- Usar usuarios efímeros de development y no guardar tokens en scripts o salidas.
- Para carga, detener el ensayo ante 429/errores de autenticación y registrar p50, p95, peor caso y tasa de error.
