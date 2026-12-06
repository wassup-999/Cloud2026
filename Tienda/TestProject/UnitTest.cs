using Tienda;

namespace TestProject;

public class Tests
{
    [Test]
    public void RepeatedOperationReturnsTheOriginalPurchaseResult()
    {
        var original = new ResultadoCompra
        {
            Exito = true,
            PlayerId = "player-1",
            IdCompra = "COMPRA_GUERRERO",
            Heroe = "HEROE_GUERRERO",
            Moneda = "oro",
            Saldo = 25
        };

        var repeated = original.AsRepeated();

        Assert.That(repeated.Exito, Is.True);
        Assert.That(repeated.Repetida, Is.True);
        Assert.That(repeated.Saldo, Is.EqualTo(25));
        Assert.That(repeated.Heroe, Is.EqualTo("HEROE_GUERRERO"));
    }
}
