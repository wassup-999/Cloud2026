using System.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Cloud2026.Services;

namespace Cloud2026.UI
{
    /// <summary>Presenta el estado Protected y permite probar la tienda Cloud Code desde Unity.</summary>
    public sealed class UGSTiendaPanel : MonoBehaviour
    {
        [SerializeField] private UGSEconomiaService economiaService;
        [SerializeField] private TMP_Text balanceText;
        [SerializeField] private TMP_Text inventoryText;
        [SerializeField] private TMP_Text statusText;
        [SerializeField] private TMP_Text eventText;
        [SerializeField] private Button buyHeroButton;
        [SerializeField] private Button buyBoxButton;
        [SerializeField] private Button retryButton;
        [SerializeField] private Button backButton;
        [SerializeField] private GameObject mainMenuRoot;
        private bool _busy;

        private void Update()
        {
            var liveOps = EventoLiveOps.Instancia;
            if (eventText == null) return;
            eventText.text = liveOps?.Campana != null && liveOps.SegundosRestantesActuales > 0
                ? $"{liveOps.Campana.nombre} · daño ×{liveOps.Campana.multiplicadorDano:0.##} · descuento {liveOps.Campana.descuentoTienda:P0} · quedan {liveOps.Contador()}"
                : "Sin evento activo";
        }

        private void OnEnable()
        {
            if (economiaService == null) economiaService = FindFirstObjectByType<UGSEconomiaService>();
            SetStatus("Consultando la tienda segura en production…");
            Telemetria.Registrar(Eventos.TiendaAbierta, new System.Collections.Generic.Dictionary<string, object> { ["origen"] = "menu" });
            _ = RefreshAsync();
        }

        public async void ComprarGuerrero() => await BuyAsync("COMPRA_GUERRERO");
        public async void ComprarCajaBasica() => await BuyAsync("COMPRA_CAJA_BASICA");
        public async void ReclamarBonoBienvenida()
        {
            if (_busy || economiaService == null) return;
            _busy = true; SetButtons(false);
            try
            {
                var result = await economiaService.ReclamarBonusBienvenidaAsync();
                SetStatus(result?.Mensaje ?? "No se pudo reclamar el bono.");
                RenderState();
            }
            finally { _busy = false; SetButtons(true); }
        }
        public void VolverAlMenu()
        {
            gameObject.SetActive(false);
            if (mainMenuRoot != null) mainMenuRoot.SetActive(true);
        }

        public async void ReintentarUltimaCompra()
        {
            if (_busy || economiaService == null) return;
            _busy = true; SetButtons(false);
            try
            {
                var success = await economiaService.ReenviarUltimaCompraAsync();
                var result = economiaService.UltimoResultado;
                SetStatus(success && result != null
                    ? result.Repetida ? "Reintento idempotente: operación reconocida; no se volvió a cobrar."
                                      : "La compra se procesó; revisa el resultado de la operación."
                    : result?.Mensaje ?? "No hay una operación anterior para reenviar.");
                RenderState();
            }
            finally { _busy = false; SetButtons(true); }
        }

        private async Task BuyAsync(string purchaseId)
        {
            if (_busy || economiaService == null) return;
            _busy = true; SetButtons(false);
            SetStatus("Enviando solo idCompra e idOperacion a ComprarHeroe…");
            try
            {
                var success = await economiaService.RealizarCompra(purchaseId);
                var result = economiaService.UltimoResultado;
                SetStatus(success
                    ? result != null && result.Repetida ? "Operación repetida: el servidor devolvió el resultado previo sin cobrar."
                                                       : $"Compra confirmada por el servidor. Saldo: {result?.Saldo} {result?.Moneda}."
                    : result?.Mensaje ?? "La compra no se completó. Revisa la consola de Unity.");
                if (success && result != null)
                    Telemetria.Registrar(Eventos.PersonajeComprado, new System.Collections.Generic.Dictionary<string, object>
                    { ["heroe"] = result.Heroe ?? "", ["moneda"] = result.Moneda ?? "", ["precio"] = result.Precio });
                else if (result != null && result.Faltante > 0)
                    Telemetria.Registrar(Eventos.CompraFallidaSinFondos, new System.Collections.Generic.Dictionary<string, object>
                    { ["heroe"] = purchaseId, ["faltante"] = result.Faltante });
                RenderState();
            }
            finally { _busy = false; SetButtons(true); }
        }

        private async Task RefreshAsync()
        {
            if (economiaService == null) return;
            try
            {
                await economiaService.CargarEconomia();
                RenderState();
                if (statusText != null && statusText.text.StartsWith("Consultando"))
                    SetStatus("Datos leídos desde Protected Cloud Save.");
            }
            catch (System.Exception exception) { SetStatus("No se pudo consultar la economía: " + exception.Message); }
        }

        private void RenderState()
        {
            if (economiaService == null) return;
            var balances = economiaService.Saldos.monedas;
            if (balanceText != null)
                balanceText.text = balances.Count == 0 ? "Saldos Protected: sin monedas"
                    : "Saldos Protected: " + string.Join("  ·  ", balances.ConvertAll(item => $"{item.id}: {item.cantidad}"));
            var heroes = economiaService.Inventario.heroes;
            var objects = economiaService.Inventario.objetos;
            if (inventoryText != null)
                inventoryText.text = $"Inventario Protected\nHéroes: {(heroes.Count == 0 ? "—" : string.Join(", ", heroes))}\n" +
                                     $"Objetos: {(objects.Count == 0 ? "—" : string.Join(", ", objects))}";
        }

        private void SetStatus(string message) { if (statusText != null) statusText.text = message; }
        private void SetButtons(bool enabled)
        {
            if (buyHeroButton != null) buyHeroButton.interactable = enabled;
            if (buyBoxButton != null) buyBoxButton.interactable = enabled;
            if (retryButton != null) retryButton.interactable = enabled;
        }
    }
}
