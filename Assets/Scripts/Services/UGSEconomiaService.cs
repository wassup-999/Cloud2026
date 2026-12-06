using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using Unity.Services.Core;
using Unity.Services.Authentication;
using Unity.Services.CloudCode;
using Unity.Services.CloudSave;
using Unity.Services.CloudSave.Models;
using Unity.Services.CloudSave.Models.Data.Player;
using CloudCodeSdk = Unity.Services.CloudCode.CloudCodeService;
using CloudSaveSdk = Unity.Services.CloudSave.CloudSaveService;

namespace Cloud2026.Services
{
    [Serializable] public class MonedaSaldo { public string id; public int cantidad; }
    [Serializable] public class SaldosJugador { public int version = 1; public List<MonedaSaldo> monedas = new List<MonedaSaldo>(); }
    [Serializable] public class InventarioJugador
    {
        public int version = 1;
        public List<string> objetos = new List<string>();
        public List<string> heroes = new List<string>();
        public Dictionary<string, int> nivelesHeroes = new Dictionary<string, int>();
        public Dictionary<string, int> experienciaHeroes = new Dictionary<string, int>();
    }

    [Serializable] public class MonedaRespuesta { public string Id; public int Cantidad; }
    [Serializable] public class SaldosRespuesta { public int Version; public List<MonedaRespuesta> Monedas; }
    [Serializable] public class InventarioRespuesta { public int Version; public List<string> Objetos; public List<string> Heroes; }
    [Serializable] public class ResultadoEconomia { public string PlayerId; public SaldosRespuesta Saldos; public InventarioRespuesta Inventario; }
    [Serializable] public class ResultadoCompra
    {
        public bool Exito;
        public bool Repetida;
        public bool Conflicto;
        public string Mensaje;
        public string PlayerId;
        public string IdCompra;
        public string Heroe;
        public string Moneda;
        public int Saldo;
        public int Precio;
        public int Faltante;
    }
    [Serializable] public class ResultadoBonusBienvenida
    {
        public bool Exito; public string Mensaje; public string Moneda; public int Cantidad; public int Saldo;
    }

    [Serializable] public class RespuestaHoraServidor
    {
        public string ServerTimeUtc;
        public string Environment;
        public string PlayerId;
    }

    /// <summary>
    /// La tienda cliente no calcula ni escribe economía. Cloud Code decide el precio,
    /// comprueba fondos y persiste la transacción en Protected Cloud Save.
    /// </summary>
    public sealed class UGSEconomiaService : MonoBehaviour
    {
        private const string ModuleName = "Tienda";
        private const string EndpointBuy = "ComprarHeroe";
        private const string EndpointQuery = "ConsultarEconomia";
        private const string BalanceKey = "saldos";
        private const string InventoryKey = "inventario";

        [Tooltip("Las compras y la lectura de economía pasan por Cloud Code y Protected Cloud Save.")]
        public bool UsarServidor = true;

        public SaldosJugador Saldos { get; private set; } = new SaldosJugador();
        public InventarioJugador Inventario { get; private set; } = new InventarioJugador();
        public ResultadoCompra UltimoResultado { get; private set; }

        private bool _isCalling;
        private string _pendingOperationId = string.Empty;
        private string _pendingPurchaseId = string.Empty;
        private string _lastCompletedOperationId = string.Empty;
        private string _lastCompletedPurchaseId = string.Empty;

