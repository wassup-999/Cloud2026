# S13 — Plan de telemetría

Convención: `snake_case`, español, sustantivo + participio. El SDK permanece sin recolección hasta que el jugador acepta el consentimiento. No se envía información personal como parámetro.

| Evento | Parámetros | Punto de registro | Estado en Dashboard / development |
|---|---|---|---|
| `juego_iniciado` | — | al aceptar consentimiento e iniciar Analytics | Creado y habilitado |
| `tutorial_completado` | `segundos` entero | `Telemetria.RegistrarTutorialCompletado` al terminar el tutorial | Creado y habilitado; vinculado a `segundos` |
| `primer_combate_iniciado` | `nivel_rival` entero | respuesta autoritativa del primer combate por cuenta | Pendiente |
| `combate_iniciado` | `nivel_rival` entero | respuesta autoritativa del combate | Pendiente |
| `combate_ganado` | `heroe` string, `nivel_rival` entero, `turnos` entero | resultado de Cloud Code | Pendiente |
| `combate_perdido` | `heroe` string, `nivel_rival` entero, `turnos` entero | resultado de Cloud Code | Pendiente |
| `tienda_abierta` | `origen` string | apertura del panel | Pendiente |
| `personaje_comprado` | `heroe` string, `moneda` string, `precio` entero | recibo de compra de Cloud Code | Pendiente |
| `compra_fallida_sin_fondos` | `heroe` string, `faltante` entero | rechazo por fondos insuficientes | Pendiente |

**Estado de Dashboard (6 de diciembre de 2026):** se verificaron los ocho parámetros personalizados: `heroe`, `origen`, `moneda` (STRING), `nivel_rival`, `turnos`, `segundos`, `precio`, `faltante` (INTEGER). Se crearon y habilitaron dos de los nueve esquemas: `juego_iniciado` y `tutorial_completado` (este último vinculado a `segundos`). Quedan siete esquemas, recepción/validación de eventos, funnel y reporte de Data Explorer. No se inventan conteos. `tutorial_completado` tiene un método y esquema listos, pero el proyecto actual no implementa un flujo de tutorial que lo invoque.
