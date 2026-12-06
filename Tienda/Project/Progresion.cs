using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.Serialization;
using Newtonsoft.Json;
using Unity.Services.CloudCode.Apis;
using Unity.Services.CloudCode.Core;
using Unity.Services.CloudSave.Model;
using Newtonsoft.Json.Linq;

namespace Tienda;

/// <summary>Configuración de progresión leída de una única clave Remote Config.</summary>
public sealed class ConfiguracionProgresion
{
    [JsonProperty("experiencia")] public ConfiguracionExperiencia Experiencia { get; set; } = new();
    [JsonProperty("niveles")] public ConfiguracionNiveles Niveles { get; set; } = new();
    [JsonProperty("botin")] public ConfiguracionBotin Botin { get; set; } = ConfiguracionBotin.PorDefecto();
    [JsonProperty("nodos")] public List<NodoProgresion> Nodos { get; set; } = NodosPorDefecto();

    public static ConfiguracionProgresion PorDefecto() => new();

    private static List<NodoProgresion> NodosPorDefecto() => new()
    {
        new() { Id = "TALENTO_ATAQUE_1", NivelCuentaMinimo = 1, CostoMoneda = "ORO", CostoCantidad = 100 },
        new() { Id = "TALENTO_ATAQUE_2", Requiere = new() { "TALENTO_ATAQUE_1" }, NivelCuentaMinimo = 2, CostoMoneda = "ORO", CostoCantidad = 300 },
        new() { Id = "TALENTO_DEFENSA_1", NivelCuentaMinimo = 1, CostoMoneda = "ORO", CostoCantidad = 200 },
        new() { Id = "MAESTRIA", Requiere = new() { "TALENTO_ATAQUE_2", "TALENTO_DEFENSA_1" }, NivelCuentaMinimo = 5, CostoMoneda = "ORO", CostoCantidad = 500 }
    };
}

public sealed class ConfiguracionExperiencia
{
    [JsonProperty("victoria")] public int Victoria { get; set; } = 50;
    [JsonProperty("derrota")] public int Derrota { get; set; } = 15;
    [JsonProperty("porTurno")] public int PorTurno { get; set; } = 1;
    [JsonProperty("topeTurnos")] public int TopeTurnos { get; set; } = 20;
    [JsonProperty("caidosGanan")] public bool CaidosGanan { get; set; }
}

public sealed class ConfiguracionNiveles
{
    [JsonProperty("maximo")] public int Maximo { get; set; } = 10;
    [JsonProperty("costoBase")] public int CostoBase { get; set; } = 100;
    [JsonProperty("bonoPorNivel")] public decimal BonoPorNivel { get; set; } = 0.05m;
}

public sealed class ConfiguracionBotin
{
    [JsonProperty("tiradas")] public int Tiradas { get; set; } = 1;
    [JsonProperty("premios")] public List<PremioBotin> Premios { get; set; } = new();

    public static ConfiguracionBotin PorDefecto() => new()
    {
        Tiradas = 1,
        Premios = new List<PremioBotin>
        {
            new() { Id = "NADA", Tipo = "objeto", Cantidad = 0, Peso = 40 },
            new() { Id = "CAJA_BASICA", Tipo = "objeto", Cantidad = 1, Peso = 40 },
            new() { Id = "GEMAS", Tipo = "moneda", Cantidad = 10, Peso = 20 }
        }
    };
}

public sealed class PremioBotin
{
    [JsonProperty("id")] public string Id { get; set; } = string.Empty;
    [JsonProperty("tipo")] public string Tipo { get; set; } = "objeto";
    [JsonProperty("cantidad")] public int Cantidad { get; set; }
    [JsonProperty("peso")] public int Peso { get; set; }
}

public sealed class NodoProgresion
{
    [JsonProperty("id")] public string Id { get; set; } = string.Empty;
    [JsonProperty("requiere")] public List<string> Requiere { get; set; } = new();
    [JsonProperty("nivelCuentaMinimo")] public int NivelCuentaMinimo { get; set; } = 1;
    [JsonProperty("costoMoneda")] public string CostoMoneda { get; set; } = "ORO";
    [JsonProperty("costoCantidad")] public int CostoCantidad { get; set; }
}

public sealed class ResultadoSubidaNivel
{
    public int Nivel { get; set; }
    public int Experiencia { get; set; }
    public int Subidos { get; set; }
}

public sealed class HeroeProgresado
{
    [JsonProperty("id")] public string Id { get; set; } = string.Empty;
    [JsonProperty("nivelAntes")] public int NivelAntes { get; set; }
    [JsonProperty("nivel")] public int Nivel { get; set; }
    [JsonProperty("experiencia")] public int Experiencia { get; set; }
    [JsonProperty("experienciaGanada")] public int ExperienciaGanada { get; set; }
    [JsonProperty("subidas")] public int Subidas { get; set; }
}