        public async Task CargarEconomia()
        {
            if (!UsarServidor)
            {
                Debug.LogError("[Economia] UsarServidor debe estar activo; la economía local no es autoridad.");
                return;
            }

            if (!IsReady)
            {
                Debug.LogWarning("[Economia] Inicia sesión antes de consultar la economía.");
                return;
            }

            try
            {
                var serverTime = await CloudCodeSdk.Instance.CallModuleEndpointAsync<RespuestaHoraServidor>(
                    ModuleName, "HoraDelServidor", null);
                if (serverTime == null)
                {
                    Debug.LogError("[Economia] HoraDelServidor devolvió una respuesta vacía; no se consultará la economía.");
                    return;
                }
                Debug.Log($"[Economia] Cloud Code respondió desde {serverTime.Environment} a las {serverTime.ServerTimeUtc} UTC " +
                          $"para el jugador {serverTime.PlayerId}.");

                // El endpoint migra el estado legado de Default una sola vez o crea el inicial desde Remote Config.
                await CloudCodeSdk.Instance.CallModuleEndpointAsync<ResultadoEconomia>(
                    ModuleName, EndpointQuery, null);

                // El cliente solo lee la clase protegida; no tiene una ruta para escribirla.
                await RefrescarDesdeProtegido();
            }
            catch (CloudCodeRateLimitedException ex)
            {
                Debug.LogWarning($"[Economia] Límite de llamadas Cloud Code; espera {ex.RetryAfter} s. {ex.Reason}");
            }
            catch (CloudCodeException ex)
            {
                Debug.LogError($"[Economia] No se pudo consultar la tienda ({ex.Reason}): {ex.Message}");
            }
            catch (CloudSaveException ex)
            {
                Debug.LogError($"[Economia] No se pudo leer Protected Cloud Save ({ex.Reason}): {ex.Message}");
            }
            catch (RequestFailedException ex)
            {
                Debug.LogError($"[Economia] Falló la consulta de economía ({ex.ErrorCode}): {ex.Message}");
            }
        }

        public async Task<bool> RealizarCompra(string idCompra)
        {
            // Evita que la interfaz muestre el resultado anterior si esta solicitud no llega al servidor.
            UltimoResultado = null;

            if (!UsarServidor)
            {
                Debug.LogError("[Economia] Compra bloqueada: activa UsarServidor.");
                return false;
            }

            if (!IsReady || string.IsNullOrWhiteSpace(idCompra))
            {
                Debug.LogWarning("[Economia] La compra necesita una sesión iniciada y un identificador de catálogo.");
                return false;
            }

            if (_isCalling)
            {
                Debug.LogWarning("[Economia] Ya hay una compra en curso.");
                return false;
            }

            // Si se perdió una respuesta, el siguiente intento reutiliza este mismo GUID.
            if (_pendingPurchaseId != idCompra || string.IsNullOrEmpty(_pendingOperationId))
            {
                _pendingPurchaseId = idCompra;
                _pendingOperationId = Guid.NewGuid().ToString("N");
            }

            _isCalling = true;
            try
            {
                for (var attempt = 1; attempt <= 3; attempt++)
                {
                    // No enviar precio, saldo ni PlayerId. La función deriva al jugador del token.
                    var arguments = new Dictionary<string, object>
                    {
                        { "idCompra", idCompra },
                        { "idOperacion", _pendingOperationId }
                    };

                    var result = await CloudCodeSdk.Instance.CallModuleEndpointAsync<ResultadoCompra>(
                        ModuleName, EndpointBuy, arguments);

                    if (result == null)
                    {
                        Debug.LogError("[Economia] Cloud Code devolvió una respuesta vacía; conserva el idOperacion para reintentar.");
                        return false;
                    }
                    UltimoResultado = result;

                    if (result.Conflicto)
                    {
                        Debug.LogWarning($"[Economia] {result.Mensaje} Intento {attempt}/3.");
                        if (attempt < 3) continue;
                        return false;
                    }

                    if (!result.Exito)
                    {
                        _pendingOperationId = string.Empty;
                        _pendingPurchaseId = string.Empty;
                        Debug.LogWarning($"[Economia] Compra rechazada por el servidor: {result.Mensaje}");
                        return false;
                    }

                    Debug.Log($"[Economia] {(result.Repetida ? "Reintento reconocido" : "Compra confirmada")} por el servidor. " +
                              $"Jugador {result.PlayerId}, héroe {result.Heroe}, saldo {result.Saldo} {result.Moneda}, " +
                              $"idOperacion {_pendingOperationId}.");

                    await RefrescarDesdeProtegido();
                    _lastCompletedPurchaseId = _pendingPurchaseId;
                    _lastCompletedOperationId = _pendingOperationId;
                    _pendingOperationId = string.Empty;
                    _pendingPurchaseId = string.Empty;
                    return true;
                }

                return false;
            }
            catch (CloudCodeRateLimitedException ex)
            {
                Debug.LogWarning($"[Economia] Límite Cloud Code; el reintento conservará el mismo idOperacion. Espera {ex.RetryAfter} s. {ex.Reason}");
                return false;
            }
            catch (CloudCodeException ex)
            {
                // Se mantiene el GUID por si la primera petición sí llegó al servidor.
                Debug.LogError($"[Economia] Falló la compra ({ex.Reason}); el siguiente intento conservará el idOperacion: {ex.Message}");
                return false;
            }
            catch (CloudSaveException ex)
            {
                Debug.LogError($"[Economia] La compra llegó al servidor, pero no se refrescó Protected ({ex.Reason}): {ex.Message}");
                return false;
            }
            catch (RequestFailedException ex)
            {
                // Se conserva el GUID: una respuesta perdida no debe convertirse en un cobro doble.
                Debug.LogError($"[Economia] Falló la petición ({ex.ErrorCode}); el siguiente intento conservará el idOperacion: {ex.Message}");
                return false;
            }
            finally
            {
                _isCalling = false;
            }
        }

