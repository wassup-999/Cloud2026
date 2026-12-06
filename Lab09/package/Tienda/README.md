# Lab 07: compra segura en Cloud Code

El módulo `Tienda` mantiene al servidor como única autoridad para los precios, los saldos y el inventario. El cliente solicita una compra con `idCompra` e `idOperacion`; no envía precio, saldo ni identidad del jugador.

## Endpoints

- `HoraDelServidor`: comprueba el circuito Cloud Code y devuelve hora UTC, entorno y jugador autenticado.
- `ConsultarEconomia`: inicializa el estado protegido una vez; migra `saldos` e `inventario` de la clase Default cuando existen, o crea el saldo inicial desde Remote Config.
- `ComprarHeroe`: valida el catálogo y el saldo en el servidor. Guarda `saldos`, `inventario` y los últimos veinte resultados idempotentes en una sola escritura de Protected Cloud Save.

Remote Config se consulta con el token del jugador (`context.AccessToken`). Cloud Save Protected se lee y escribe con el token de servicio (`context.ServiceToken`); la migración de los datos Default se lee con el token del jugador. Un conflicto 409 no cambia el estado y se devuelve al cliente para reintentar con el mismo `idOperacion`.

El componente `UGSEconomiaService` ya usa el módulo `Tienda`, consulta `Protected` y reintenta conflictos conservando el GUID de operación. Los botones existentes `ComprarGuerrero` y `ComprarCajaBasica` usan los identificadores del catálogo.

## Compilar y desplegar

Se requiere el SDK de .NET 9 y la CLI de Unity Gaming Services. La clave de cuenta de servicio se configura localmente con `ugs login`; nunca se guarda en este repositorio.

```powershell
ugs config set project-id <ID_DEL_PROYECTO>
ugs config set environment-name production
ugs status
ugs env list
dotnet build .\Project\Tienda.csproj
ugs deploy .\Tienda.sln
```

La cuenta de servicio requiere los roles indicados en la guía del laboratorio para Cloud Code, Cloud Save, Remote Config y lectura de entornos. El archivo `FolderProfile.pubxml` publica para Linux x64 con `net9.0`.

## Verificación en el Dashboard

1. Comprueba que `Tienda` muestra los endpoints `HoraDelServidor`, `ConsultarEconomia` y `ComprarHeroe` en `production`.
2. Ejecuta `ConsultarEconomia` con un jugador de pruebas y captura `Player Data > Protected` antes de comprar.
3. Compra `COMPRA_GUERRERO` desde la escena `MainFlow` en Unity. Captura la respuesta del servidor y `Protected` después de comprar.
4. Repite el mismo `idOperacion` y confirma que la respuesta marca `Repetida` y no vuelve a descontar.
5. Prueba una compra sin fondos y confirma que las tres llaves protegidas no cambian.
6. Documenta el intento de enviar precio/saldo/PlayerId falsos: esos campos no son argumentos del endpoint.

Las capturas reales se agregan a la guía del documento cuando el Dashboard esté autenticado. No se incluyen imágenes de evidencia simuladas en el repositorio.
