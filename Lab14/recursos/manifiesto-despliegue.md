# Manifiesto de despliegue

## Recursos CLI
- Cloud Code: `Tienda/Tienda.sln`
- Remote Config base: S08, S10, S11, S12 `campana_evento`, S12 `bonus_bienvenida` (la tabla S05/S06 no existe en este checkout y el pipeline detendrá el deploy si falta).
- Leaderboard: `Tienda/trofeos_dvsc.lb`
- Access Control: `Tienda/S11-politica-ranking.ac`

## Manual en Dashboard
- Overrides de Game Overrides (S12)
- Esquemas/eventos de Analytics (S13)
- Índice de rivales (S09)
- Creación del environment y comprobación de roles

## Restricciones
El script exige `UGS_PROJECT_ID`, valida target, pide `-Confirmar` para production, ejecuta NUnit antes de cambiar el servicio y soporta `-Simular`. La autenticación se toma de `ugs login`. No exporta secretos. La fase REST de versión/economía aún requiere configurar un verificador autenticado y está declarada pendiente.
