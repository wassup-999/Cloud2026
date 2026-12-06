using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Unity.Services.Authentication;
using Unity.Services.CloudCode;
using Unity.Services.Core;
using Unity.Services.Leaderboards;
using Unity.Services.Leaderboards.Models;
using UnityEngine;

namespace Cloud2026.Services
{
    public sealed class UGSRankingService : MonoBehaviour
    {
        public const string IdTabla = "trofeos_dvsc";
        private const string NombreAsignadoKey = "cloud2026.ranking.nombreAsignado";

        public async Task ActualizarNombreUnaVezAsync(string nombre = "Ana")
        {
            EnsureReady();
            if (PlayerPrefs.GetInt(NombreAsignadoKey, 0) != 0) return;
            await AuthenticationService.Instance.UpdatePlayerNameAsync(nombre);
            PlayerPrefs.SetInt(NombreAsignadoKey, 1);
            PlayerPrefs.Save();
        }

        public async Task<List<LeaderboardEntry>> TopAsync() 
        {
            EnsureReady();
            var page = await LeaderboardsService.Instance.GetScoresAsync(IdTabla,
                new GetScoresOptions { Offset = 0, Limit = 10 });
            return page.Results ?? new List<LeaderboardEntry>();
        }

        public async Task<LeaderboardEntry> MiPuestoAsync()
        {
            EnsureReady();
            return await LeaderboardsService.Instance.GetPlayerScoreAsync(IdTabla);
        }

        public async Task<List<LeaderboardEntry>> VecinosAsync()
        {
            EnsureReady();
            var result = await LeaderboardsService.Instance.GetPlayerRangeAsync(IdTabla,
                new GetPlayerRangeOptions { RangeLimit = 5 });
            return result.Results ?? new List<LeaderboardEntry>();
        }

        public async Task<ResultadoTemporadaDto> TemporadaAsync()
        {
            EnsureReady();
            return await CloudCodeService.Instance.CallModuleEndpointAsync<ResultadoTemporadaDto>(
                "Tienda", "VistaTemporada", null);
        }

        private static void EnsureReady()
        {
            if (UnityServices.State != ServicesInitializationState.Initialized || !AuthenticationService.Instance.IsSignedIn)
                throw new InvalidOperationException("Inicia sesión antes de consultar el ranking.");
        }
    }

    [Serializable]
    public sealed class ResultadoTemporadaDto
    {
        public int Puesto;
        public double Trofeos;
        public string Nivel;
        public string Premio;
        public string CierreUtc;
        public string TiempoRestante;
        public string HoraServidorUtc;
    }
}
