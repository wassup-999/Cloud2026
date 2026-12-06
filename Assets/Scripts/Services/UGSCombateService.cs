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

        public async Task<ResultadoCombate> PelearAsync(List<string> equipo, string idRival)
        {
            if (!IsReady) throw new InvalidOperationException("Inicia sesión antes de resolver un combate.");
            if (equipo == null || equipo.Count is < 1 or > 3)
                throw new ArgumentException("Selecciona entre uno y tres héroes.");
            if (string.IsNullOrWhiteSpace(idRival)) throw new ArgumentException("Selecciona un rival.");

            var arguments = new Dictionary<string, object>
            {
                { "equipo", equipo },
                { "idRival", idRival }
            };
            var result = await CloudCodeSdk.Instance.CallModuleEndpointAsync<ResultadoCombate>(
                ModuleName, "ResolverCombate", arguments);
            return await PresentarAsync(result);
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
