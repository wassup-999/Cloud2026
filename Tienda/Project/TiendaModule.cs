using System;
using System.Collections.Generic;
using System.Globalization;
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

/// <summary>Endpoints de la tienda. El cliente sólo solicita operaciones; el servidor decide y escribe.</summary>
public sealed class TiendaModule
{
    private const string CatalogKey = "catalogo_economia";
    private const string EventKey = "campana_evento";
    private const string BalanceKey = "saldos";
    private const string InventoryKey = "inventario";
    private const string OperationsKey = "operaciones";
    private const int MaxOperations = 20;

    private readonly IGameApiClient m_Api;

    public TiendaModule(IGameApiClient api) => m_Api = api;

    [CloudCodeFunction("HoraDelServidor")]
    public ServerTimeResponse HoraDelServidor(IExecutionContext context) => new()
    {
        ServerTimeUtc = DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture),
        Environment = context.EnvironmentName,
        PlayerId = context.PlayerId ?? string.Empty
    };

    [CloudCodeFunction("ConsultarEconomia")]
    public async Task<ResultadoEconomia> ConsultarEconomia(IExecutionContext context)
    {
        var playerId = RequirePlayer(context);
        var catalog = await LoadCatalog(context);
        var state = await LoadOrInitialize(context, playerId, catalog);
        return BuildEconomyResult(playerId, state.Balance, state.Inventory);
    }

    [CloudCodeFunction("ComprarHeroe")]
    public async Task<ResultadoCompra> ComprarHeroe(
        IExecutionContext context, string idCompra, string idOperacion)
    {
        var playerId = RequirePlayer(context);
        RequireIdentifier(idCompra, nameof(idCompra));
        RequireIdentifier(idOperacion, nameof(idOperacion));

        var catalog = await LoadCatalog(context);
        var purchase = catalog.Compras.FirstOrDefault(entry => entry.Id == idCompra);
        if (purchase == null)
            return ResultadoCompra.Rechazo(playerId, idCompra, "La compra no existe en el catálogo.");
        if (purchase.CuestaCantidad < 0 || string.IsNullOrWhiteSpace(purchase.CuestaMoneda) ||
            string.IsNullOrWhiteSpace(purchase.EntregaItem))
            return ResultadoCompra.Rechazo(playerId, idCompra, "La compra tiene datos inválidos en el catálogo.");

        var activeEvent = catalog.Evento?.EstaVigente(DateTime.UtcNow) == true ? catalog.Evento : null;
        var price = ReglasEvento.PrecioConDescuento(purchase.CuestaCantidad, purchase.EntregaItem, activeEvent, DateTime.UtcNow);

        var state = await LoadOrInitialize(context, playerId, catalog);

        // El id se busca antes de validar el saldo: un reintento devuelve el resultado original.
        var previous = state.Operations.FirstOrDefault(operation => operation.IdOperacion == idOperacion);
        if (previous != null)
        {
            if (previous.ResultadoCombate != null)
                return ResultadoCompra.Rechazo(playerId, idCompra, "El idOperacion ya pertenece a un combate.");
            return previous.Resultado?.AsRepeated() ?? ResultadoCompra.Rechazo(playerId, idCompra,
                "Esta idOperacion ya fue registrada por otra operación.");
        }

        var balance = state.Balance.Monedas.FirstOrDefault(currency => currency.Id == purchase.CuestaMoneda);
        var currentAmount = balance?.Cantidad ?? 0;
        if (currentAmount < price)
            return ResultadoCompra.Rechazo(playerId, idCompra,
                $"Saldo insuficiente: tienes {currentAmount} {purchase.CuestaMoneda} y necesitas {price}.", price - currentAmount);

        if (balance == null)
            return ResultadoCompra.Rechazo(playerId, idCompra, "El catálogo de la compra está incompleto.");

        // Modificar copias en memoria; las tres llaves se confirman en una sola petición.
        balance.Cantidad -= price;
        if (purchase.EntregaItem.StartsWith("HEROE_", StringComparison.Ordinal))
        {
            state.Inventory.Heroes.Add(purchase.EntregaItem);
            state.Inventory.NivelesHeroes.TryAdd(purchase.EntregaItem, 1);
            state.Inventory.ExperienciaHeroes.TryAdd(purchase.EntregaItem, 0);
        }
        else
            state.Inventory.Objetos.Add(purchase.EntregaItem);

        var result = new ResultadoCompra
        {
            Exito = true,
            Repetida = false,
            Conflicto = false,
            Mensaje = $"Compra confirmada: {purchase.EntregaItem}.",
            PlayerId = playerId,
            IdCompra = idCompra,
            Heroe = purchase.EntregaItem,
            Moneda = purchase.CuestaMoneda,
            Precio = price,
            Saldo = balance.Cantidad
        };
        state.Operations.Add(new OperacionRegistrada { IdOperacion = idOperacion, Resultado = result });
        if (state.Operations.Count > MaxOperations)
            state.Operations.RemoveRange(0, state.Operations.Count - MaxOperations);

        try
        {
            await SaveState(context, playerId, state);
            return result;
        }
        catch (ApiException exception) when (StatusOf(exception) == HttpStatusCode.Conflict)
        {
            return ResultadoCompra.ConflictoDeEscritura(playerId, idCompra,
                "El estado cambió durante la compra. Reintenta con el mismo idOperacion.");
        }
    }

    private async Task<CatalogoEconomia> LoadCatalog(IExecutionContext context)
    {
        // Remote Config es un servicio de jugador: se consulta con el token del jugador.
        var response = await m_Api.RemoteConfigSettings.AssignSettingsGetAsync(
            context, context.AccessToken, context.ProjectId, context.EnvironmentId,
            "settings", new List<string> { CatalogKey, EventKey }, null!, default);

        if (response.Data?.Configs?.Settings == null ||
            !response.Data.Configs.Settings.TryGetValue(CatalogKey, out var raw) || raw == null)
            throw new InvalidOperationException($"Remote Config no contiene '{CatalogKey}'.");

        var json = raw is string text ? text : JsonConvert.SerializeObject(raw);
        var catalog = JsonConvert.DeserializeObject<CatalogoEconomia>(json);
        if (catalog?.Compras == null || catalog.Monedas == null)
            throw new InvalidOperationException("El catálogo de economía no tiene compras y monedas válidas.");
        if (response.Data.Configs.Settings.TryGetValue(EventKey, out var eventRaw) && eventRaw != null)
        {
            var eventJson = eventRaw is string eventText ? eventText : JsonConvert.SerializeObject(eventRaw);
            catalog.Evento = JsonConvert.DeserializeObject<ConfiguracionEvento>(eventJson) ?? new ConfiguracionEvento();
        }
        return catalog;
    }

    private async Task<EconomiaPersistida> LoadOrInitialize(
        IExecutionContext context, string playerId, CatalogoEconomia catalog)
    {
        var protectedItems = await ReadItems(context, context.ServiceToken, playerId, protectedData: true);
        var hasCompleteProtectedState = protectedItems.ContainsKey(BalanceKey) &&
                                        protectedItems.ContainsKey(InventoryKey) &&
                                        protectedItems.ContainsKey(OperationsKey);
        var protectedState = hasCompleteProtectedState ? ToState(protectedItems) : null;
        if (protectedState != null && IsInitialized(protectedState))
            return protectedState;

        // Migración única de la economía legada de S06, almacenada en Default.
        // Si no existe, el saldo de inicio se toma del catálogo servido por Remote Config.
        var legacyItems = await ReadItems(context, context.AccessToken, playerId, protectedData: false);
        var state = new EconomiaPersistida
        {
            Balance = protectedState?.Balance.Monedas.Count > 0
                ? protectedState.Balance
                : legacyItems.TryGetValue(BalanceKey, out var legacyBalance)
                    ? Deserialize<SaldosJugador>(legacyBalance.Value)
                    : InitialBalance(catalog),
            Inventory = protectedState != null && (protectedState.Inventory.Heroes.Count > 0 ||
                                                   protectedState.Inventory.Objetos.Count > 0 ||
                                                   protectedState.Operations.Count > 0)
                ? protectedState.Inventory
                : legacyItems.TryGetValue(InventoryKey, out var legacyInventory)
                    ? Deserialize<InventarioJugador>(legacyInventory.Value)
                    : new InventarioJugador(),
            Operations = protectedState?.Operations ?? new List<OperacionRegistrada>(),
            Locks = protectedItems.ToDictionary(pair => pair.Key, pair => pair.Value.WriteLock)
        };

        state.Balance ??= InitialBalance(catalog);
        state.Inventory ??= new InventarioJugador();
        state.Operations ??= new List<OperacionRegistrada>();
        await SaveState(context, playerId, state);

        // Recuperar write locks resultantes antes de una compra posterior.
        var saved = await ReadItems(context, context.ServiceToken, playerId, protectedData: true);
        return ToState(saved);
    }

    private static bool IsInitialized(EconomiaPersistida state) =>
        state.Balance.Monedas.Count > 0 || state.Inventory.Heroes.Count > 0 ||
        state.Inventory.Objetos.Count > 0 || state.Operations.Count > 0;

    private async Task<Dictionary<string, Item>> ReadItems(
        IExecutionContext context, string token, string playerId, bool protectedData)
    {
        var keys = new List<string> { BalanceKey, InventoryKey, OperationsKey };
        var response = protectedData
            ? await m_Api.CloudSaveData.GetProtectedItemsAsync(context, token, context.ProjectId, playerId, keys, null!, default)
            : await m_Api.CloudSaveData.GetItemsAsync(context, token, context.ProjectId, playerId, keys, null!, default);
        return (response.Data?.Results ?? new List<Item>()).ToDictionary(item => item.Key, item => item);
    }

    private async Task SaveState(IExecutionContext context, string playerId, EconomiaPersistida state)
    {
        var writes = new List<SetItemBody>
        {
            new(BalanceKey, JObject.FromObject(state.Balance), GetLock(state, BalanceKey)),
            new(InventoryKey, JObject.FromObject(state.Inventory), GetLock(state, InventoryKey)),
            new(OperationsKey, JArray.FromObject(state.Operations), GetLock(state, OperationsKey))
        };
        await m_Api.CloudSaveData.SetProtectedItemBatchAsync(
            context, context.ServiceToken, context.ProjectId, playerId,
            new SetItemBatchBody(writes), default);
    }

    private static string GetLock(EconomiaPersistida state, string key) =>
        state.Locks.TryGetValue(key, out var writeLock) ? writeLock : null!;

    private static EconomiaPersistida ToState(Dictionary<string, Item> items)
    {
        var state = new EconomiaPersistida
        {
            Balance = items.TryGetValue(BalanceKey, out var balance) ? Deserialize<SaldosJugador>(balance.Value) : new SaldosJugador(),
            Inventory = items.TryGetValue(InventoryKey, out var inventory) ? Deserialize<InventarioJugador>(inventory.Value) : new InventarioJugador(),
            Operations = items.TryGetValue(OperationsKey, out var operations) ? Deserialize<List<OperacionRegistrada>>(operations.Value) : new List<OperacionRegistrada>(),
            Locks = items.ToDictionary(pair => pair.Key, pair => pair.Value.WriteLock)
        };
        state.Inventory.NivelesHeroes ??= new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        state.Inventory.ExperienciaHeroes ??= new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        state.Inventory.Heroes ??= new List<string>();
        state.Inventory.Objetos ??= new List<string>();
        foreach (var hero in state.Inventory.Heroes)
        {
            state.Inventory.NivelesHeroes.TryAdd(hero, 1);
            state.Inventory.ExperienciaHeroes.TryAdd(hero, 0);
        }
        return state;
    }

    private static T Deserialize<T>(object value)
    {
        var json = value is string text ? text : JsonConvert.SerializeObject(value);
        return JsonConvert.DeserializeObject<T>(json)!;
    }

    private static SaldosJugador InitialBalance(CatalogoEconomia catalog) => new()
    {
        Monedas = catalog.Monedas.Select(currency => new MonedaSaldo { Id = currency.Id, Cantidad = currency.Inicial }).ToList()
    };

    private static ResultadoEconomia BuildEconomyResult(string playerId, SaldosJugador balance, InventarioJugador inventory) => new()
    {
        PlayerId = playerId,
        Saldos = new SaldosRespuesta
        {
            Version = balance.Version,
            Monedas = balance.Monedas.Select(currency => new MonedaRespuesta
            {
                Id = currency.Id,
                Cantidad = currency.Cantidad
            }).ToList()
        },
        Inventario = new InventarioRespuesta
        {
            Version = inventory.Version,
            Objetos = inventory.Objetos,
            Heroes = inventory.Heroes
        }
    };

    private static HttpStatusCode? StatusOf(ApiException exception) => exception.Response?.StatusCode;

    private static string RequirePlayer(IExecutionContext context)
    {
        if (string.IsNullOrWhiteSpace(context.PlayerId))
            throw new InvalidOperationException("Esta operación requiere una sesión de jugador.");
        return context.PlayerId;
    }

    private static void RequireIdentifier(string value, string name)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Length > 64)
            throw new ArgumentException($"{name} falta o no es válido.");
    }
}

