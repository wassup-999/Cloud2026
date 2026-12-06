using System.Linq;
using Tienda;

namespace TestProject;

public class ProgressionTests
{
    private static readonly System.DateTime InicioEvento = new(2027, 1, 1, 0, 0, 0, System.DateTimeKind.Utc);

    private static Tienda.ConfiguracionEvento EventoActivo() => new()
    {
        Activo = true, InicioUtc = "2026-12-31T00:00:00Z", FinUtc = "2027-01-02T00:00:00Z",
        MultiplicadorDano = 1.25m, DescuentoTienda = 0.3m, HeroesEspeciales = new() { "HEROE_MAGO" },
        BotinExclusivo = new() { new Tienda.PremioBotin { Id = "EMBLEMA_FESTIVAL", Tipo = "objeto", Cantidad = 1, Peso = 100 } }
    };

    [Test]
    public void EventScalesAttackOnlyInsideUtcWindow()
    {
        Assert.That(Tienda.ReglasEvento.FactorDano(12, EventoActivo(), InicioEvento), Is.EqualTo(15));
        Assert.That(Tienda.ReglasEvento.FactorDano(12, EventoActivo(), InicioEvento.AddDays(2)), Is.EqualTo(12));
    }

    [Test]
    public void EventDiscountAppliesOnlyToConfiguredHeroesAndActiveWindow()
    {
        Assert.That(Tienda.ReglasEvento.PrecioConDescuento(1200, "HEROE_MAGO", EventoActivo(), InicioEvento), Is.EqualTo(840));
        Assert.That(Tienda.ReglasEvento.PrecioConDescuento(1200, "HEROE_GUERRERO", EventoActivo(), InicioEvento), Is.EqualTo(1200));
        Assert.That(Tienda.ReglasEvento.PrecioConDescuento(1200, "HEROE_MAGO", EventoActivo(), InicioEvento.AddDays(2)), Is.EqualTo(1200));
    }

    [Test]
    public void EventLootAddsExclusivePrizeWithoutMutatingBaseTable()
    {
        var baseLoot = Tienda.ConfiguracionBotin.PorDefecto();
        var enhanced = Tienda.ReglasEvento.BotinConEvento(baseLoot, EventoActivo(), InicioEvento);
        Assert.That(enhanced.Premios.Any(item => item.Id == "EMBLEMA_FESTIVAL"), Is.True);
        Assert.That(baseLoot.Premios.Any(item => item.Id == "EMBLEMA_FESTIVAL"), Is.False);
        var inactive = Tienda.ReglasEvento.BotinConEvento(baseLoot, EventoActivo(), InicioEvento.AddDays(2));
        Assert.That(inactive.Premios.Any(item => item.Id == "EMBLEMA_FESTIVAL"), Is.False);
    }

    [Test]
    public void TrophiesNeverBecomeNegativeAcrossTenThousandBattles()
    {
        var random = new System.Random(1102);
        var total = 0;
        for (var i = 0; i < 10_000; i++)
        {
            total = ReglasRanking.CambioDeTrofeos(total, random.Next(2) == 0, random.Next(0, 101));
            Assert.That(total, Is.GreaterThanOrEqualTo(0));
        }
    }

    [Test]
    public void TrophiesAddOnVictoryAndSubtractHalfOnDefeatWithZeroFloor()
    {
        Assert.That(ReglasRanking.CambioDeTrofeos(0, true, 5), Is.EqualTo(5));
        Assert.That(ReglasRanking.CambioDeTrofeos(5, false, 20), Is.Zero);
        Assert.That(ReglasRanking.CambioDeTrofeos(0, false, 20), Is.Zero);
    }

    [Test]
    public void VictoryElevenTurnsAwardsSixtyOneExperience()
    {
        Assert.That(ReglasProgresion.ExperienciaDelCombate(new(), true, 11), Is.EqualTo(61));
    }

    [Test]
    public void DefeatAwardsBaseAndTurnExperience()
    {
        Assert.That(ReglasProgresion.ExperienciaDelCombate(new(), false, 11), Is.EqualTo(26));
    }

    [Test]
    public void TurnExperienceStopsAtConfiguredCap()
    {
        Assert.That(ReglasProgresion.ExperienciaDelCombate(new(), true, 100), Is.EqualTo(70));
    }

