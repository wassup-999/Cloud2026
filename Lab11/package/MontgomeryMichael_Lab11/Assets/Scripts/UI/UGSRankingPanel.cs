using System;
using System.Linq;
using System.Text;
using Cloud2026.Services;
using TMPro;
using Unity.Services.Leaderboards.Models;
using UnityEngine;
using UnityEngine.UI;

namespace Cloud2026.UI
{
    public sealed class UGSRankingPanel : MonoBehaviour
    {
        [SerializeField] private UGSRankingService rankingService;
        [SerializeField] private TMP_Text statusText;
        [SerializeField] private TMP_Text entriesText;
        [SerializeField] private Button refreshButton;
        [SerializeField] private GameObject mainMenuRoot;

        private void OnEnable()
        {
            if (rankingService == null) rankingService = FindFirstObjectByType<UGSRankingService>();
            Refrescar();
        }

        public async void Refrescar()
        {
            if (rankingService == null) { SetStatus("Falta UGSRankingService."); return; }
            if (refreshButton != null) refreshButton.interactable = false;
            SetStatus("Consultando Leaderboards con la sesión autenticada…");
            try
            {
                await rankingService.ActualizarNombreUnaVezAsync();
                var top = await rankingService.TopAsync();
                var sb = new StringBuilder("TOP 10\n");
                foreach (var row in top) sb.AppendLine($"{row.Rank + 1,2}. {Name(row)} — {row.Score:0} trofeos ({row.Tier})");
                try
                {
                    var mine = await rankingService.MiPuestoAsync();
                    sb.AppendLine($"\nMI PUESTO: {mine.Rank + 1} · {mine.Score:0} trofeos");
                    var neighbors = await rankingService.VecinosAsync();
                    sb.AppendLine("VECINOS ±5");
                    foreach (var row in neighbors) sb.AppendLine($"{row.Rank + 1,2}. {Name(row)} — {row.Score:0}");
                }
                catch (Exception) { sb.AppendLine("\nMI PUESTO: sin clasificar todavía."); }

                var season = await rankingService.TemporadaAsync();
                sb.AppendLine($"\nTEMPORADA: puesto {(season.Puesto > 0 ? season.Puesto.ToString() : "sin clasificar")} · {season.Nivel} · {season.Premio}");
                sb.AppendLine($"Cierre UTC: {season.CierreUtc} · faltan {season.TiempoRestante}");
                if (entriesText != null) entriesText.text = sb.ToString();
                SetStatus($"Ranking actualizado · {top.Count} entradas · hora de servidor {season.HoraServidorUtc}");
            }
            catch (Exception exception)
            {
                SetStatus("No se pudo consultar el ranking: " + exception.Message);
                if (entriesText != null) entriesText.text = "Comprueba que la tabla trofeos_dvsc esté desplegada y que exista una puntuación.";
            }
            finally { if (refreshButton != null) refreshButton.interactable = true; }
        }

        public void Volver()
        {
            gameObject.SetActive(false);
            if (mainMenuRoot != null) mainMenuRoot.SetActive(true);
        }

        private void SetStatus(string value) { if (statusText != null) statusText.text = value; }
        private static string Name(LeaderboardEntry row) => string.IsNullOrWhiteSpace(row.PlayerName) ? row.PlayerId : row.PlayerName;
    }
}
