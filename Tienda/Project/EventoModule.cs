using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Unity.Services.CloudCode.Apis;
using Unity.Services.CloudCode.Core;
using Unity.Services.CloudSave.Model;
using Newtonsoft.Json.Linq;

namespace Tienda;

public sealed class EventoModule
{
    private const string EventKey = "campana_evento";
    private const string WelcomeKey = "bonus_bienvenida";
    private const string BalanceKey = "saldos";
    private const string ProfileKey = "perfil";
    private const string ClaimedKey = "bonoBienvenida";
    private readonly IGameApiClient m_Api;
    public EventoModule(IGameApiClient api) => m_Api = api;

    [CloudCodeFunction("VistaEvento")]
    public async Task<EventoJugador> VistaEvento(IExecutionContext context)
    {
        var response = await m_Api.RemoteConfigSettings.AssignSettingsGetAsync(
            context, context.AccessToken, context.ProjectId, context.EnvironmentId,
            "settings", new List<string> { EventKey }, null!, default);
        var settings = response.Data?.Configs?.Settings;
        var value = settings != null && settings.TryGetValue(EventKey, out var raw) ? raw : null;
        var json = value is string text ? text : value == null ? "{}" : JsonConvert.SerializeObject(value);
        var campaign = JsonConvert.DeserializeObject<ConfiguracionEvento>(json) ?? new ConfiguracionEvento();
        var now = DateTime.UtcNow;
        var remaining = campaign.EstaVigente(now) && DateTime.TryParse(campaign.FinUtc, null,
            System.Globalization.DateTimeStyles.AdjustToUniversal, out var end)
            ? Math.Max(0, (int)Math.Ceiling((end.ToUniversalTime() - now).TotalSeconds)) : 0;
        return new EventoJugador { Campana = campaign, SegundosRestantes = remaining };
    }

    /// <summary>Entrega el bono una sola vez; la elegibilidad, cantidad y jugador son autoridad del servidor.</summary>
    [CloudCodeFunction("ReclamarBonusBienvenida")]
    public async Task<ResultadoBonusBienvenida> ReclamarBonusBienvenida(IExecutionContext context)
    {
        var playerId = context.PlayerId;
        if (string.IsNullOrWhiteSpace(playerId)) return new() { Mensaje = "Sesión de jugador requerida." };
        var response = await m_Api.CloudSaveData.GetProtectedItemsAsync(context, context.ServiceToken,
            context.ProjectId, playerId, new List<string> { BalanceKey, ProfileKey, ClaimedKey }, null!, default);
        var items = (response.Data?.Results ?? new List<Item>()).ToDictionary(x => x.Key, x => x);
        var locks = items.ToDictionary(x => x.Key, x => x.Value.WriteLock);
        bool claimed = items.TryGetValue(ClaimedKey, out var claimItem) &&
            string.Equals(Convert.ToString(claimItem.Value), "true", StringComparison.OrdinalIgnoreCase);
        if (claimed) return new() { Mensaje = "El bono de bienvenida ya fue reclamado." };

        var profile = items.TryGetValue(ProfileKey, out var profileItem)
            ? Deserialize<PerfilProgresion>(profileItem.Value) : new PerfilProgresion();
        if (profile.NivelCuenta > 1) return new() { Mensaje = "El bono es solo para jugadores nuevos." };

        var configResponse = await m_Api.RemoteConfigSettings.AssignSettingsGetAsync(context, context.AccessToken,
            context.ProjectId, context.EnvironmentId, "settings", new List<string> { WelcomeKey }, null!, default);
        var settings = configResponse.Data?.Configs?.Settings;
        var raw = settings != null && settings.TryGetValue(WelcomeKey, out var value) ? value : null;
        var json = raw is string text ? text : raw == null ? "{}" : JsonConvert.SerializeObject(raw);
        var bonus = JsonConvert.DeserializeObject<ConfiguracionBonusBienvenida>(json) ?? new();
        if (bonus.Cantidad <= 0 || string.IsNullOrWhiteSpace(bonus.Moneda))
            return new() { Mensaje = "El bono no está habilitado." };

        var balance = items.TryGetValue(BalanceKey, out var balanceItem)
            ? Deserialize<SaldosJugador>(balanceItem.Value) : new SaldosJugador();
        balance.Monedas ??= new List<MonedaSaldo>();
        var currency = balance.Monedas.FirstOrDefault(x => string.Equals(x.Id, bonus.Moneda, StringComparison.OrdinalIgnoreCase));
        if (currency == null) balance.Monedas.Add(new MonedaSaldo { Id = bonus.Moneda, Cantidad = bonus.Cantidad });
        else currency.Cantidad = checked(currency.Cantidad + bonus.Cantidad);
        var writes = new List<SetItemBody>
        {
            new(BalanceKey, JObject.FromObject(balance), locks.GetValueOrDefault(BalanceKey)),
            new(ClaimedKey, JToken.FromObject(true), locks.GetValueOrDefault(ClaimedKey))
        };
        await m_Api.CloudSaveData.SetProtectedItemBatchAsync(context, context.ServiceToken, context.ProjectId,
            playerId, new SetItemBatchBody(writes), default);
        return new() { Exito = true, Mensaje = "Bono de bienvenida acreditado.", Moneda = bonus.Moneda,
            Cantidad = bonus.Cantidad, Saldo = balance.Monedas.First(x => x.Id == bonus.Moneda).Cantidad };
    }

    private static T Deserialize<T>(object value)
    {
        var json = value is string text ? text : JsonConvert.SerializeObject(value);
        return JsonConvert.DeserializeObject<T>(json) ?? Activator.CreateInstance<T>();
    }
}

public sealed class ResultadoBonusBienvenida
{
    public bool Exito { get; set; }
    public string Mensaje { get; set; } = string.Empty;
    public string Moneda { get; set; } = string.Empty;
    public int Cantidad { get; set; }
    public int Saldo { get; set; }
}
