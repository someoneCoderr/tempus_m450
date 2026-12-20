using System.Text.Json;
using Dapper;
using Tempus.Core;
using Tempus.Web;

namespace Tempus.IntegrationTests;

[TestClass]
public sealed class LohnblattTests : WebTest
{
    const string Blatt = "/api/hr/slip/1?month=2025-01";
    const string Oeffnen = "/api/hr/slip/1/reopen?month=2025-01";
    const string AbschlussPfad = "/api/people/1/close";
    static readonly Abschluss Januar = new("2025-01", true);
    static readonly LohnEingabe Entwurf = new("Test AG", "Stundenlohn", 30, 0, 20, 10, 15, 3, 5, 2, "Januar", false);
    static readonly Buchung Arbeit = new("2025-01-06", "08:00", "17:00", 60, 1, "Projekt");

    [TestMethod]
    public async Task Monatslohn_BleibtOhneArbeitsminutenNachServerneustartMitAllenPositionenErhalten()
    {
        using var hr = await Login("hr");
        var monatslohn = Entwurf with { Modell = "Monatslohn", Ansatz = 5000.65m, Korrektur = -100.45m };
        await Write(hr, HttpMethod.Put, Blatt, monatslohn);

        StopServer();
        await StartServer();
        using var neu = await Login("hr");
        var blatt = await Lesen(neu);

        Assert.AreEqual(monatslohn, blatt.Eingabe);
        Assert.AreEqual("Nora Keller", blatt.Person);
        Assert.AreEqual("nora", blatt.Login);
        Assert.AreEqual("2025-01", blatt.Monat);
        Assert.AreEqual("Elena Rossi", blatt.ErstelltVon);
        Assert.IsFalse(string.IsNullOrWhiteSpace(blatt.Stand));
        Assert.AreEqual(new LohnBetrag(0, 5000.65m, 4920.20m, 35, 4885.20m), blatt.Betrag);
    }

    [TestMethod]
    public async Task DefinitivesBlatt_SperrtUeberschreibenUndZeitmonatBisHrEsWiederOeffnet()
    {
        using var hr = await Login("hr");
        using var nora = await Login("nora");
        await Write(nora, HttpMethod.Post, "/api/entries", Arbeit);
        await Write(hr, HttpMethod.Put, Blatt, Entwurf with { Definitiv = true }, 400);
        Assert.AreEqual(0, Db.QuerySingle<int>("select count(*) from payroll"));

        await Write(hr, HttpMethod.Post, AbschlussPfad, Januar);
        await Write(hr, HttpMethod.Put, Blatt, Entwurf with { Definitiv = true });
        var fixiert = await Lesen(hr);
        Assert.IsTrue(fixiert.Eingabe.Definitiv);
        Assert.AreEqual(new LohnBetrag(480, 240, 260, 35, 225), fixiert.Betrag);
        Assert.AreEqual(1, Db.QuerySingle<int>("select final from payroll"));

        await Write(hr, HttpMethod.Put, Blatt, Entwurf with { Ansatz = 40 }, 400);
        await Write(hr, HttpMethod.Put, Blatt, Entwurf with { Definitiv = true, Ansatz = 40 }, 400);
        await Write(hr, HttpMethod.Post, AbschlussPfad, Januar with { Closed = false }, 400);

        Assert.AreEqual(fixiert, await Lesen(hr));
        Assert.AreEqual("2025-01", Db.QuerySingle<string>("select month from closings where owner=1"));
        await Write(hr, HttpMethod.Post, Oeffnen);
        var offen = await Lesen(hr);
        Assert.AreEqual(Entwurf, offen.Eingabe);
        Assert.AreEqual(fixiert.Betrag, offen.Betrag);
        Assert.AreEqual(0, Db.QuerySingle<int>("select final from payroll"));
        await Write(hr, HttpMethod.Post, AbschlussPfad, Januar with { Closed = false });
        await Write(hr, HttpMethod.Put, Blatt, Entwurf with { Ansatz = 40 });
        Assert.AreEqual(new LohnBetrag(480, 320, 340, 35, 305), (await Lesen(hr)).Betrag);
        Assert.AreEqual(0, Db.QuerySingle<int>("select count(*) from closings"));
    }

    static async Task<Lohnblatt> Lesen(HttpClient hr)
    {
        var json = await Get(hr, Blatt);
        var blatt = json.GetProperty("slip").Deserialize<Lohnblatt>(JsonSerializerOptions.Web);
        Assert.IsNotNull(blatt);
        return blatt;
    }
}
