using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Unity.Services.CloudCode.Apis;
using Unity.Services.CloudCode.Core;
using Unity.Services.CloudCode.Shared;
using Unity.Services.CloudSave.Model;

namespace Tienda;

/// <summary>Resuelve combates con identidad, equipos y estadísticas validados en el servidor.</summary>
public sealed class Combate
{
    private const string HeroesKey = "tabla_heroes";
    private const string RivalsKey = "rivales_npc";
    private const string BalanceKey = "saldos";
    private const string InventoryKey = "inventario";
    private const string ProgressKey = "progreso";
    private const string LastBattleKey = "ultimo_combate";
    private const int MaxRounds = 100;
    private readonly IGameApiClient m_Api;

    public Combate(IGameApiClient api) => m_Api = api;

    [CloudCodeFunction("ResolverCombate")]
    public async Task<ResultadoCombate> ResolverCombate(
        IExecutionContext context, List<string> equipo, string idRival)
    {
        var playerId = RequirePlayer(context);
        ValidateTeamIds(equipo);
        if (string.IsNullOrWhiteSpace(idRival) || idRival.Length > 64)
            throw new ArgumentException("El identificador del rival falta o no es válido.");

        var settings = await LoadSettings(context);
        var npc = settings.Rivales.FirstOrDefault(item => item.Id == idRival);
        DefensaPublica? publicDefense = null;
        Dictionary<string, Item>? rivalProtected = null;
        var rivalName = npc?.Nombre ?? string.Empty;
        var reward = npc?.RecompensaOro ?? Math.Max(0, settings.Pvp.RecompensaOro);
        var rivalTrophies = npc?.Trofeos ?? Math.Max(0, settings.Pvp.Trofeos);

        if (npc == null)
        {
            if (string.Equals(idRival, playerId, StringComparison.Ordinal))
                throw new ArgumentException("No puedes combatir contra tu propia defensa.");
            publicDefense = await ReadPublicDefense(context, idRival);
            if (publicDefense == null)
                throw new ArgumentException($"El jugador '{idRival}' no publicó una defensa.");
            rivalName = string.IsNullOrWhiteSpace(publicDefense.Nombre) ? "Defensa de jugador" : publicDefense.Nombre;
            if (publicDefense.Equipo == null || publicDefense.Equipo.Count == 0)
                return ResultadoCombate.DefensaVacia(idRival, rivalName);
            ValidateTeamIds(publicDefense.Equipo);
            rivalProtected = await ReadProtected(context, idRival);
        }

        var protectedItems = await ReadProtected(context, playerId);
        if (!protectedItems.TryGetValue(InventoryKey, out var inventoryItem))
            throw new InvalidOperationException("No existe inventario protegido; consulta primero la economía.");
        var inventory = Deserialize<InventarioJugador>(inventoryItem.Value);
        var owned = new HashSet<string>(inventory.Heroes ?? new List<string>(), StringComparer.OrdinalIgnoreCase);
        var selected = new List<Combatiente>();
        foreach (var heroId in equipo)
        {
            if (!owned.Contains(heroId))
                throw new ArgumentException($"El jugador no posee el héroe '{heroId}'.");
            var stats = FindHero(settings.Heroes, heroId);
            if (stats == null)
                throw new ArgumentException($"El héroe '{heroId}' no existe en tabla_heroes.");
            selected.Add(new Combatiente(heroId, stats.Vida, stats.Ataque, stats.Defensa, stats.Velocidad));
        }

        var enemy = new List<Combatiente>();
        if (npc != null)
        {
            enemy.Add(new Combatiente(npc.Id, npc.Vida, npc.Ataque, npc.Defensa, npc.Velocidad));
        }
        else
        {
            if (rivalProtected == null || !rivalProtected.TryGetValue(InventoryKey, out var rivalInventoryItem))
                throw new ArgumentException("El rival no tiene inventario protegido; no se puede validar su defensa.");
            var rivalInventory = Deserialize<InventarioJugador>(rivalInventoryItem.Value);
            var rivalOwned = new HashSet<string>(rivalInventory.Heroes ?? new List<string>(), StringComparer.OrdinalIgnoreCase);
            foreach (var heroId in publicDefense!.Equipo)
            {
                if (!rivalOwned.Contains(heroId))
                    throw new ArgumentException($"El rival declara {heroId}, que no está en su inventario.");
                var stats = FindHero(settings.Heroes, heroId);
                if (stats == null)
                    throw new ArgumentException($"El héroe '{heroId}' de la defensa no existe en tabla_heroes.");
                enemy.Add(new Combatiente(heroId, stats.Vida, stats.Ataque, stats.Defensa, stats.Velocidad));
            }
        }
        var seed = Random.Shared.Next(1, int.MaxValue);
        var battle = CombatRules.Simular(selected, enemy, seed, MaxRounds);
        battle.PlayerId = playerId;
        battle.IdRival = idRival;
        battle.NombreRival = rivalName;
        battle.RecompensaOro = battle.Resultado == "victoria" ? reward : 0;
        battle.TrofeosRival = rivalTrophies;
        battle.Repeticion = false;
        battle.FechaUtc = DateTime.UtcNow.ToString("o", System.Globalization.CultureInfo.InvariantCulture);

        var state = BuildState(protectedItems, playerId);
        if (battle.RecompensaOro > 0)
        {
            var gold = state.Balance.Monedas.FirstOrDefault(currency => currency.Id == "ORO");
            if (gold == null)
                throw new InvalidOperationException("El saldo protegido no contiene la moneda ORO.");
            gold.Cantidad = checked(gold.Cantidad + battle.RecompensaOro);
        }
        if (battle.Resultado == "victoria")
        {
            state.Progress.Ganados++;
            state.Progress.Trofeos = checked(state.Progress.Trofeos + battle.TrofeosRival);
        }
        else if (battle.Resultado == "derrota")
        {
            state.Progress.Perdidos++;
            state.Progress.Trofeos = Math.Max(0, state.Progress.Trofeos - battle.TrofeosRival / 2);
        }
        state.LastBattle = new UltimoCombate
        {
            PlayerId = playerId,
            IdRival = idRival,
            NombreRival = rivalName,
            Semilla = seed,
            EquipoPropio = battle.EquipoPropioInicial,
            EquipoRival = battle.EquipoRivalInicial,
            Resultado = battle.Resultado,
            RecompensaOro = battle.RecompensaOro,
            TrofeosRival = battle.TrofeosRival,
            FechaUtc = battle.FechaUtc
        };

        try
        {
            await SaveBattleState(context, playerId, state);
        }
        catch (ApiException exception) when (StatusOf(exception) == HttpStatusCode.Conflict)
        {
            throw new InvalidOperationException("El estado cambió durante el combate. Vuelve a intentarlo.", exception);
        }

        battle.Saldos = state.Balance;
        battle.Progreso = state.Progress;
        return battle;
    }

