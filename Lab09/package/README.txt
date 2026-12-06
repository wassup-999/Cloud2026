Lab 9 - Montgomery Michael

Incluye el módulo Cloud Code Tienda con BuscarRival y validación PvP, tests .NET, panel y servicios Unity, escena MainFlow, Remote Config, índice/consulta Cloud Save, guía resuelta y capturas reales.

Verificación local: dotnet build correcto; dotnet test: 9 aprobadas, 0 fallidas, 0 omitidas.

Estado remoto: Cloud Save Public aceptó publicaciones de tres perfiles de prueba. El Dashboard de production mostró que Tienda remoto conserva ComprarHeroe, ConsultarEconomia y HoraDelServidor; la llamada a BuscarRival devolvió HTTP 404. La función y el índice nuevos aún no están publicados ni verificados en production. La CLI ugs status de este entorno informó que no hay credenciales configuradas.

Para completar el tramo remoto: autenticar la CLI en el equipo que tiene el service account, ejecutar `ugs deploy .\Tienda.sln` desde la carpeta Tienda y crear el índice de jugador `nivel` según S09-indice-nivel.json; luego correr la búsqueda desde perfiles A/B/C.

No contiene secretos, carpetas bin/obj ni temporales.
