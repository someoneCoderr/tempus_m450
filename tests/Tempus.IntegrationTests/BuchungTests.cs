using Tempus.Web;
using static System.Net.Http.HttpMethod;

namespace Tempus.IntegrationTests;

[TestClass]
public class BuchungTests : WebTest
{
    private static readonly Buchung Vormittag = new("2025-01-06", "08:00", "12:30", 30, 1, "Konzept");
    private const string State = "/api/state?month=2025-01";

    [TestMethod]
    public async Task Korrektur_AktualisiertMonatUndProjekt_UeberlebtNeustart_UndIstLoeschbar()
    {
        var nora = await Login("nora");
        var samira = await Login("samira");
        const string bericht = "/api/project-report?month=2025-01";
        await Write(nora, Post, "/api/entries", Vormittag);
        var state = await Get(nora, State);
        var entry = state.GetProperty("entries").EnumerateArray().Single();
        var id = entry.GetProperty("id").GetInt32();
        Assert.AreEqual("Kundenportal", entry.GetProperty("project").GetString());
        Assert.AreEqual("Konzept", entry.GetProperty("note").GetString());
        Assert.AreEqual(240, state.GetProperty("summary").GetProperty("actual").GetInt32());
        Assert.AreEqual(240, state.GetProperty("stats")[0].GetProperty("minutes").GetInt32());
        Assert.AreEqual(240, (await Get(samira, bericht)).GetProperty("gesamt").GetInt32());

        await Write(nora, Put, $"/api/entries/{id}", Vormittag with { To = "13:00", Note = "Review" });
        var neu = await Get(samira, bericht);
        Assert.AreEqual(270, neu.GetProperty("gesamt").GetInt32());
        var projekt = neu.GetProperty("projekte").EnumerateArray().Single();
        Assert.AreEqual(270, projekt.GetProperty("minuten").GetInt32());
        var person = projekt.GetProperty("beteiligte").EnumerateArray().Single();
        Assert.AreEqual(1, person.GetProperty("id").GetInt32());
        Assert.AreEqual(270, person.GetProperty("minuten").GetInt32());
        StopServer();
        await StartServer();
        nora = await Login("nora");
        state = await Get(nora, State);
        var saved = state.GetProperty("entries").EnumerateArray().Single();
        Assert.AreEqual(id, saved.GetProperty("id").GetInt32());
        Assert.AreEqual(480, saved.GetProperty("fromMin").GetInt32());
        Assert.AreEqual(780, saved.GetProperty("toMin").GetInt32());
        Assert.AreEqual(30, saved.GetProperty("pause").GetInt32());
        Assert.AreEqual("Review", saved.GetProperty("note").GetString());
        Assert.AreEqual(270, state.GetProperty("summary").GetProperty("actual").GetInt32());
        Assert.AreEqual(270, state.GetProperty("stats")[0].GetProperty("minutes").GetInt32());

        await Write(nora, Delete, $"/api/entries/{id}");
        state = await Get(nora, State);
        Assert.AreEqual(0, state.GetProperty("entries").GetArrayLength());
        Assert.AreEqual(0, state.GetProperty("stats").GetArrayLength());
        Assert.AreEqual(0, state.GetProperty("summary").GetProperty("actual").GetInt32());
        var audit = state.GetProperty("audit").EnumerateArray().ToArray();
        Assert.HasCount(3, audit);
        foreach (var item in audit)
        {
            Assert.AreEqual("Nora Keller", item.GetProperty("actor").GetString());
            Assert.IsFalse(string.IsNullOrEmpty(item.GetProperty("at").GetString()));
        }
        Assert.StartsWith("Arbeitszeit gelöscht", audit[0].GetProperty("action").GetString()!);
        Assert.Contains("korrigiert", audit[1].GetProperty("action").GetString()!);
        Assert.Contains("erfasst", audit[2].GetProperty("action").GetString()!);
    }

    [TestMethod]
    public async Task AngrenzendeIntervalleErlaubt_EineMinuteUeberschneidungOderEinschlussAbgewiesen()
    {
        var nora = await Login("nora");
        await Write(nora, Post, "/api/entries", Vormittag);
        var before = await Get(nora, State);
        foreach (var (from, to) in new[] { ("12:29","13:30"), ("07:00","08:01"), ("09:00","10:00"), ("07:00","14:00") })
            await Write(nora, Post, "/api/entries", Vormittag with { From = from, To = to, Pause = 0 }, 400);

        var after = await Get(nora, State);
        foreach (var field in new[] { "entries", "audit", "stats", "summary" })
            Assert.AreEqual(before.GetProperty(field).GetRawText(), after.GetProperty(field).GetRawText(), field);

        await Write(nora, Post, "/api/entries", Vormittag with { From = "12:30", To = "13:30", Pause = 0 });
        var state = await Get(nora, State);
        Assert.AreEqual(2, state.GetProperty("entries").GetArrayLength());
        Assert.AreEqual(300, state.GetProperty("stats")[0].GetProperty("minutes").GetInt32());
        Assert.AreEqual(300, state.GetProperty("summary").GetProperty("actual").GetInt32());
        Assert.AreEqual(2, state.GetProperty("audit").GetArrayLength());
    }
}
