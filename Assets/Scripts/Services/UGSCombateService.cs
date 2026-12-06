using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using Cloud2026.UI;
using Unity.Services.Authentication;
using Unity.Services.CloudCode;
using Unity.Services.Core;
using UnityEngine;
using CloudCodeSdk = Unity.Services.CloudCode.CloudCodeService;

namespace Cloud2026.Services
{
    /// <summary>Invoca el combate server-authoritative y reproduce la secuencia devuelta sin recalcularla.</summary>
    public sealed class UGSCombateService : MonoBehaviour
    {
        private const string ModuleName = "Tienda";
        public event Action<AccionCombate> AccionReproducida;
        public event Action<ResultadoCombate> CombateTerminado;
        public bool EstaReproduciendo { get; private set; }
        public ResultadoCombate UltimoResultado { get; private set; }
        public string UltimoIdOperacion { get; private set; }
        private List<string> _ultimoEquipo;
        private string _ultimoRival;

        public async Task<ResultadoCombate> PelearAsync(List<string> equipo, string idRival, string idOperacion = null)
        {
            if (!IsReady) throw new InvalidOperationException("Inicia sesión antes de resolver un combate.");
            if (equipo == null || equipo.Count is < 1 or > 3)
                throw new ArgumentException("Selecciona entre uno y tres héroes.");
            if (string.IsNullOrWhiteSpace(idRival)) throw new ArgumentException("Selecciona un rival.");

            if (string.IsNullOrWhiteSpace(idOperacion)) idOperacion = Guid.NewGuid().ToString("N");
            _ultimoEquipo = new List<string>(equipo);
            _ultimoRival = idRival;
            UltimoIdOperacion = idOperacion;
            var arguments = new Dictionary<string, object>
            {
                { "equipo", equipo },
                { "idRival", idRival },
                { "idOperacion", idOperacion }
            };
            var result = await CloudCodeSdk.Instance.CallModuleEndpointAsync<ResultadoCombate>(
                ModuleName, "ResolverCombate", arguments);
            if (result != null)
            {
                var hero = result.EquipoPropioInicial != null && result.EquipoPropioInicial.Count > 0
                    ? result.EquipoPropioInicial[0].Id : "";
                Telemetria.Registrar(Eventos.CombateIniciado, new Dictionary<string, object> { ["nivel_rival"] = result.NivelRival });
                var firstKey = "dvsc.analytics.first_battle." + AuthenticationService.Instance.PlayerId;
                if (PlayerPrefs.GetInt(firstKey, 0) == 0)
                {
                    PlayerPrefs.SetInt(firstKey, 1); PlayerPrefs.Save();
                    Telemetria.Registrar(Eventos.PrimerCombateIniciado,
                        new Dictionary<string, object> { ["nivel_rival"] = result.NivelRival });
                }
                Telemetria.RegistrarCombate(result.Resultado == "victoria", hero, result.NivelRival, result.Turnos);
            }
            return await PresentarAsync(result);
        }

        public async Task<ResultadoCombate> ReintentarMismoAsync()
        {
            if (_ultimoEquipo == null || string.IsNullOrWhiteSpace(UltimoIdOperacion))
                throw new InvalidOperationException("Todavía no hay un combate que se pueda reintentar.");
            return await PelearAsync(new List<string>(_ultimoEquipo), _ultimoRival, UltimoIdOperacion);
        }

        public async Task<ResultadoCombate> RepetirAsync()
        {
            if (!IsReady) throw new InvalidOperationException("Inicia sesión antes de repetir un combate.");
            var result = await CloudCodeSdk.Instance.CallModuleEndpointAsync<ResultadoCombate>(
                ModuleName, "RepetirCombate", null);
            return await PresentarAsync(result);
        }

        private async Task<ResultadoCombate> PresentarAsync(ResultadoCombate result)
        {
            if (result == null) throw new InvalidOperationException("Cloud Code devolvió un battle log vacío.");
            UltimoResultado = result;
            var completion = new TaskCompletionSource<bool>();
            StartCoroutine(Reproducir(result, completion));
            await completion.Task;
            CombateTerminado?.Invoke(result);
            return result;
        }

        private IEnumerator Reproducir(ResultadoCombate result, TaskCompletionSource<bool> completion)
        {
            EstaReproduciendo = true;
            foreach (var action in result.BattleLog)
            {
                AccionReproducida?.Invoke(action);
                yield return new WaitForSecondsRealtime(0.6f);
            }
            EstaReproduciendo = false;
            completion.TrySetResult(true);
        }

        private bool IsReady => UnityServices.State == ServicesInitializationState.Initialized &&
                                AuthenticationService.Instance.IsSignedIn;
    }
}
