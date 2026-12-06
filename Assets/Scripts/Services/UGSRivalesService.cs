using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using CloudCodeSdk = Unity.Services.CloudCode.CloudCodeService;
using CloudSaveSdk = Unity.Services.CloudSave.CloudSaveService;
using Unity.Services.Authentication;
using Unity.Services.CloudSave.Models.Data.Player;
using Unity.Services.Core;
using UnityEngine;
using UnityEngine.Networking;
using PlayerSaveOptions = Unity.Services.CloudSave.Models.Data.Player.SaveOptions;
using PlayerLoadOptions = Unity.Services.CloudSave.Models.Data.Player.LoadOptions;

namespace Cloud2026.Services
{
    /// <summary>Publica perfiles de defensa y llama al matchmaking autoritativo de Cloud Code.</summary>
    public sealed class UGSRivalesService : MonoBehaviour
    {
        private const string ModuleName = "Tienda";
        private const string DefenseKey = "defensa";
        private const string LevelKey = "nivel";

        public string CurrentPlayerId => AuthenticationService.Instance.IsSignedIn
            ? AuthenticationService.Instance.PlayerId : string.Empty;

        public async Task PublicarDefensaAsync(string name, List<string> team, int level, int trophies = 0)
        {
            RequireSignedIn();
            if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Escribe un nombre de defensa.");
            if (team == null || team.Count > 3 || team.Any(string.IsNullOrWhiteSpace) ||
                team.Distinct(StringComparer.OrdinalIgnoreCase).Count() != team.Count)
                throw new ArgumentException("La defensa admite hasta tres héroes distintos.");
            if (level < 1) throw new ArgumentOutOfRangeException(nameof(level), "El nivel debe ser positivo.");
            var economy = FindFirstObjectByType<UGSEconomiaService>();
            if (team.Count > 0 && economy != null &&
                team.Any(heroId => !economy.Inventario.heroes.Contains(heroId, StringComparer.OrdinalIgnoreCase)))
                throw new ArgumentException("La defensa solo puede declarar héroes de tu inventario.");

            var defense = new DefensaPublica
            {
                nombre = name.Trim(),
                nivelCuenta = level,
                trofeos = Math.Max(0, trophies),
                equipo = new List<string>(team),
                actualizadaUtc = DateTime.UtcNow.ToString("o", System.Globalization.CultureInfo.InvariantCulture)
            };
            var data = new Dictionary<string, object>
            {
                { DefenseKey, defense },
                { LevelKey, level }
            };
            await CloudSaveSdk.Instance.Data.Player.SaveAsync(
                data, new PlayerSaveOptions(new PublicWriteAccessClassOptions()));
            Debug.Log($"[Rivales] Defensa pública publicada para {CurrentPlayerId}: nivel {level}, {team.Count} héroes.");
        }

        public async Task<DefensaPublica> LeerDefensaDeAsync(string playerId)
        {
            RequireSignedIn();
            if (string.IsNullOrWhiteSpace(playerId)) throw new ArgumentException("Indica un PlayerId.");
            var items = await CloudSaveSdk.Instance.Data.Player.LoadAsync(
                new HashSet<string> { DefenseKey },
                new PlayerLoadOptions(new PublicReadAccessClassOptions(playerId)));
            if (!items.TryGetValue(DefenseKey, out var value)) return null;
            return value.Value.GetAs<DefensaPublica>();
        }

        public async Task<ResultadoBusquedaRival> BuscarRivalAsync()
        {
            RequireSignedIn();
            return await CloudCodeSdk.Instance.CallModuleEndpointAsync<ResultadoBusquedaRival>(
                ModuleName, "BuscarRival", null);
        }

        public async Task<ResultadoCombate> AtacarAsync(List<string> team, string rivalPlayerId)
        {
            RequireSignedIn();
            if (team == null || team.Count is < 1 or > 3) throw new ArgumentException("Elige de uno a tres héroes.");
            var arguments = new Dictionary<string, object> { { "equipo", team }, { "idRival", rivalPlayerId } };
            return await CloudCodeSdk.Instance.CallModuleEndpointAsync<ResultadoCombate>(
                ModuleName, "ResolverCombate", arguments);
        }

        /// <summary>Permite probar el límite de escritura pública del token de jugador contra otro ID.</summary>
        public async Task<string> ProbarEscrituraAjenaAsync(string targetPlayerId)
        {
            RequireSignedIn();
            if (string.IsNullOrWhiteSpace(targetPlayerId)) throw new ArgumentException("Indica el PlayerId de otra cuenta.");
            var projectId = Application.cloudProjectId;
            if (string.IsNullOrWhiteSpace(projectId)) throw new InvalidOperationException("Unity no tiene un Cloud Project configurado.");
            var url = $"https://cloud-save.services.api.unity.com/v1/data/projects/{projectId}/players/{targetPlayerId}/public/items";
            var body = JsonUtility.ToJson(new RawItemProbe { key = DefenseKey, value = new ProbeValue { probe = true } });
            using var request = new UnityWebRequest(url, UnityWebRequest.kHttpVerbPOST)
            {
                uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(body)),
                downloadHandler = new DownloadHandlerBuffer()
            };
            request.SetRequestHeader("Authorization", "Bearer " + AuthenticationService.Instance.AccessToken);
            request.SetRequestHeader("Content-Type", "application/json");
            request.SetRequestHeader("Accept", "application/json");
            await request.SendWebRequest();
            var response = request.downloadHandler?.text ?? string.Empty;
            Debug.Log($"[Rivales] Intento de escritura en datos ajenos: HTTP {(long)request.responseCode}. {response}");
            return $"HTTP {(long)request.responseCode}: {response}";
        }

        public async Task<string> CambiarPerfilAnonimoAsync(string profileName)
        {
            if (string.IsNullOrWhiteSpace(profileName)) throw new ArgumentException("El perfil debe tener nombre.");
            if (UnityServices.State != ServicesInitializationState.Initialized)
                await UnityServices.InitializeAsync();
            if (AuthenticationService.Instance.IsSignedIn)
                AuthenticationService.Instance.SignOut();
            AuthenticationService.Instance.SwitchProfile(profileName.Trim());
            await AuthenticationService.Instance.SignInAnonymouslyAsync();
            Debug.Log($"[Rivales] Perfil '{profileName}' autenticado como {AuthenticationService.Instance.PlayerId}.");
            return AuthenticationService.Instance.PlayerId;
        }

        private static void RequireSignedIn()
        {
            if (UnityServices.State != ServicesInitializationState.Initialized ||
                !AuthenticationService.Instance.IsSignedIn)
                throw new InvalidOperationException("Inicia sesión antes de usar Rivales.");
        }

        [Serializable] private sealed class RawItemProbe { public string key; public ProbeValue value; }
        [Serializable] private sealed class ProbeValue { public bool probe; }
    }
}