    [Test]
    public void OneCombatCanAdvanceTwoLevelsAndKeepRemainder()
    {
        var result = ReglasProgresion.Aplicar(new ConfiguracionNiveles { Maximo = 10, CostoBase = 10 }, 1, 0, 62);
        Assert.That(result.Nivel, Is.EqualTo(3));
        Assert.That(result.Experiencia, Is.EqualTo(12));
        Assert.That(result.Subidos, Is.EqualTo(2));
    }

    [Test]
    public void LevelUpLoopConsumesSuccessiveQuadraticCosts()
    {
        var result = ReglasProgresion.Aplicar(new ConfiguracionNiveles(), 1, 90, 600);
        Assert.That(result.Nivel, Is.EqualTo(3));
        Assert.That(result.Experiencia, Is.EqualTo(190));
        Assert.That(result.Subidos, Is.EqualTo(2));
    }

    [Test]
    public void QuadraticCostForFourthLevelIsSixteenHundred()
    {
        Assert.That(ReglasProgresion.CostoParaSubir(new(), 4), Is.EqualTo(1600));
    }

    [Test]
    public void ExperienceIsDiscardedAtMaximumLevel()
    {
        var result = ReglasProgresion.Aplicar(new ConfiguracionNiveles { Maximo = 10 }, 10, 30, 60);
        Assert.That(result.Nivel, Is.EqualTo(10));
        Assert.That(result.Experiencia, Is.Zero);
        Assert.That(result.Subidos, Is.Zero);
    }

    [Test]
    public void LootUsesASeparateDeterministicSeededStream()
    {
        var config = ConfiguracionBotin.PorDefecto();
        var first = ReglasProgresion.TirarBotin(config, 712345);
        var second = ReglasProgresion.TirarBotin(config, 712345);
        Assert.That(first.Select(item => item.Id), Is.EqualTo(second.Select(item => item.Id)));
        Assert.That(first.Select(item => item.Cantidad), Is.EqualTo(second.Select(item => item.Cantidad)));
    }

    [Test]
    public void FourThousandLootSeedsApproximateConfiguredWeights()
    {
        var config = ConfiguracionBotin.PorDefecto();
        var hits = new int[3];
        for (var seed = 0; seed < 4000; seed++)
        {
            var loot = ReglasProgresion.TirarBotin(config, seed);
            if (loot.Count == 0) hits[0]++;
            else if (loot[0].Id == "CAJA_BASICA") hits[1]++;
            else if (loot[0].Id == "GEMAS") hits[2]++;
        }
        Assert.That(hits[0], Is.InRange(1450, 1650));
        Assert.That(hits[1], Is.InRange(1450, 1650));
        Assert.That(hits[2], Is.InRange(700, 900));
    }

    [Test]
    public void LootWithNoPositiveWeightAwardsNothing()
    {
        var config = new ConfiguracionBotin { Tiradas = 1, Premios = new() { new PremioBotin { Id = "EMPTY", Cantidad = 2, Peso = 0 } } };
        Assert.That(ReglasProgresion.TirarBotin(config, 8), Is.Empty);
    }

    [Test]
    public void ZeroQuantityPrizeConsumesWeightButIsNotGranted()
    {
        var config = new ConfiguracionBotin { Tiradas = 3, Premios = new() { new PremioBotin { Id = "NADA", Cantidad = 0, Peso = 1 } } };
        Assert.That(ReglasProgresion.TirarBotin(config, 8), Is.Empty);
    }

    [Test]
    public void NodeRejectsMissingPrerequisiteBeforeCheckingLevel()
    {
        var config = ConfiguracionProgresion.PorDefecto();
        var reason = ReglasProgresion.ValidarNodo(config, "TALENTO_ATAQUE_2", new string[0], 1);
        Assert.That(reason, Is.EqualTo("Falta desbloquear antes: TALENTO_ATAQUE_1."));
    }

    [Test]
    public void NodeEnforcesMinimumAccountLevelAfterPrerequisites()
    {
        var config = ConfiguracionProgresion.PorDefecto();
        var reason = ReglasProgresion.ValidarNodo(config, "TALENTO_ATAQUE_2", new[] { "TALENTO_ATAQUE_1" }, 1);
        Assert.That(reason, Is.EqualTo("El nodo requiere nivel de cuenta 2."));
    }
}
