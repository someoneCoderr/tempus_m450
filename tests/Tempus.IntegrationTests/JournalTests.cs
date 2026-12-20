using System.Text.Json;
using Dapper;
using Tempus.Core;
using Tempus.Web;
using static System.Net.Http.HttpMethod;

namespace Tempus.IntegrationTests;

[TestClass]
public sealed class JournalTests : WebTest
{
    [TestMethod]
    public async Task Abnahmebeispiel_450ArbeitUnd30Ferien_HrListeSaldoUndAuszahlungStimmen()
    {
        using var nora = await Login("nora");
        using var hr = await Login("hr");
        Db.Execute("""
            update people set start='2025-01-29' where id=1;
            update plans set since='2025-01-29', minutes='0,0,450,30,0,0,0' where owner=1;
            """);
        await Write(nora, Post, "/api/entries", new Buchung("2025-01-29", "08:00", "15:30", 0, 1, ""));
        await Write(nora, Post, "/api/absences", new Antrag("2025-01-30", "2025-01-30", "Ferien", ""));
        var id = Db.QuerySingle<int>("select id from absences where owner=1");
        Assert.AreEqual(new Summe(0, 450, 480, 0, 480, -30, -30), await Stundenliste(hr));
        const string path = "/api/hr/slip/1?month=2025-01";
        var entwurf = new LohnEingabe("Test AG", "Stundenlohn", 30, 0, 20, 35, 0, 0, 0, 0, "", false);
        await Write(hr, Put, path, entwurf);
        var vorher = (await Get(hr, path)).GetProperty("slip").GetProperty("betrag");
        Assert.AreEqual(new LohnBetrag(450, 225, 245, 35, 210), vorher.Deserialize<LohnBetrag>(JsonSerializerOptions.Web));

        await Write(hr, Put, $"/api/absences/{id}", new Entscheid("Bewilligt"));

        Assert.AreEqual(new Summe(0, 450, 480, 30, 480, 0, 0), await Stundenliste(hr));
        await Write(hr, Put, path, entwurf);
        var amount = (await Get(hr, path)).GetProperty("slip").GetProperty("betrag");
        Assert.AreEqual(new LohnBetrag(480, 240, 260, 35, 225), amount.Deserialize<LohnBetrag>(JsonSerializerOptions.Web));
    }

    private static async Task<Summe?> Stundenliste(HttpClient hr)
    {
        var rows = await Get(hr, "/api/hr/hours?month=2025-01");
        var nora = rows.EnumerateArray().Single(row => row.GetProperty("id").GetInt32() == 1);
        return nora.GetProperty("sum").Deserialize<Summe>(JsonSerializerOptions.Web);
    }
}