internal sealed class EconomiaPersistida
{
    public SaldosJugador Balance { get; set; } = new();
    public InventarioJugador Inventory { get; set; } = new();
    public List<OperacionRegistrada> Operations { get; set; } = new();
    public Dictionary<string, string> Locks { get; set; } = new();
}

internal sealed class CatalogoEconomia
{
    [JsonProperty("monedas")] public List<MonedaCatalogo> Monedas { get; set; } = new();
    [JsonProperty("compras")] public List<CompraCatalogo> Compras { get; set; } = new();
    [JsonIgnore] public ConfiguracionEvento? Evento { get; set; }
}

internal sealed class MonedaCatalogo
{
    [JsonProperty("id")] public string Id { get; set; } = string.Empty;
    [JsonProperty("inicial")] public int Inicial { get; set; }
}

internal sealed class CompraCatalogo
{
    [JsonProperty("id")] public string Id { get; set; } = string.Empty;
    [JsonProperty("cuestaMoneda")] public string CuestaMoneda { get; set; } = string.Empty;
    [JsonProperty("cuestaCantidad")] public int CuestaCantidad { get; set; }
    [JsonProperty("entregaItem")] public string EntregaItem { get; set; } = string.Empty;
}

public sealed class SaldosJugador
{
    [JsonProperty("version")] public int Version { get; set; } = 1;
    [JsonProperty("monedas")] public List<MonedaSaldo> Monedas { get; set; } = new();
}

