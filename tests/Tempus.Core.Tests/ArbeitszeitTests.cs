[assembly: Parallelize(Scope = ExecutionScope.MethodLevel)]

namespace Tempus.Core.Tests;

[TestClass]
public sealed class ArbeitszeitTests
{
    [TestMethod]
    public void Netto_VonAchtBisHalbEinsMitPause_ErgibtVierStunden()
    {
        Assert.AreEqual(240, Arbeitszeit.Netto(480, 750, 30));
    }

    [TestMethod]
    public void Netto_PauseGleichAnwesenheit_IstUngueltig()
    {
        Assert.ThrowsExactly<Fachfehler>(() => Arbeitszeit.Netto(480, 750, 270));
    }

    [TestMethod]
    public void Teilzeittag_ViereinhalbStundenBeiVierStundenSoll_GebenPlusDreissig()
    {
        Assert.AreEqual(new Tageswert(240, 240, 270, 0, 30), Arbeitszeit.Berechne(240, 270, null));
    }

    [TestMethod]
    [DataRow("Krankheit", 480, 480, 0)]
    [DataRow("Unbezahlter Urlaub", 0, 0, 0)]
    [DataRow("Gleitzeitabbau", 480, 0, -480)]
    public void BewilligteAbsenz_BestimmtSollGutschriftUndSaldo(string art, int soll, int gutschrift, int saldo)
    {
        var tag = Arbeitszeit.Berechne(480, 0, art);

        Assert.AreEqual(new Tageswert(480, soll, 0, gutschrift, saldo), tag);
    }
}
