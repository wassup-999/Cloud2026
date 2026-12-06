using System.Linq;
using Newtonsoft.Json;
using Tienda;

namespace TestProject;

public class CombatRulesTests
{
    private static Combatiente Hero(string id, int hp = 100, int attack = 20, int defense = 5, int speed = 10) =>
        new(id, hp, attack, defense, speed);

    [Test]
    public void SameSeedAndTeamsProduceIdenticalBattleLog()
    {
        var own = new[] { Hero("guerrero", 140, 12, 9, 8) };
        var rival = new[] { Hero("bandidos", 90, 8, 3, 5) };

        var first = CombatRules.Simular(own, rival, 856593371);
        var second = CombatRules.Simular(own, rival, 856593371);

        Assert.That(JsonConvert.SerializeObject(first.BattleLog), Is.EqualTo(JsonConvert.SerializeObject(second.BattleLog)));
        Assert.That(first.Resultado, Is.EqualTo(second.Resultado));
    }

    [Test]
    public void SimulationDoesNotMutateTheSuppliedTeams()
    {
        var own = Hero("guerrero", 140);
        var rival = Hero("bandidos", 90);

        CombatRules.Simular(new[] { own }, new[] { rival }, 42);

        Assert.That(own.Vida, Is.EqualTo(140));
        Assert.That(rival.Vida, Is.EqualTo(90));
    }

    [Test]
    public void StableSpeedOrderingKeepsInputOrderForTies()
    {
        var own = new[] { Hero("primero", 100, 20, 0, 8), Hero("segundo", 100, 20, 0, 8) };
        var rival = new[] { Hero("rival", 100, 1, 0, 1) };

        var result = CombatRules.Simular(own, rival, 9);

        Assert.That(result.BattleLog[0].Atacante, Is.EqualTo("primero"));
        Assert.That(result.BattleLog[1].Atacante, Is.EqualTo("segundo"));
    }

    [Test]
    public void DamageNeverFallsBelowOne()
    {
        var result = CombatRules.Simular(
            new[] { Hero("atacante", 10, 0, 0, 10) },
            new[] { Hero("defensor", 10, 0, 999, 1) }, 1);

        Assert.That(result.BattleLog.First().Dano, Is.EqualTo(1));
    }

    [Test]
    public void CombatStopsAtTheConfiguredRoundLimit()
    {
        var result = CombatRules.Simular(
            new[] { Hero("own", 10000, 1, 10000, 2) },
            new[] { Hero("enemy", 10000, 1, 10000, 1) }, 123, maxRounds: 3);

        Assert.That(result.Turnos, Is.EqualTo(3));
        Assert.That(result.BattleLog, Has.Count.EqualTo(6));
    }

    [Test]
    public void ResultIncludesInitialAndFinalTeamsAndRoundData()
    {
        var result = CombatRules.Simular(
            new[] { Hero("own", 100, 30, 0, 9) },
            new[] { Hero("enemy", 50, 1, 0, 3) }, 77);

        Assert.That(result.EquipoPropioInicial.Single().Vida, Is.EqualTo(100));
        Assert.That(result.EquipoRivalFinal.Single().Vida, Is.EqualTo(0));
        Assert.That(result.Resultado, Is.EqualTo("victoria"));
        Assert.That(result.BattleLog.All(action => action.Turno is >= 1 and <= 100), Is.True);
    }

    [Test]
    public void EmptyTeamIsRejectedAsInvalidInput()
    {
        Assert.Throws<System.ArgumentException>(() => CombatRules.Simular(
            System.Array.Empty<Combatiente>(), new[] { Hero("enemy") }, 1));
    }

    [Test]
    public void EqualDurableTeamsFinishAsDrawAtRoundLimit()
    {
        var result = CombatRules.Simular(
            new[] { Hero("own", 10000, 1, 10000, 5) },
            new[] { Hero("enemy", 10000, 1, 10000, 5) }, 4, maxRounds: 4);
        Assert.That(result.Resultado, Is.EqualTo("empate"));
        Assert.That(result.Turnos, Is.EqualTo(4));
    }

    [Test]
    public void DefeatedTargetIsSkippedAndRemainingLifeNeverNegative()
    {
        var result = CombatRules.Simular(
            new[] { Hero("own", 100, 1000, 0, 100) },
            new[] { Hero("first", 1, 1, 0, 1), Hero("second", 100, 1, 0, 1) }, 3);
        Assert.That(result.EquipoRivalFinal.All(x => x.Vida >= 0), Is.True);
        Assert.That(result.BattleLog[0].Objetivo, Is.EqualTo("first"));
        Assert.That(result.BattleLog.Any(x => x.Objetivo == "second"), Is.True);
    }
}