public sealed class PremioOtorgado
{
    [JsonProperty("id")] public string Id { get; set; } = string.Empty;
    [JsonProperty("tipo")] public string Tipo { get; set; } = string.Empty;
    [JsonProperty("cantidad")] public int Cantidad { get; set; }
}

public static class ReglasProgresion
{
    public static int ExperienciaDelCombate(ConfiguracionExperiencia cfg, bool victoria, int turnos)
    {
        ArgumentNullException.ThrowIfNull(cfg);
        if (turnos < 0) throw new ArgumentOutOfRangeException(nameof(turnos));
        var baseXp = victoria ? cfg.Victoria : cfg.Derrota;
        return checked(Math.Max(0, baseXp) + Math.Max(0, cfg.PorTurno) * Math.Min(turnos, Math.Max(0, cfg.TopeTurnos)));
    }

    public static int CostoParaSubir(ConfiguracionNiveles cfg, int nivel)
    {
        ArgumentNullException.ThrowIfNull(cfg);
        if (nivel < 1) throw new ArgumentOutOfRangeException(nameof(nivel));
        return checked(Math.Max(0, cfg.CostoBase) * nivel * nivel);
    }

    public static ResultadoSubidaNivel Aplicar(ConfiguracionNiveles cfg, int nivel, int experiencia, int ganada)
    {
        ArgumentNullException.ThrowIfNull(cfg);
        if (nivel < 1) throw new ArgumentOutOfRangeException(nameof(nivel));
        var maximo = Math.Max(1, cfg.Maximo);
        var xp = checked(Math.Max(0, experiencia) + Math.Max(0, ganada));
        nivel = Math.Min(nivel, maximo);
        var subidos = 0;
        while (nivel < maximo)
        {
            var costo = CostoParaSubir(cfg, nivel);
            if (costo <= 0 || xp < costo) break;
            xp -= costo;
            nivel++;
            subidos++;
        }
        if (nivel >= maximo) xp = 0;
        return new ResultadoSubidaNivel { Nivel = nivel, Experiencia = xp, Subidos = subidos };
    }

    public static List<PremioOtorgado> TirarBotin(ConfiguracionBotin cfg, int semilla)
    {
        ArgumentNullException.ThrowIfNull(cfg);
        if (cfg.Tiradas < 0) throw new ArgumentOutOfRangeException(nameof(cfg.Tiradas));
        var valid = (cfg.Premios ?? new()).Where(p => p != null && p.Peso > 0 && !string.IsNullOrWhiteSpace(p.Id) &&
            p.Cantidad >= 0 && (p.Tipo == "objeto" || p.Tipo == "moneda")).ToList();
        var total = valid.Sum(p => (long)p.Peso);
        if (total <= 0 || total > int.MaxValue) return new List<PremioOtorgado>();
        var random = new Random(semilla ^ 0x5EED);
        var result = new List<PremioOtorgado>();
        for (var roll = 0; roll < cfg.Tiradas; roll++)
        {
            var point = random.Next((int)total);
            foreach (var prize in valid)
            {
                point -= prize.Peso;
                if (point >= 0) continue;
                if (prize.Cantidad > 0)
                    result.Add(new PremioOtorgado { Id = prize.Id, Tipo = prize.Tipo, Cantidad = prize.Cantidad });
                break;
            }
        }
        return result;
    }

    public static string? ValidarNodo(ConfiguracionProgresion config, string id,
        IReadOnlyCollection<string> desbloqueados, int nivelCuenta)
    {
        var node = config.Nodos?.FirstOrDefault(item => string.Equals(item.Id, id, StringComparison.Ordinal));
        if (node == null) return "El nodo no existe.";
        var missing = (node.Requiere ?? new()).Where(required => !desbloqueados.Contains(required, StringComparer.Ordinal)).ToList();
        if (missing.Count > 0) return "Falta desbloquear antes: " + string.Join(", ", missing) + ".";
        if (nivelCuenta < node.NivelCuentaMinimo) return $"El nodo requiere nivel de cuenta {node.NivelCuentaMinimo}.";
        if (node.CostoCantidad < 0 || string.IsNullOrWhiteSpace(node.CostoMoneda)) return "El nodo tiene un costo inválido.";
        return null;
    }

    public static Combatiente EscalarAtributos(HeroeCombatStats baseStats, int nivel, decimal bonoPorNivel)
    {
        if (nivel < 1) throw new ArgumentOutOfRangeException(nameof(nivel));
        var factor = 1m + Math.Max(0, nivel - 1) * Math.Max(0, bonoPorNivel);
        int Scale(int value) => Math.Max(1, (int)Math.Round(value * factor, MidpointRounding.AwayFromZero));
        return new Combatiente(baseStats.Id, Scale(baseStats.Vida), Scale(baseStats.Ataque),
            Scale(baseStats.Defensa), baseStats.Velocidad);
    }
}

