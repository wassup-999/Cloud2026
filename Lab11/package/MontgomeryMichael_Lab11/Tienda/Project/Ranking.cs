using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Unity.Services.CloudCode.Core;
using Unity.Services.Leaderboards.Model;

namespace Tienda;

/// <summary>Reglas deterministas del ranking; no permite que los trofeos sean negativos.</summary>
public static class ReglasRanking
{
    public static int CambioDeTrofeos(int actuales, bool victoria, int trofeosDelRival)
    {
        actuales = Math.Max(0, actuales);
        trofeosDelRival = Math.Max(0, trofeosDelRival);
        return victoria ? checked(actuales + trofeosDelRival)
            : Math.Max(0, actuales - trofeosDelRival / 2);
    }
}

public sealed partial class Combate
{
    private const string LeaderboardId = "trofeos_dvsc";

    private async Task<int> PublicarTrofeosAsync(IExecutionContext context, string playerId, int total)
    {
        try
        {
            var result = await m_Api.Leaderboards.AddLeaderboardPlayerScoreAsync(context,
                context.ServiceToken, Guid.Parse(context.ProjectId), LeaderboardId, playerId,
                new AddLeaderboardScore(Math.Max(0, total)));
            return result.Data?.Rank is int rank ? rank + 1 : 0;
        }
        catch (Exception)
        {
            // El combate ya se guardó. El siguiente combate volverá a sincronizar el total.
            return 0;
        }
    }

    [CloudCodeFunction("VistaTemporada")]
    public async Task<ResultadoTemporada> VistaTemporada(IExecutionContext context)
    {
        var playerId = context.PlayerId;
        if (string.IsNullOrWhiteSpace(playerId)) throw new InvalidOperationException("Inicia sesión para consultar la temporada.");

        DateTime? nextReset = null;
        try
        {
            var versions = await m_Api.Leaderboards.GetLeaderboardVersionsAsync(context,
                context.AccessToken, Guid.Parse(context.ProjectId), LeaderboardId);
            nextReset = versions.Data?.NextReset;
        }
        catch { /* La tabla sin archivo puede no devolver versions en algunas regiones. */ }

        int rank = 0;
        double score = 0;
        string tier = "Sin clasificar";
        try
        {
            var entry = await m_Api.Leaderboards.GetLeaderboardPlayerScoreAsync(context,
                context.AccessToken, Guid.Parse(context.ProjectId), LeaderboardId, playerId);
            rank = entry.Data.Rank + 1;
            score = entry.Data.Score;
            tier = string.IsNullOrWhiteSpace(entry.Data.Tier) ? "Sin nivel" : entry.Data.Tier;
        }
        catch { /* 404 representa que aún no hay puntaje. */ }

        var reward = "Sin premio asignado";
        try
        {
            var configResponse = await m_Api.RemoteConfigSettings.AssignSettingsGetAsync(context,
                context.AccessToken, context.ProjectId, context.EnvironmentId, "settings",
                new List<string> { "temporada" }, null!, default);
            var settings = configResponse.Data?.Configs?.Settings;
            if (settings != null && settings.TryGetValue("temporada", out var raw) && raw != null)
            {
                var json = raw is string text ? JObject.Parse(text) : JObject.FromObject(raw);
                reward = json["premios"]?[tier]?.Value<string>() ?? reward;
            }
        }
        catch { /* Si falta la clave, se informa sin premio configurado; no se entrega nada. */ }
        var now = DateTime.UtcNow;
        return new ResultadoTemporada
        {
            Puesto = rank, Trofeos = score, Nivel = tier, Premio = reward,
            CierreUtc = nextReset?.ToString("o") ?? "No disponible",
            TiempoRestante = nextReset.HasValue ? (nextReset.Value - now).ToString("d' días 'h' h 'm' min") : "No disponible",
            HoraServidorUtc = now.ToString("o")
        };
    }
}

public sealed class ResultadoTemporada
{
    public int Puesto { get; set; }
    public double Trofeos { get; set; }
    public string Nivel { get; set; } = "";
    public string Premio { get; set; } = "";
    public string CierreUtc { get; set; } = "";
    public string TiempoRestante { get; set; } = "";
    public string HoraServidorUtc { get; set; } = "";
}