    [CloudCodeFunction("RepetirCombate")]
    public async Task<ResultadoCombate> RepetirCombate(IExecutionContext context)
    {
        var playerId = RequirePlayer(context);
        var items = await ReadProtected(context, playerId);
        if (!items.TryGetValue(LastBattleKey, out var stored))
            throw new InvalidOperationException("Todavía no hay un combate que se pueda repetir.");
        var snapshot = Deserialize<UltimoCombate>(stored.Value);
        if (snapshot.PlayerId != playerId)
            throw new InvalidOperationException("El combate almacenado no pertenece al jugador autenticado.");

        var result = CombatRules.Simular(snapshot.EquipoPropio, snapshot.EquipoRival, snapshot.Semilla, MaxRounds);
        result.PlayerId = playerId;
        result.IdRival = snapshot.IdRival;
        result.NombreRival = snapshot.NombreRival;
        result.RecompensaOro = snapshot.RecompensaOro;
        result.TrofeosRival = snapshot.TrofeosRival;
        result.FechaUtc = snapshot.FechaUtc;
        result.Repeticion = true;
        result.Saldos = items.TryGetValue(BalanceKey, out var balanceItem)
            ? Deserialize<SaldosJugador>(balanceItem.Value) : new SaldosJugador();
        result.Progreso = items.TryGetValue(ProgressKey, out var progressItem)
            ? Deserialize<ProgresoJugador>(progressItem.Value) : new ProgresoJugador();
        return result;
    }

