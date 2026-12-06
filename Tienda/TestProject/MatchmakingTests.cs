using System.Linq;
using Tienda;

namespace TestProject;

public class MatchmakingTests
{
    [Test]
    public void SearchWidensInFiveBoundedBandsAndIncludesNearbyPlayersFirst()
    {
        var bands = Rivales.CrearFranjas(20).ToList();

        Assert.That(bands, Is.EqualTo(new[]
        {
            (18, 22), (16, 24), (14, 26), (12, 28), (10, 30)
        }));
        Assert.That(bands.Count, Is.EqualTo(5));
    }

    [Test]
    public void SearchNeverUsesLevelZero()
    {
        var bands = Rivales.CrearFranjas(1).ToList();

        Assert.That(bands.First(), Is.EqualTo((1, 3)));
        Assert.That(bands.Last(), Is.EqualTo((1, 11)));
    }
}
