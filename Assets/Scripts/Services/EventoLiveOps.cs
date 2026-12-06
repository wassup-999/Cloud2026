using System;
using System.Collections;
using System.Threading.Tasks;
using Unity.Services.Authentication;
using Unity.Services.CloudCode;
using Unity.Services.Core;
using UnityEngine;

namespace Cloud2026.Services
{
    [Serializable] public sealed class EventoCampanaDto
    {
        public bool activo; public string id; public string nombre; public string inicioUtc; public string finUtc;
        public float multiplicadorDano = 1f; public float descuentoTienda;
        public string[] heroesEspeciales; public PremioEventoDto[] botinExclusivo;
    }
    [Serializable] public sealed class PremioEventoDto { public string id; public string tipo; public int cantidad; public int peso; }
    [Serializable] public sealed class EventoJugadorDto { public EventoCampanaDto campana; public int segundosRestantes; }

    /// <summary>Consulta el evento desde el servidor cada 15 s y basa el contador en tiempo monotónico local.</summary>
    public sealed class EventoLiveOps : MonoBehaviour
    {
        public static EventoLiveOps Instancia { get; private set; }
        [SerializeField, Min(5)] private float segundosEntreConsultas = 15f;
        public EventoCampanaDto Campana { get; private set; }
        public int SegundosRestantes { get; private set; }
        public event Action<bool, EventoCampanaDto> EventoCambio;
        private float _lastMonotonic;
        private bool _lastActive;
        private Coroutine _poll;

        private void Awake() { Instancia = this; }
        private void OnDestroy() { if (Instancia == this) Instancia = null; }
        public void Iniciar()
        {
            if (_poll == null) _poll = StartCoroutine(Poll());
        }
        public void Detener()
        {
            if (_poll != null) StopCoroutine(_poll);
            _poll = null;
        }
        private IEnumerator Poll()
        {
            while (true)
            {
                var task = ActualizarAsync();
                while (!task.IsCompleted) yield return null;
                yield return new WaitForSecondsRealtime(segundosEntreConsultas);
            }
        }
        public async Task ActualizarAsync()
        {
            if (UnityServices.State != ServicesInitializationState.Initialized || !AuthenticationService.Instance.IsSignedIn) return;
            try
            {
                var response = await CloudCodeService.Instance.CallModuleEndpointAsync<EventoJugadorDto>("Tienda", "VistaEvento", null);
                if (response == null) return;
                var active = response.campana != null && response.campana.activo && response.segundosRestantes > 0;
                Campana = response.campana;
                SegundosRestantes = response.segundosRestantes;
                _lastMonotonic = Time.realtimeSinceStartup;
                if (active != _lastActive) EventoCambio?.Invoke(active, Campana);
                _lastActive = active;
                Debug.Log($"[DVSC] evento {(active ? "activo" : "apagado")}: {Campana?.nombre ?? "sin campaña"}, quedan {Contador()}.");
            }
            catch (Exception e) { Debug.LogWarning($"[DVSC] VistaEvento no disponible: {e.GetType().Name}"); }
        }
        public int SegundosRestantesActuales => Math.Max(0, SegundosRestantes - Mathf.FloorToInt(Time.realtimeSinceStartup - _lastMonotonic));
        public string Contador()
        {
            var seconds = SegundosRestantesActuales;
            return $"{seconds / 3600:00}:{seconds % 3600 / 60:00}:{seconds % 60:00}";
        }
        public int PrecioMostrado(string item, int precioBase)
        {
            if (!_lastActive || Campana?.heroesEspeciales == null || Array.IndexOf(Campana.heroesEspeciales, item) < 0) return precioBase;
            return (int)Math.Ceiling(precioBase * (1f - Mathf.Clamp01(Campana.descuentoTienda)));
        }
    }
}
