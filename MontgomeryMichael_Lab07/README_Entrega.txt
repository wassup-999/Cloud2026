Cloud Code Lab 07 — Tienda segura

Contenido
- Tienda/: módulo C# de Cloud Code, proyecto de pruebas y perfil de publicación. No incluye bin/, obj/ ni credenciales.
- Cliente/: cambios de Unity para autenticar jugador invitado, consultar la tienda segura y usar Cloud Code/Cloud Save Protected.
- Capturas/: imágenes exportadas del informe.
- Informe_Lab07.docx: copia exportada del documento de laboratorio actualizado.

Verificación local
- Módulo y proyecto de pruebas: dotnet build .\Tienda\Tienda.sln --no-restore -m:1
- Despliegue (con la CLI ya autenticada y configurada): ugs deploy .\Tienda\Tienda.sln
- La clave de cuenta de servicio debe permanecer en la configuración local de ugs, fuera de este paquete y del repositorio.

El Dashboard mostró Tienda en production con ComprarHeroe, ConsultarEconomia y HoraDelServidor. Se añadió una corrección final a LoadOrInitialize para tratar placeholders Protected vacíos como estado no inicializado; el código compila, pero esa última corrección está pendiente de desplegar. `ugs status` en esta sesión indica que no hay credenciales locales. En la PowerShell donde ya está autenticada la CLI, ejecuta `ugs deploy .\Tienda\Tienda.sln` para publicar el paquete final. No hace falta volver a crear ni compartir una clave.

La carga a Canvas queda a cargo del estudiante mientras no se disponga de la URL del curso/tarea en esta sesión.
