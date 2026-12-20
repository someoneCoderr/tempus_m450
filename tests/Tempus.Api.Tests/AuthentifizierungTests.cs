using System.Net;
using System.Net.Http.Json;
using Dapper;
using Tempus.Web;

namespace Tempus.Api.Tests;

[TestClass]
public sealed class AuthentifizierungTests : WebTest
{
    const string Status = "/api/state?month=2025-01";
    static readonly Buchung Arbeit = new("2025-01-06", "08:00", "12:30", 30, 1, "Eigene Arbeit");

    [TestMethod]
    public async Task OhneGueltigeSitzung_LesenUndSchreibenVerweigert()
    {
        using var client = Client();

        await KeinZugriff(client);
        using var schreiben = await client.PostAsJsonAsync("/api/entries", Arbeit);

        Assert.AreEqual(HttpStatusCode.Unauthorized, schreiben.StatusCode);
        Assert.IsTrue(schreiben.Headers.CacheControl?.NoStore ?? false);
        KeineAenderung();
    }

    [TestMethod]
    [DataRow(null)]
    [DataRow("0")]
    public async Task FalscherSchreibschutz_TrotzAnmeldungVerweigert_OhneBuchung(string? header)
    {
        using var nora = await Login("nora");
        nora.DefaultRequestHeaders.Remove("X-Tempus");
        if (header != null) nora.DefaultRequestHeaders.Add("X-Tempus", header);

        using var result = await nora.PostAsJsonAsync("/api/entries", Arbeit);

        Assert.AreEqual(HttpStatusCode.Forbidden, result.StatusCode);
        Assert.IsTrue(result.Headers.CacheControl?.NoStore ?? false);
        KeineAenderung();

        // Kontrollversuch mit unveränderter Sitzung und identischer Buchung.
        nora.DefaultRequestHeaders.Remove("X-Tempus");
        nora.DefaultRequestHeaders.Add("X-Tempus", "1");
        await Write(nora, HttpMethod.Post, "/api/entries", Arbeit);
        Assert.AreEqual(1, Db.QuerySingle<int>("select count(*) from entries where owner=1"));
    }

    [TestMethod]
    public async Task Passwortwechsel_EntwertetBeideSitzungenUndAltesPasswort_AnderesKontoBleibtAngemeldet()
    {
        using var erste = await Login("nora");
        using var zweite = await Login("nora");
        using var luca = await Login("luca");
        var neu = Password[..10];
        var version = Db.QuerySingle<int>("select version from people where login='nora'");

        await Write(erste, HttpMethod.Post, "/api/password", new Passwort(Password, neu));

        Assert.AreEqual(version + 1, Db.QuerySingle<int>("select version from people where login='nora'"));
        await KeinZugriff(erste);
        await KeinZugriff(zweite);
        Assert.AreEqual("luca", (await Get(luca, Status)).GetProperty("actor").GetProperty("login").GetString());
        using var client = Client();
        await Write(client, HttpMethod.Post, "/api/login", new Anmeldung("nora", Password), 401);
        await Write(client, HttpMethod.Post, "/api/login", new Anmeldung("nora", neu));
        Assert.AreEqual("nora", (await Get(client, Status)).GetProperty("actor").GetProperty("login").GetString());
    }

    static async Task KeinZugriff(HttpClient client)
    {
        using var result = await client.GetAsync(Status);
        Assert.AreEqual(HttpStatusCode.Unauthorized, result.StatusCode);
        Assert.IsTrue(result.Headers.CacheControl?.NoStore ?? false);
    }

    void KeineAenderung()
    {
        Assert.AreEqual(0, Db.QuerySingle<int>("select count(*) from entries"));
        Assert.AreEqual(0, Db.QuerySingle<int>("select count(*) from audit"));
    }
}