public sealed class MonedaSaldo
{
    [JsonProperty("id")] public string Id { get; set; } = string.Empty;
    [JsonProperty("cantidad")] public int Cantidad { get; set; }
}

public sealed class InventarioJugador
{
    [JsonProperty("version")] public int Version { get; set; } = 1;
    [JsonProperty("objetos")] public List<string> Objetos { get; set; } = new();
    [JsonProperty("heroes")] public List<string> Heroes { get; set; } = new();
    [JsonProperty("nivelesHeroes")] public Dictionary<string, int> NivelesHeroes { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    [JsonProperty("experienciaHeroes")] public Dictionary<string, int> ExperienciaHeroes { get; set; } = new(StringComparer.OrdinalIgnoreCase);
}

internal sealed class OperacionRegistrada
{
    [JsonProperty("idOperacion")] public string IdOperacion { get; set; } = string.Empty;
    [JsonProperty("resultado")] public ResultadoCompra? Resultado { get; set; } = new();
    [JsonProperty("resultadoCombate")] public ResultadoCombate? ResultadoCombate { get; set; }
}

public sealed class ServerTimeResponse
{
    public string ServerTimeUtc { get; set; } = string.Empty;
    public string Environment { get; set; } = string.Empty;
    public string PlayerId { get; set; } = string.Empty;
}

public sealed class ResultadoEconomia
{
    public string PlayerId { get; set; } = string.Empty;
    public SaldosRespuesta Saldos { get; set; } = new();
    public InventarioRespuesta Inventario { get; set; } = new();
}

public sealed class ResultadoCompra
{
    public bool Exito { get; set; }
    public bool Repetida { get; set; }
    public bool Conflicto { get; set; }
    public string Mensaje { get; set; } = string.Empty;
    public string PlayerId { get; set; } = string.Empty;
    public string IdCompra { get; set; } = string.Empty;
    public string Heroe { get; set; } = string.Empty;
    public string Moneda { get; set; } = string.Empty;
    public int Saldo { get; set; }
    public int Precio { get; set; }
    public int Faltante { get; set; }
    [JsonProperty("resultadoCombate")] public ResultadoCombate? ResultadoCombate { get; set; }