    private async Task<ConfiguracionCombate> LoadSettings(IExecutionContext context)
    {
        // Las dos tablas se obtienen en una llamada con el token del jugador.
        var response = await m_Api.RemoteConfigSettings.AssignSettingsGetAsync(
            context, context.AccessToken, context.ProjectId, context.EnvironmentId,
            "settings", new List<string> { HeroesKey, RivalsKey }, null!, default);
        var map = response.Data?.Configs?.Settings;
        if (map == null || !map.TryGetValue(HeroesKey, out var heroesRaw) ||
            !map.TryGetValue(RivalsKey, out var rivalsRaw) || heroesRaw == null || rivalsRaw == null)
            throw new InvalidOperationException("Remote Config debe contener tabla_heroes y rivales_npc.");
        var heroes = Deserialize<TablaHeroes>(heroesRaw);
        var rivals = Deserialize<TablaRivales>(rivalsRaw);
        if (heroes.Heroes == null || rivals.Rivales == null)
            throw new InvalidOperationException("Las tablas remotas no contienen sus listas de entidades.");
        return new ConfiguracionCombate(heroes.Heroes, rivals.Rivales, rivals.Pvp ?? new RecompensaPvp());
    }

    private async Task<Dictionary<string, Item>> ReadProtected(IExecutionContext context, string playerId)
    {
        var keys = new List<string> { BalanceKey, InventoryKey, ProgressKey, LastBattleKey };
        var response = await m_Api.CloudSaveData.GetProtectedItemsAsync(
            context, context.ServiceToken, context.ProjectId, playerId, keys, null!, default);
        return (response.Data?.Results ?? new List<Item>()).ToDictionary(item => item.Key, item => item);
    }

    private async Task<DefensaPublica?> ReadPublicDefense(IExecutionContext context, string playerId)
    {
        var response = await m_Api.CloudSaveData.GetPublicItemsAsync(
            context, context.ServiceToken, context.ProjectId, playerId,
            new List<string> { Llaves.Defensa }, null!, default);
        var item = response.Data?.Results?.FirstOrDefault(candidate => candidate.Key == Llaves.Defensa);
        return item == null ? null : Deserialize<DefensaPublica>(item.Value);
    }

    private static EstadoCombate BuildState(Dictionary<string, Item> items, string playerId)
    {
        if (!items.TryGetValue(BalanceKey, out var balance) || !items.TryGetValue(InventoryKey, out _))
            throw new InvalidOperationException("Falta la economía protegida; ejecuta ConsultarEconomia primero.");
        return new EstadoCombate
        {
            Balance = Deserialize<SaldosJugador>(balance.Value),
            Progress = items.TryGetValue(ProgressKey, out var progress)
                ? Deserialize<ProgresoJugador>(progress.Value) : new ProgresoJugador(),
            LastBattle = items.TryGetValue(LastBattleKey, out var last)
                ? Deserialize<UltimoCombate>(last.Value) : new UltimoCombate(),
            Locks = items.ToDictionary(entry => entry.Key, entry => entry.Value.WriteLock),
            PlayerId = playerId
        };
    }

