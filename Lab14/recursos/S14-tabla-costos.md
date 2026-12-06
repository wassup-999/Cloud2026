# S14 — Modelo de consumo por sesión

Modelo recurrente, 3 combates y una compra: lecturas Cloud Save 10, escrituras Cloud Save 4, lecturas Remote Config 7, publicaciones al leaderboard 3 e invocaciones Cloud Code 5. Fuente de conteos: lectura estática de llamadas en el kit; no es una medición de logs.

| Métrica | Por sesión (p=3) | 10 000 sesiones | Tarifa y free tier consultados 2026-12-06 |
|---|---:|---:|---|
| Cloud Save reads | 10 | 100 000 | 1 000 000/mes gratis; luego US$0.009/10k |
| Cloud Save writes | 4 | 40 000 | 1 000 000/mes gratis; luego US$0.025/10k |
| Remote Config reads | 7 | 70 000 | Verificar consumo/plan en Dashboard |
| Cloud Code invocations | 5 | 50 000 | 1 000 000/mes gratis; luego US$1.50/millón |
| Leaderboard writes | 3 | 30 000 | Tarifa debe confirmarse en el plan de la organización |

Con estas cuotas, el volumen de ejemplo queda debajo de las cuotas gratuitas indicadas para Cloud Save y Cloud Code. No incluye cómputo, almacenamiento ni cargos de la organización; no es una factura estimada.

Fórmulas para p combates: Cloud Save reads = 4 + 2p; Remote Config reads = 1 + 2p; Cloud Save writes = p + 1 compra; leaderboard writes = p; invocaciones = 2 + p. Las inicializaciones nuevas añaden escrituras únicas; reintentos no deben contarse como una operación exitosa adicional. Optimizaciones por medir: compartir consulta Remote Config en combate, con invalidación al vencer; consolidar carga inicial del cliente.

Fuente oficial, revisada el 2026-12-06: https://unity.com/products/gaming-services/pricing. El Dashboard de billing debe prevalecer si los tiers cambian.
