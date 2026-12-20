using Dapper;
using Tempus.Web;

namespace Tempus.IntegrationTests;

[TestClass]
public sealed class MonatsabschlussTests : WebTest
{
    private const string AbschlussPfad = "/api/people/1/close";
    private const string Januar = "2025-01";

    [TestMethod]
    public async Task AbschlussSperrtBestehendeBuchungUndPensum_BisZurWiederoeffnung()
    {
        using var nora = await Login("nora");
        using var hr = await Login("hr");
        using var admin = await Login("admin");
        var buchung = new Buchung("2025-01-31", "08:00", "12:00", 0, 1, "Januar");
        await Write(nora, HttpMethod.Post, "/api/entries", buchung);
        var pfad = $"/api/entries/{Db.QuerySingle<int>("select id from entries")}";
        var korrektur = buchung with { To = "12:30" };

        await Write(hr, HttpMethod.Post, AbschlussPfad, new Abschluss(Januar, true));
        Assert.IsTrue((await Get(nora, "/api/state?month=2025-01")).GetProperty("closed").GetBoolean());
        await Write(nora, HttpMethod.Put, pfad, korrektur, 400);
        await Write(nora, HttpMethod.Put, pfad, korrektur with { Day = "2025-02-03" }, 400);
        await Write(nora, HttpMethod.Delete, pfad, expected: 400);
        await Write(admin, HttpMethod.Post, "/api/people/1/plan",
            new Pensum("2025-01-15", [480, 480, 0, 480, 0, 0, 0]), 400);
        await Write(nora, HttpMethod.Post, "/api/absences",
            new Antrag("2025-01-01", "2025-01-02", "Ferien", ""), 400);

        Assert.AreEqual(720, Db.QuerySingle<int>("select toMin from entries where day='2025-01-31'"));
        Assert.AreEqual(1, Db.QuerySingle<int>("select count(*) from plans where owner=1"));
        Assert.AreEqual(0, Db.QuerySingle<int>("select count(*) from absences"));

        await Write(hr, HttpMethod.Post, AbschlussPfad, new Abschluss(Januar, false));
        await Write(nora, HttpMethod.Put, pfad, korrektur);
        var journal = await Get(nora, "/api/state?month=2025-01");
        Assert.IsFalse(journal.GetProperty("closed").GetBoolean());
        Assert.AreEqual(270, journal.GetProperty("summary").GetProperty("actual").GetInt32());
    }

    [TestMethod]
    public async Task ChronologieErzwingtLueckenlosenAbschlussUndUmgekehrtesOeffnen()
    {
        using var hr = await Login("hr");
        var januar = new Abschluss(Januar, true);
        var februar = new Abschluss("2025-02", true);

        await Write(hr, HttpMethod.Post, AbschlussPfad, februar, 400);
        Assert.AreEqual(0, Db.QuerySingle<int>("select count(*) from closings"));
        await Write(hr, HttpMethod.Post, AbschlussPfad, januar);
        await Write(hr, HttpMethod.Post, AbschlussPfad, januar, 400);
        await Write(hr, HttpMethod.Post, AbschlussPfad, februar);
        await Write(hr, HttpMethod.Post, AbschlussPfad, januar with { Closed = false }, 400);
        Assert.AreEqual(2, Db.QuerySingle<int>("select count(*) from closings where owner=1"));

        await Write(hr, HttpMethod.Post, AbschlussPfad, februar with { Closed = false });
        Assert.AreEqual(Januar, Db.QuerySingle<string>("select month from closings where owner=1"));
        await Write(hr, HttpMethod.Post, AbschlussPfad, januar with { Closed = false });
        await Write(hr, HttpMethod.Post, AbschlussPfad, januar with { Closed = false }, 400);
        Assert.AreEqual(0, Db.QuerySingle<int>("select count(*) from closings"));
    }
}
