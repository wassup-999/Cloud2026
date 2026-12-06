# S13 — Plan de telemetría

Convención: `snake_case`, español, sustantivo + participio. El SDK permanece sin recolección hasta que el jugador acepta el consentimiento. No se envía información personal como parámetro.

| Evento | Parámetros | Punto de registro | Estado en Dashboard / development |
|---|---|---|---|
| `juego_iniciado` | — | al aceptar consentimiento e iniciar Analytics | Creado y habilitado |
| `tutorial_completado` | `segundos` entero | `Telemetria.RegistrarTutorialCompletado` al terminar el tutorial | Creado y habilitado; vinculado a `segundos` |
| `primer_combate_iniciado` | `nivel_rival` entero | respuesta autoritativa del primer combate por cuenta | Creado y habilitado |
| `combate_iniciado` | `nivel_rival` entero | respuesta autoritativa del combate | Creado y habilitado |
| `combate_ganado` | `heroe` string, `nivel_rival` entero, `turnos` entero | resultado de Cloud Code | Creado y habilitado |
| `combate_perdido` | `heroe` string, `nivel_rival` entero, `turnos` entero | resultado de Cloud Code | Creado y habilitado |
| `tienda_abierta` | `origen` string | apertura del panel | Creado y habilitado |
| `personaje_comprado` | `heroe` string, `moneda` string, `precio` entero | recibo de compra de Cloud Code | Creado y habilitado |
| `compra_fallida_sin_fondos` | `heroe` string, `faltante` entero | rechazo por fondos insuficientes | Creado y habilitado |

**Estado de Dashboard (6 de diciembre de 2026):** se verificaron los ocho parámetros personalizados: `heroe`, `origen`, `moneda` (STRING), `nivel_rival`, `turnos`, `segundos`, `precio`, `faltante` (INTEGER). Se crearon y habilitaron los nueve esquemas en `development`, asociados con los parámetros listados. No están replicados a `production`. El reporte `S13 - Victorias por heroe` se guardó con las dos medidas y dimensión `heroe`, pero no devuelve datos. El funnel de cuatro pasos se configuró, aunque el botón Apply permanece deshabilitado y no permite guardarlo mientras no haya datos. Falta ejecutar sesiones con consentimiento, validar la ingesta, aplicar/guardar el funnel y añadir `nivel_rival` al reporte para comparar dificultad. `tutorial_completado` tiene método y esquema listos, pero el proyecto actual no implementa un flujo de tutorial que lo invoque.