    public ResultadoCompra AsRepeated() => new()
    {
        Exito = Exito, Repetida = true, Conflicto = false, Mensaje = Mensaje,
        PlayerId = PlayerId, IdCompra = IdCompra, Heroe = Heroe, Moneda = Moneda, Precio = Precio, Faltante = Faltante, Saldo = Saldo,
        ResultadoCombate = ResultadoCombate
    };

    public static ResultadoCompra Rechazo(string playerId, string idCompra, string message, int faltante = 0) => new()
    {
        Exito = false, Mensaje = message, PlayerId = playerId, IdCompra = idCompra, Faltante = Math.Max(0, faltante)
    };

    public static ResultadoCompra ConflictoDeEscritura(string playerId, string idCompra, string message) => new()
    {
        Exito = false, Conflicto = true, Mensaje = message, PlayerId = playerId, IdCompra = idCompra
    };
}

public sealed class SaldosRespuesta
{
    public int Version { get; set; }
    public List<MonedaRespuesta> Monedas { get; set; } = new();
}

public sealed class MonedaRespuesta
{
    public string Id { get; set; } = string.Empty;
    public int Cantidad { get; set; }
}

public sealed class InventarioRespuesta
{
    public int Version { get; set; }
    public List<string> Objetos { get; set; } = new();
    public List<string> Heroes { get; set; } = new();
}