    private async Task SaveBattleState(IExecutionContext context, string playerId, EstadoCombate state)
    {
        var writes = new List<SetItemBody>
        {
            new(BalanceKey, JObject.FromObject(state.Balance), LockOf(state, BalanceKey)),
            new(ProgressKey, JObject.FromObject(state.Progress), LockOf(state, ProgressKey)),
            new(LastBattleKey, JObject.FromObject(state.LastBattle), LockOf(state, LastBattleKey))
        };
        await m_Api.CloudSaveData.SetProtectedItemBatchAsync(
            context, context.ServiceToken, context.ProjectId, playerId, new SetItemBatchBody(writes), default);
    }

    private static string LockOf(EstadoCombate state, string key) =>
        state.Locks.TryGetValue(key, out var value) ? value : null!;

    private static HeroeCombatStats? FindHero(IEnumerable<HeroeCombatStats> heroes, string id)
    {
        var normalized = NormalizeHeroId(id);
        return heroes.FirstOrDefault(hero => NormalizeHeroId(hero.Id) == normalized);
    }

    private static string NormalizeHeroId(string id) =>
        id.StartsWith("HEROE_", StringComparison.OrdinalIgnoreCase) ? id.Substring(6) : id;

    private static void ValidateTeamIds(IReadOnlyCollection<string>? team)
    {
        if (team == null || team.Count is < 1 or > 3)
            throw new ArgumentException("El equipo debe contener entre uno y tres héroes.");
        if (team.Any(string.IsNullOrWhiteSpace) || team.Distinct(StringComparer.OrdinalIgnoreCase).Count() != team.Count)
            throw new ArgumentException("El equipo contiene identificadores vacíos o héroes duplicados.");
    }

    private static string RequirePlayer(IExecutionContext context) =>
        string.IsNullOrWhiteSpace(context.PlayerId)
            ? throw new InvalidOperationException("El combate requiere una sesión autenticada.")
            : context.PlayerId;

    private static HttpStatusCode? StatusOf(ApiException exception) => exception.Response?.StatusCode;

    private static T Deserialize<T>(object value)
    {
        var json = value is string text ? text : JsonConvert.SerializeObject(value);
        return JsonConvert.DeserializeObject<T>(json) ?? throw new InvalidOperationException($"No se pudo leer {typeof(T).Name}.");
    }
}

public static class CombatRules
{
    public static ResultadoCombate Simular(
        IReadOnlyCollection<Combatiente> propio, IReadOnlyCollection<Combatiente> rival, int seed, int maxRounds = 100)
    {
        if (propio == null || propio.Count == 0 || rival == null || rival.Count == 0)
            throw new ArgumentException("Los dos equipos requieren combatientes.");
        if (maxRounds < 1) throw new ArgumentOutOfRangeException(nameof(maxRounds));

        var own = propio.Select(item => item.Copy()).ToList();
        var enemy = rival.Select(item => item.Copy()).ToList();
        var initialOwn = own.Select(item => item.Copy()).ToList();
        var initialEnemy = enemy.Select(item => item.Copy()).ToList();
        var actions = new List<AccionCombate>();
        var random = new Random(seed);
        var round = 0;

        while (own.Any(item => item.Vida > 0) && enemy.Any(item => item.Vida > 0) && round < maxRounds)
        {
            round++;
            var sequence = own.Concat(enemy)
                .Where(item => item.Vida > 0)
                .OrderByDescending(item => item.Velocidad)
                .ToList(); // LINQ OrderByDescending es estable cuando hay empate.
            foreach (var attacker in sequence)
            {
                if (attacker.Vida <= 0) continue;
                var isOwn = own.Contains(attacker);
                var targets = isOwn ? enemy : own;
                var target = targets.FirstOrDefault(item => item.Vida > 0);
                if (target == null) break;
                var damage = Math.Max(1, attacker.Ataque + random.Next(-2, 3) - target.Defensa);
                target.Vida = Math.Max(0, target.Vida - damage);
                actions.Add(new AccionCombate
                {
                    Turno = round,
                    Atacante = attacker.Id,
                    Objetivo = target.Id,
                    EquipoObjetivo = isOwn ? "rival" : "propio",
                    Dano = damage,
                    VidaRestante = target.Vida
                });
                if (!own.Any(item => item.Vida > 0) || !enemy.Any(item => item.Vida > 0)) break;
            }
        }

        var ownAlive = own.Any(item => item.Vida > 0);
        var enemyAlive = enemy.Any(item => item.Vida > 0);
        var outcome = ownAlive && enemyAlive
            ? (own.Sum(item => item.Vida) == enemy.Sum(item => item.Vida) ? "empate" : own.Sum(item => item.Vida) > enemy.Sum(item => item.Vida) ? "victoria" : "derrota")
            : ownAlive ? "victoria" : enemyAlive ? "derrota" : "empate";
        return new ResultadoCombate
        {
            Semilla = seed,
            Turnos = round,
            Resultado = outcome,
            EquipoPropioInicial = initialOwn,
            EquipoRivalInicial = initialEnemy,
            EquipoPropioFinal = own,
            EquipoRivalFinal = enemy,
            BattleLog = actions
        };
    }
}