public sealed partial class Combate
{
    [CloudCodeFunction("DesbloquearNodo")]
    public async System.Threading.Tasks.Task<ResultadoNodo> DesbloquearNodo(
        IExecutionContext context, string idNodo)
    {
        var playerId = RequirePlayer(context);
        if (string.IsNullOrWhiteSpace(idNodo) || idNodo.Length > 64)
            return ResultadoNodo.Rechazo("El identificador del nodo falta o no es válido.");
        var config = await LoadProgressionConfig(context);
        var items = await ReadProtected(context, playerId);
        var state = BuildState(items, playerId);
        if (state.Progress.Desbloqueos.Contains(idNodo, StringComparer.Ordinal))
            return ResultadoNodo.ExitoNodo(idNodo, "El nodo ya está desbloqueado.", state.Balance, state.Progress);

        var reason = ReglasProgresion.ValidarNodo(config, idNodo, state.Progress.Desbloqueos, state.Profile.NivelCuenta);
        if (reason != null) return ResultadoNodo.Rechazo(reason, state.Balance, state.Progress);
        var node = config.Nodos.First(item => item.Id == idNodo);
        var currency = state.Balance.Monedas.FirstOrDefault(item => item.Id == node.CostoMoneda);
        if (currency == null || currency.Cantidad < node.CostoCantidad)
            return ResultadoNodo.Rechazo($"Saldo insuficiente: necesitas {node.CostoCantidad} {node.CostoMoneda}.", state.Balance, state.Progress);

        currency.Cantidad -= node.CostoCantidad;
        state.Progress.Desbloqueos.Add(idNodo);
        var writes = new List<SetItemBody>
        {
            new(BalanceKey, JObject.FromObject(state.Balance), LockOf(state, BalanceKey)),
            new(ProgressKey, JObject.FromObject(state.Progress), LockOf(state, ProgressKey))
        };
        try
        {
            await m_Api.CloudSaveData.SetProtectedItemBatchAsync(context, context.ServiceToken,
                context.ProjectId, playerId, new SetItemBatchBody(writes), default);
        }
        catch (Unity.Services.CloudCode.Shared.ApiException exception) when (StatusOf(exception) == System.Net.HttpStatusCode.Conflict)
        {
            return ResultadoNodo.Rechazo("El estado cambió durante el desbloqueo. Vuelve a intentarlo.", state.Balance, state.Progress);
        }
        return ResultadoNodo.ExitoNodo(idNodo, $"Nodo {idNodo} desbloqueado.", state.Balance, state.Progress);
    }

    private async System.Threading.Tasks.Task<ConfiguracionProgresion> LoadProgressionConfig(IExecutionContext context)
    {
        var response = await m_Api.RemoteConfigSettings.AssignSettingsGetAsync(context,
            context.AccessToken, context.ProjectId, context.EnvironmentId, "settings",
            new List<string> { HeroesKey, RivalsKey, ProgressionKey }, null!, default);
        var map = response.Data?.Configs?.Settings;
        if (map == null || !map.TryGetValue(ProgressionKey, out var raw) || raw == null)
            return ConfiguracionProgresion.PorDefecto();
        var config = Deserialize<ConfiguracionProgresion>(raw);
        config.Experiencia ??= new ConfiguracionExperiencia();
        config.Niveles ??= new ConfiguracionNiveles();
        config.Botin ??= ConfiguracionBotin.PorDefecto();
        config.Nodos ??= new ConfiguracionProgresion().Nodos;
        return config;
    }
}

public sealed class PerfilProgresion
{
    [JsonProperty("version")] public int Version { get; set; } = 1;
    [JsonProperty("nivelCuenta")] public int NivelCuenta { get; set; } = 1;
    [JsonProperty("experiencia")] public int Experiencia { get; set; }
}

public sealed class ResultadoNodo
{
    [JsonProperty("exito")] public bool Exito { get; set; }
    [JsonProperty("mensaje")] public string Mensaje { get; set; } = string.Empty;
    [JsonProperty("idNodo")] public string IdNodo { get; set; } = string.Empty;
    [JsonProperty("saldos")] public SaldosJugador Saldos { get; set; } = new();
    [JsonProperty("progreso")] public ProgresoJugador Progreso { get; set; } = new();
    public static ResultadoNodo Rechazo(string message, SaldosJugador? balance = null, ProgresoJugador? progress = null) =>
        new() { Mensaje = message, Saldos = balance ?? new SaldosJugador(), Progreso = progress ?? new ProgresoJugador() };
    public static ResultadoNodo ExitoNodo(string id, string message, SaldosJugador balance, ProgresoJugador progress) =>
        new() { Exito = true, IdNodo = id, Mensaje = message, Saldos = balance, Progreso = progress };
}
