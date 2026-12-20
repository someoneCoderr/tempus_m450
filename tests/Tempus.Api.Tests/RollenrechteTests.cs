using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Dapper;
using Tempus.Web;

namespace Tempus.Api.Tests;

[TestClass]
public sealed class RollenrechteTests : WebTest
{
    const string Bericht = "/api/project-report?month=2025-01";
    const string JournalLuca = "/api/state?person=2&month=2025-01";
    const string Stunden = "/api/hr/hours?month=2025-01";
    const string LohnLuca = "/api/hr/slip/2?month=2025-01";

    [TestMethod]
    public async Task OhnePersonalrechte_NurEigenesJournalUndKeineLohndaten()
    {
        using var nora = await Login("nora");

        var state = await Get(nora, "/api/state?month=2025-01");
        var person = state.GetProperty("people").EnumerateArray().Single();
        Assert.AreEqual("nora", person.GetProperty("login").GetString());
        Assert.IsFalse(person.TryGetProperty("hash", out _));
        await LesenVerboten(nora, JournalLuca);
        await LesenVerboten(nora, Stunden);
        await LesenVerboten(nora, LohnLuca);
        await LesenVerboten(nora, Bericht);
    }

    [TestMethod]
    [DataRow("samira", "1", 60)]
    [DataRow("jonas", "1,2,3", 180)]
    public async Task Bericht_BegrenztProjekteUndGesamtsummeAufSichtbareDaten(string login, string ids, int minuten)
    {
        using var nora = await Login("nora");
        await Write(nora, HttpMethod.Post, "/api/entries", new Buchung("2025-01-06", "08:00", "09:00", 0, 1, "Intern"));
        await Write(nora, HttpMethod.Post, "/api/entries", new Buchung("2025-01-06", "09:00", "11:00", 0, 2, "Intern"));
        using var client = await Login(login);

        var result = await Get(client, Bericht);

        var projekte = result.GetProperty("projekte").EnumerateArray().ToArray();
        Assert.AreEqual(ids, string.Join(",", projekte.Select(p => p.GetProperty("id").GetInt32()).Order()));
        Assert.AreEqual(minuten, result.GetProperty("gesamt").GetInt32());
        foreach (var projekt in projekte)
        {
            var erwartet = projekt.GetProperty("id").GetInt32() switch { 1 => 60, 2 => 120, _ => 0 };
            Assert.AreEqual(erwartet, projekt.GetProperty("minuten").GetInt32());
            var personen = projekt.GetProperty("beteiligte");
            Assert.AreEqual(erwartet == 0 ? 0 : 1, personen.GetArrayLength());
            if (erwartet == 0) continue;
            var person = personen[0];
            Assert.AreEqual(1, person.GetProperty("id").GetInt32());
            Assert.AreEqual(erwartet, person.GetProperty("minuten").GetInt32());
            CollectionAssert.AreEquivalent(new[] { "id", "name", "minuten" },
                person.EnumerateObject().Select(p => p.Name).ToArray());
        }
        await LesenVerboten(client, JournalLuca);
        await LesenVerboten(client, Stunden);
        await LesenVerboten(client, LohnLuca);
    }

    [TestMethod]
    public async Task Hr_DarfEigenenAntragUndMonatNichtFreigeben_AdminDarfBeides()
    {
        using var hr = await Login("hr");
        var ferien = new Antrag("2025-01-06", "2025-01-06", "Ferien", "Januar");
        await Write(hr, HttpMethod.Post, "/api/absences", ferien);
        var id = Db.QuerySingle<int>("select id from absences where owner=5");
        var entscheid = new Entscheid("Bewilligt");
        var monat = new Abschluss("2025-01", true);

        await Write(hr, HttpMethod.Put, $"/api/absences/{id}", entscheid, 403);
        Assert.AreEqual("Beantragt", Db.QuerySingle<string>("select status from absences where owner=5"));
        Assert.AreEqual(1, Db.QuerySingle<int>("select count(*) from audit"));
        using var admin = await Login("admin");
        await Write(admin, HttpMethod.Put, $"/api/absences/{id}", entscheid);
        Assert.AreEqual("Bewilligt", Db.QuerySingle<string>("select status from absences where owner=5"));
        await Write(hr, HttpMethod.Post, "/api/people/5/close", monat, 403);
        Assert.AreEqual(0, Db.QuerySingle<int>("select count(*) from closings"));
        await Write(admin, HttpMethod.Post, "/api/people/5/close", monat);
        Assert.AreEqual("2025-01", Db.QuerySingle<string>("select month from closings where owner=5"));
    }

    [TestMethod]
    public async Task Admin_LegtEindeutigesProjektAn_UndWeistNurProjektleitungZu()
    {
        using var hr = await Login("hr");
        await Write(hr, HttpMethod.Post, "/api/projects", new Projekt("M450"), 403);
        Assert.AreEqual(0, Db.QuerySingle<int>("select count(*) from projects where name='M450'"));
        Assert.AreEqual(0, Db.QuerySingle<int>("select count(*) from audit"));

        using var admin = await Login("admin");
        await Write(admin, HttpMethod.Post, "/api/projects", new Projekt("M450"));
        await Write(admin, HttpMethod.Post, "/api/projects", new Projekt(" m450 "), 400);
        var id = Db.QuerySingle<int>("select id from projects where name='M450'");

        await Write(admin, HttpMethod.Put, $"/api/projects/{id}/lead", new Leitungswechsel(3));
        await Write(admin, HttpMethod.Put, $"/api/projects/{id}/lead", new Leitungswechsel(1), 400);

        Assert.AreEqual(3, Db.QuerySingle<int>("select person from project_leads where project=@id", new { id }));
        Assert.AreEqual(2, Db.QuerySingle<int>("select count(*) from audit where actor=4"));
    }

    [TestMethod]
    public async Task FremdeBuchung_WederVeraenderbarNochLoeschbar()
    {
        using var luca = await Login("luca");
        var arbeit = new Buchung("2025-01-06", "08:00", "12:30", 30, 1, "Eigene Arbeit");
        await Write(luca, HttpMethod.Post, "/api/entries", arbeit);
        var id = Db.QuerySingle<int>("select id from entries where owner=2");
        using var nora = await Login("nora");

        // Tempus behandelt eine nicht eigene Buchungs-ID wie eine unbekannte ID.
        await Write(nora, HttpMethod.Put, $"/api/entries/{id}", arbeit with { To = "14:00" }, 400);
        await Write(nora, HttpMethod.Delete, $"/api/entries/{id}", expected: 400);

        var bestand = Db.QuerySingle<(int, int, int, int)>("select id, owner, fromMin, toMin from entries");
        Assert.AreEqual((id, 2, 480, 750), bestand);
        Assert.AreEqual(1, Db.QuerySingle<int>("select count(*) from audit"));
    }

    static async Task LesenVerboten(HttpClient client, string path)
    {
        using var result = await client.GetAsync(path);
        Assert.AreEqual(HttpStatusCode.Forbidden, result.StatusCode, path);
        var body = await result.Content.ReadFromJsonAsync<JsonElement>();
        Assert.AreEqual("error", body.EnumerateObject().Single().Name);
        Assert.IsTrue(result.Headers.CacheControl?.NoStore ?? false);
    }
}