public sealed class ConfiguracionCombate
{
    [JsonProperty("heroes")] public List<HeroeCombatStats> Heroes { get; set; } = new();
    [JsonProperty("rivales")] public List<RivalNpc> Rivales { get; set; } = new();
    [JsonProperty("pvp")] public RecompensaPvp Pvp { get; set; } = new();
    public ConfiguracionCombate() { }
    public ConfiguracionCombate(List<HeroeCombatStats> heroes, List<RivalNpc> rivals, RecompensaPvp? pvp = null)
    { Heroes = heroes; Rivales = rivals; Pvp = pvp ?? new RecompensaPvp(); }
}

public sealed class TablaHeroes
{
    [JsonProperty("heroes")] public List<HeroeCombatStats> Heroes { get; set; } = new();
}

public class HeroeCombatStats
{
    [JsonProperty("id")] public string Id { get; set; } = string.Empty;
    [JsonProperty("vida")] public int Vida { get; set; }
    [JsonProperty("ataque")] public int Ataque { get; set; }
    [JsonProperty("defensa")] public int Defensa { get; set; }
    [JsonProperty("velocidad")] public int Velocidad { get; set; }
}

public sealed class TablaRivales
{
    [JsonProperty("rivales")] public List<RivalNpc> Rivales { get; set; } = new();
    [JsonProperty("pvp")] public RecompensaPvp Pvp { get; set; } = new();
}

public sealed class RecompensaPvp
{
    [JsonProperty("recompensaOro")] public int RecompensaOro { get; set; } = 200;
    [JsonProperty("trofeos")] public int Trofeos { get; set; } = 10;
}

public sealed class RivalNpc : HeroeCombatStats
{
    [JsonProperty("nombre")] public string Nombre { get; set; } = string.Empty;
    [JsonProperty("recompensaOro")] public int RecompensaOro { get; set; }
    [JsonProperty("trofeos")] public int Trofeos { get; set; }
}

public sealed class Combatiente
{
    [JsonProperty("id")] public string Id { get; set; } = string.Empty;
    [JsonProperty("vida")] public int Vida { get; set; }
    [JsonProperty("ataque")] public int Ataque { get; set; }
    [JsonProperty("defensa")] public int Defensa { get; set; }
    [JsonProperty("velocidad")] public int Velocidad { get; set; }
    public Combatiente() { }
    public Combatiente(string id, int health, int attack, int defense, int speed)
    { Id = id; Vida = health; Ataque = attack; Defensa = defense; Velocidad = speed; }
    public Combatiente Copy() => new(Id, Vida, Ataque, Defensa, Velocidad);
}

public sealed class AccionCombate
{
    [JsonProperty("turno")] public int Turno { get; set; }
    [JsonProperty("atacante")] public string Atacante { get; set; } = string.Empty;
    [JsonProperty("objetivo")] public string Objetivo { get; set; } = string.Empty;
    [JsonProperty("equipoObjetivo")] public string EquipoObjetivo { get; set; } = string.Empty;
    [JsonProperty("dano")] public int Dano { get; set; }
    [JsonProperty("vidaRestante")] public int VidaRestante { get; set; }
}

