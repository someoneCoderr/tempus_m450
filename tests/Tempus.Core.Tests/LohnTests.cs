namespace Tempus.Core.Tests;

[TestClass]
public sealed class LohnTests
{
    private static readonly LohnEingabe Standard = new(
        Arbeitgeber: "Test AG", Modell: "Stundenlohn", Ansatz: 30m, Korrektur: 0m, Zulagen: 0m,
        Sozialbeitraege: 0m, Pensionskasse: 0m, Versicherung: 0m, Steuer: 0m, Weitere: 0m,
        Bemerkung: "", Definitiv: false);

    [TestMethod]
    public void Stundenlohn_AchtStundenMitZulageUndAbzuegenErgeben225Franken()
    {
        var eingabe = Standard with
        {
            Zulagen = 20m, Sozialbeitraege = 12m, Pensionskasse = 10m,
            Versicherung = 5m, Steuer = 6m, Weitere = 2m
        };

        var betrag = Lohn.Berechne(eingabe, 480);

        Assert.AreEqual(new LohnBetrag(480, 240m, 260m, 35m, 225m), betrag);
    }

    [TestMethod]
    public void Stundenlohn_RundetHalbenRappenAuf()
    {
        var eingabe = Standard with { Ansatz = 30.01m };

        var betrag = Lohn.Berechne(eingabe, 30);

        // Bei 30.01 CHF pro Stunde ergibt die halbe Stunde vor der Rundung 15.005 CHF.
        Assert.AreEqual(new LohnBetrag(30, 15.01m, 15.01m, 0m, 15.01m), betrag);
    }
}