        public void ComprarGuerrero() => _ = RealizarCompra("COMPRA_GUERRERO");
        public void ComprarCajaBasica() => _ = RealizarCompra("COMPRA_CAJA_BASICA");

        public async Task<ResultadoBonusBienvenida> ReclamarBonusBienvenidaAsync()
        {
            if (!IsReady) return new ResultadoBonusBienvenida { Mensaje = "Inicia sesión antes de reclamar el bono." };
            try
            {
                await CargarEconomia();
                var result = await CloudCodeSdk.Instance.CallModuleEndpointAsync<ResultadoBonusBienvenida>(
                    ModuleName, "ReclamarBonusBienvenida", null);
                if (result?.Exito == true) await RefrescarDesdeProtegido();
                return result ?? new ResultadoBonusBienvenida { Mensaje = "Cloud Code devolvió una respuesta vacía." };
            }
            catch (Exception exception)
            {
                Debug.LogError("[Economia] Falló el bono de bienvenida: " + exception.Message);
                return new ResultadoBonusBienvenida { Mensaje = "No se pudo reclamar el bono." };
            }
        }

        /// <summary>Reenvía la última compra aceptada con el mismo id para demostrar la idempotencia.</summary>
        public void ReenviarUltimaCompra()
        {
            _ = ReenviarUltimaCompraAsync();
        }

        public async Task<bool> ReenviarUltimaCompraAsync()
        {
            if (_isCalling || string.IsNullOrEmpty(_lastCompletedOperationId))
            {
                Debug.LogWarning("[Economia] Todavía no hay una compra que se pueda repetir.");
                return false;
            }

            _pendingPurchaseId = _lastCompletedPurchaseId;
            _pendingOperationId = _lastCompletedOperationId;
            Debug.Log($"[Economia] Reenviando {_pendingPurchaseId} con idOperacion {_pendingOperationId}.");
            return await RealizarCompra(_lastCompletedPurchaseId);
        }

        private async Task RefrescarDesdeProtegido()
        {
            var keys = new HashSet<string> { BalanceKey, InventoryKey };
            var options = new LoadOptions(new ProtectedReadAccessClassOptions());
            var data = await CloudSaveSdk.Instance.Data.Player.LoadAsync(keys, options);

            if (data.TryGetValue(BalanceKey, out var balance))
                Saldos = balance.Value.GetAs<SaldosJugador>();
            if (data.TryGetValue(InventoryKey, out var inventory))
                Inventario = inventory.Value.GetAs<InventarioJugador>();

            Saldos ??= new SaldosJugador();
            Inventario ??= new InventarioJugador();
            Debug.Log($"[Economia] Estado leído de Protected: {Saldos.monedas.Count} saldos, {Inventario.heroes.Count} héroes.");
        }

        private bool IsReady =>
            UnityServices.State == ServicesInitializationState.Initialized &&
            AuthenticationService.Instance.IsSignedIn;
    }
}
