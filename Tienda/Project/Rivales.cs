using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Unity.Services.CloudCode.Apis;
using Unity.Services.CloudCode.Core;
using Unity.Services.CloudSave.Model;

namespace Tienda;

/// <summary>Busca defensas públicas por índice de nivel y devuelve el costo de búsqueda.</summary>
public sealed class Rivales
{
    private const string LevelKey = Llaves.Nivel;
    private const string DefenseKey = Llaves.Defensa;
    private readonly IGameApiClient m_Api;

    public Rivales(IGameApiClient api) => m_Api = api;

    [CloudCodeFunction("BuscarRival")]
    public async Task<ResultadoBusquedaRival> BuscarRival(IExecutionContext context)
    {
        var playerId = string.IsNullOrWhiteSpace(context.PlayerId)
            ? throw new InvalidOperationException("La búsqueda requiere una sesión autenticada.")
            : context.PlayerId;

        var ownData = await m_Api.CloudSaveData.GetPublicItemsAsync(
            context, context.ServiceToken, context.ProjectId, playerId,
            new List<string> { LevelKey, DefenseKey }, null!, default);
        var ownItems = ownData.Data?.Results ?? new List<Item>();
        var ownLevelItem = ownItems.FirstOrDefault(item => item.Key == LevelKey);
        var ownDefenseItem = ownItems.FirstOrDefault(item => item.Key == DefenseKey);
        if (ownLevelItem == null || ownDefenseItem == null)
            return ResultadoBusquedaRival.SinRivales("Publica tu nivel y defensa antes de buscar.");

        var level = Convert.ToInt32(ownLevelItem.Value, System.Globalization.CultureInfo.InvariantCulture);
        if (level < 1 || level > int.MaxValue - 10)
            return ResultadoBusquedaRival.SinRivales("El nivel publicado no es válido.");

        // La lectura de las llaves públicas del solicitante también es una llamada de servicio.
        var queries = 1;
        var reads = 0;
        List<RivalEncontrado> found = new();
        var finalMin = level;
        var finalMax = level;
        foreach (var band in CrearFranjas(level))
        {
            finalMin = band.Minimum;
            finalMax = band.Maximum;
            var query = new QueryIndexBody(
                new List<FieldFilter>
                {
                    new(LevelKey, finalMin, FieldFilter.OpEnum.GE, true),
                    new(LevelKey, finalMax, FieldFilter.OpEnum.LE, true)
                },
                new List<string> { DefenseKey, LevelKey }, 0, 50);
            var response = await m_Api.CloudSaveData.QueryPublicPlayerDataAsync(
                context, context.ServiceToken, context.ProjectId, query, default);
            queries++;

            var rows = response.Data?.Results;
            reads += rows?.Count ?? 0;
            found = new List<RivalEncontrado>();
            if (rows != null)
            {
                foreach (var row in rows)
                {
                    var candidateId = row.Id.GetString();
                    if (string.Equals(candidateId, playerId, StringComparison.Ordinal)) continue;
                    var defenseItem = row.Data?.FirstOrDefault(item => item.Key == DefenseKey);
                    var levelItem = row.Data?.FirstOrDefault(item => item.Key == LevelKey);
                    if (defenseItem == null || levelItem == null) continue;
                    found.Add(new RivalEncontrado
                    {
                        PlayerId = candidateId,
                        Nivel = Convert.ToInt32(levelItem.Value, System.Globalization.CultureInfo.InvariantCulture),
                        Defensa = Deserialize<DefensaPublica>(defenseItem.Value)
                    });
                }
            }
            if (found.Count >= 2) break;
        }

        return new ResultadoBusquedaRival
        {
            Hubo = found.Count > 0,
            Mensaje = found.Count > 0
                ? $"Se encontraron {found.Count} rivales entre los niveles {finalMin} y {finalMax}."
                : $"No hay rivales entre los niveles {finalMin} y {finalMax}.",
            NivelSolicitante = level,
            NivelMinimo = finalMin,
            NivelMaximo = finalMax,
            Candidatos = found,
            Consultas = queries,
            LecturasConsumidas = reads
        };
    }

    public static IEnumerable<(int Minimum, int Maximum)> CrearFranjas(int level)
    {
        for (var range = 2; range <= 10; range += 2)
            yield return (Math.Max(1, level - range), checked(level + range));
    }

    private static T Deserialize<T>(object value)
    {
        var json = value is string text ? text : JsonConvert.SerializeObject(value);
        return JsonConvert.DeserializeObject<T>(json) ?? throw new InvalidOperationException($"No se pudo leer {typeof(T).Name}.");
    }
}

public static class Llaves
{
    public const string Defensa = "defensa";
    public const string Nivel = "nivel";
}

public sealed class DefensaPublica
{
    [JsonProperty("nombre")] public string Nombre { get; set; } = string.Empty;
    [JsonProperty("nivelCuenta")] public int NivelCuenta { get; set; }
    [JsonProperty("trofeos")] public int Trofeos { get; set; }
    [JsonProperty("equipo")] public List<string> Equipo { get; set; } = new();
    [JsonProperty("actualizadaUtc")] public string ActualizadaUtc { get; set; } = string.Empty;
}

public sealed class RivalEncontrado
{
    [JsonProperty("playerId")] public string PlayerId { get; set; } = string.Empty;
    [JsonProperty("nivel")] public int Nivel { get; set; }
    [JsonProperty("defensa")] public DefensaPublica Defensa { get; set; } = new();
}

public sealed class ResultadoBusquedaRival
{
    [JsonProperty("hubo")] public bool Hubo { get; set; }
    [JsonProperty("mensaje")] public string Mensaje { get; set; } = string.Empty;
    [JsonProperty("nivelSolicitante")] public int NivelSolicitante { get; set; }
    [JsonProperty("nivelMinimo")] public int NivelMinimo { get; set; }
    [JsonProperty("nivelMaximo")] public int NivelMaximo { get; set; }
    [JsonProperty("candidatos")] public List<RivalEncontrado> Candidatos { get; set; } = new();
    [JsonProperty("consultas")] public int Consultas { get; set; }
    [JsonProperty("lecturasConsumidas")] public int LecturasConsumidas { get; set; }

    public static ResultadoBusquedaRival SinRivales(string message) => new() { Mensaje = message };
}
