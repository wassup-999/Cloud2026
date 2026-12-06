# S13 — Plan de telemetría

Convención: `snake_case`, español, sustantivo + participio. El SDK permanece sin recolección hasta que el jugador acepta el consentimiento. No se envía información personal como parámetro.

| Evento | Parámetros | Punto de registro |
|---|---|---|
| `juego_iniciado` | — | al aceptar consentimiento e iniciar Analytics |
| `tutorial_completado` | `segundos` entero | `Telemetria.RegistrarTutorialCompletado` al terminar el tutorial |
| `primer_combate_iniciado` | `nivel_rival` entero | respuesta autoritativa del primer combate por cuenta |
| `combate_iniciado` | `nivel_rival` entero | respuesta autoritativa del combate |
| `combate_ganado` | `heroe` string, `nivel_rival` entero, `turnos` entero | resultado de Cloud Code |
| `combate_perdido` | `heroe` string, `nivel_rival` entero, `turnos` entero | resultado de Cloud Code |
| `tienda_abierta` | `origen` string | apertura del panel |
| `personaje_comprado` | `heroe` string, `moneda` string, `precio` entero | recibo de compra de Cloud Code |
| `compra_fallida_sin_fondos` | `heroe` string, `faltante` entero | rechazo por fondos insuficientes |

**Limitaciones de esta entrega:** los esquemas y parámetros deben crearse/habilitarse en Analytics Event Manager. Funnels y Data Explorer requieren una sesión Dashboard y datos aceptados por el esquema. No se incorporan conteos ni capturas de Dashboard inventados. `tutorial_completado` queda como método listo para invocar porque el proyecto actual no implementa un flujo de tutorial.