public sealed class ResultadoCombate
{
    [JsonProperty("exito")] public bool Exito { get; set; } = true;
    [JsonProperty("mensaje")] public string Mensaje { get; set; } = string.Empty;
    [JsonProperty("playerId")] public string PlayerId { get; set; } = string.Empty;
    [JsonProperty("idRival")] public string IdRival { get; set; } = string.Empty;
    [JsonProperty("nombreRival")] public string NombreRival { get; set; } = string.Empty;
    [JsonProperty("semilla")] public int Semilla { get; set; }
    [JsonProperty("turnos")] public int Turnos { get; set; }
    [JsonProperty("resultado")] public string Resultado { get; set; } = string.Empty;
    [JsonProperty("equipoPropioInicial")] public List<Combatiente> EquipoPropioInicial { get; set; } = new();
    [JsonProperty("equipoRivalInicial")] public List<Combatiente> EquipoRivalInicial { get; set; } = new();
    [JsonProperty("equipoPropioFinal")] public List<Combatiente> EquipoPropioFinal { get; set; } = new();
    [JsonProperty("equipoRivalFinal")] public List<Combatiente> EquipoRivalFinal { get; set; } = new();
    [JsonProperty("battleLog")] public List<AccionCombate> BattleLog { get; set; } = new();
    [JsonProperty("recompensaOro")] public int RecompensaOro { get; set; }
    [JsonProperty("trofeosRival")] public int TrofeosRival { get; set; }
    [JsonProperty("fechaUtc")] public string FechaUtc { get; set; } = string.Empty;
    [JsonProperty("repeticion")] public bool Repeticion { get; set; }
    [JsonProperty("saldos")] public SaldosJugador Saldos { get; set; } = new();
    [JsonProperty("progreso")] public ProgresoJugador Progreso { get; set; } = new();

    public static ResultadoCombate DefensaVacia(string playerId, string name) => new()
    {
        Exito = false,
        Mensaje = $"{name} tiene la defensa vacía: no se puede atacar.",
        PlayerId = playerId,
        NombreRival = name
    };
}

public sealed class ProgresoJugador
{
    [JsonProperty("version")] public int Version { get; set; } = 1;
    [JsonProperty("ganados")] public int Ganados { get; set; }
    [JsonProperty("perdidos")] public int Perdidos { get; set; }
    [JsonProperty("trofeos")] public int Trofeos { get; set; }
}

public sealed class UltimoCombate
{
    [JsonProperty("playerId")] public string PlayerId { get; set; } = string.Empty;
    [JsonProperty("idRival")] public string IdRival { get; set; } = string.Empty;
    [JsonProperty("nombreRival")] public string NombreRival { get; set; } = string.Empty;
    [JsonProperty("semilla")] public int Semilla { get; set; }
    [JsonProperty("equipoPropio")] public List<Combatiente> EquipoPropio { get; set; } = new();
    [JsonProperty("equipoRival")] public List<Combatiente> EquipoRival { get; set; } = new();
    [JsonProperty("resultado")] public string Resultado { get; set; } = string.Empty;
    [JsonProperty("recompensaOro")] public int RecompensaOro { get; set; }
    [JsonProperty("trofeosRival")] public int TrofeosRival { get; set; }
    [JsonProperty("fechaUtc")] public string FechaUtc { get; set; } = string.Empty;
}

internal sealed class EstadoCombate
{
    public string PlayerId { get; set; } = string.Empty;
    public SaldosJugador Balance { get; set; } = new();
    public ProgresoJugador Progress { get; set; } = new();
    public UltimoCombate LastBattle { get; set; } = new();
    public Dictionary<string, string> Locks { get; set; } = new();
}
