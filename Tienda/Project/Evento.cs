using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;

namespace Tienda;

/// <summary>Valores de evento servidos por Remote Config; no se aceptan desde argumentos del cliente.</summary>
public sealed class ConfiguracionEvento
{
    [JsonProperty("activo")] public bool Activo { get; set; }
    [JsonProperty("id")] public string Id { get; set; } = string.Empty;
    [JsonProperty("nombre")] public string Nombre { get; set; } = string.Empty;
    [JsonProperty("inicioUtc")] public string InicioUtc { get; set; } = string.Empty;
    [JsonProperty("finUtc")] public string FinUtc { get; set; } = string.Empty;
    [JsonProperty("multiplicadorDano")] public decimal MultiplicadorDano { get; set; } = 1m;
    [JsonProperty("descuentoTienda")] public decimal DescuentoTienda { get; set; }
    [JsonProperty("heroesEspeciales")] public List<string> HeroesEspeciales { get; set; } = new();
    [JsonProperty("botinExclusivo")] public List<PremioBotin> BotinExclusivo { get; set; } = new();

    public bool EstaVigente(DateTime utcNow) => Activo &&
        DateTime.TryParse(InicioUtc, null, System.Globalization.DateTimeStyles.AdjustToUniversal, out var inicio) &&
        DateTime.TryParse(FinUtc, null, System.Globalization.DateTimeStyles.AdjustToUniversal, out var fin) &&
        utcNow >= inicio.ToUniversalTime() && utcNow < fin.ToUniversalTime();
}

public sealed class ConfiguracionBonusBienvenida
{
    [JsonProperty("moneda")] public string Moneda { get; set; } = "ORO";
    [JsonProperty("cantidad")] public int Cantidad { get; set; }
}

public sealed class EventoJugador
{
    [JsonProperty("campana")] public ConfiguracionEvento Campana { get; set; } = new();
    [JsonProperty("segundosRestantes")] public int SegundosRestantes { get; set; }
}

public static class ReglasEvento
{
    public static int PrecioConDescuento(int precioBase, string heroId, ConfiguracionEvento? evento, DateTime utcNow)
    {
        if (precioBase < 0) throw new ArgumentOutOfRangeException(nameof(precioBase));
        if (evento == null || !evento.EstaVigente(utcNow) || evento.HeroesEspeciales == null ||
            !evento.HeroesEspeciales.Contains(heroId, StringComparer.OrdinalIgnoreCase)) return precioBase;
        return (int)Math.Ceiling(precioBase * (1m - Math.Clamp(evento.DescuentoTienda, 0m, 1m)));
    }

    public static int FactorDano(int ataque, ConfiguracionEvento? evento, DateTime utcNow)
    {
        if (ataque < 0) throw new ArgumentOutOfRangeException(nameof(ataque));
        var factor = evento != null && evento.EstaVigente(utcNow)
            ? Math.Clamp(evento.MultiplicadorDano, 0m, 10m) : 1m;
        return (int)Math.Ceiling(ataque * factor);
    }

    public static ConfiguracionBotin BotinConEvento(ConfiguracionBotin? baseLoot, ConfiguracionEvento? evento, DateTime utcNow)
    {
        var source = baseLoot ?? ConfiguracionBotin.PorDefecto();
        var result = new ConfiguracionBotin { Tiradas = source.Tiradas, Premios = source.Premios.Select(Copiar).ToList() };
        if (evento?.EstaVigente(utcNow) == true && evento.BotinExclusivo != null)
            result.Premios.AddRange(evento.BotinExclusivo.Where(item => item.Peso > 0 && item.Cantidad >= 0).Select(Copiar));
        return result;
    }

    private static PremioBotin Copiar(PremioBotin item) => new()
        { Id = item.Id, Tipo = item.Tipo, Cantidad = item.Cantidad, Peso = item.Peso };
}
