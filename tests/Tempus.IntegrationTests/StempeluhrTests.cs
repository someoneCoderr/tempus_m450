using System.Net.Http.Json;
using Dapper;
using Tempus.Web;
using static System.Net.Http.HttpMethod;

namespace Tempus.IntegrationTests;

[TestClass]
public class StempeluhrTests : WebTest
{
    private const string Stop = "/api/timer/stop";

    [TestMethod, TestCategory("Echtzeit")]
    public async Task Unter60Sekunden_AuchBeiMinutenwechsel_KeineBuchung()
    {
        var nora = await Login("nora");
        // Realer Start in der zweiten Minutenhälfte, Stopp nach dem Minutenwechsel.
        var now = DateTime.Now;
        if (now.Second < 30 || now.Second > 54)
        {
            var target = now.AddSeconds(now.Second < 30 ? 30 - now.Second : 90 - now.Second);
            await Task.Delay(target - now);
        }
        var stopwatch = System.Diagnostics.Stopwatch.StartNew();
        await Write(nora, Post, "/api/timer/start", new UhrStart(1, "Grenze"));
        var start = DateTime.Now;
        var timer = Db.QuerySingle<Zeit>("select * from timers");
        Assert.AreEqual((start.ToString("yyyy-MM-dd"), start.Hour * 60 + start.Minute),
            (timer.Day, timer.FromMin), "Minutenwechsel bereits während des Starts.");
        var boundary = start.Date.AddMinutes(start.Hour * 60 + start.Minute + 1);
        var wait = boundary.AddMilliseconds(200) - DateTime.Now;
        if (wait > TimeSpan.Zero) await Task.Delay(wait);
        Assert.IsTrue(DateTime.Now >= boundary, "Stopp vor dem Minutenwechsel.");
        using var result = await nora.PostAsJsonAsync(Stop, new UhrStopp(0));
        stopwatch.Stop();
        var actual = ((int)result.StatusCode, Db.ExecuteScalar<int>("select count(*) from timers"),
            Db.ExecuteScalar<int>("select count(*) from entries"));
        Console.WriteLine($"Start {start:HH:mm:ss.fff}, Dauer bis Antwort {stopwatch.Elapsed.TotalSeconds:F3} s. " +
                          $"(HTTP, laufende Uhren, Buchungen) = {actual}");
        if (stopwatch.Elapsed >= TimeSpan.FromMinutes(1))
            Assert.Inconclusive("Zeitfenster auf diesem Host verpasst.");
        Assert.AreEqual((400, 1, 0), actual, "F04 verlangt mindestens eine volle Minute.");
    }

    private static async Task AbstandZurMinutengrenze()
    {
        var now = DateTime.Now;
        if (now.Second >= 55) await Task.Delay(TimeSpan.FromSeconds(60 - now.Second));
    }

    // Nur den gespeicherten Start in der Testkopie zurückdatieren. Tempus bestimmt das Ende.
    private void LaufendeUhr(DateTime day, int minute) =>
        Db.Execute("insert into timers values(1,@day,@minute,1,'Nacht')",
            new { day = day.ToString("yyyy-MM-dd"), minute });

    [TestMethod]
    public async Task Mitternacht_NurOhnePause_ZweiTage_PauseDanachKorrigierbar()
    {
        var nora = await Login("nora");
        await AbstandZurMinutengrenze();
        var now = DateTime.Now;
        int end = now.Hour * 60 + now.Minute;
        // Bei genau 00:00 ist der heutige Abschnitt leer. Dann zwei volle Datumssegmente vorbereiten.
        var first = now.Date.AddDays(end == 0 ? -2 : -1);
        LaufendeUhr(first, 1410);
        await Write(nora, Post, Stop, new UhrStopp(5), 400);
        Assert.AreEqual(0, Db.ExecuteScalar<int>("select count(*) from entries"));
        await Write(nora, Post, Stop, new UhrStopp(0));
        var rows = Db.Query<Zeit>("select * from entries order by day").ToArray();
        Assert.HasCount(2, rows);
        Assert.AreEqual(first.ToString("yyyy-MM-dd"), rows[0].Day);
        Assert.AreEqual((1410, 1440), (rows[0].FromMin, rows[0].ToMin));
        Assert.AreEqual(first.AddDays(1).ToString("yyyy-MM-dd"), rows[1].Day);
        Assert.AreEqual((0, end == 0 ? 1440 : end), (rows[1].FromMin, rows[1].ToMin));
        foreach (var row in rows) Assert.AreEqual((1, "Nacht", 0), (row.ProjectId, row.Note, row.Pause));
        Assert.AreEqual(0, Db.ExecuteScalar<int>("select count(*) from timers"));
        await Write(nora, Put, $"/api/entries/{rows[0].Id}", new Buchung(rows[0].Day, "23:30", "24:00", 5, 1, "Nacht"));
        Assert.AreEqual(25, Db.ExecuteScalar<int>("select toMin-fromMin-pause from entries order by day limit 1"));
    }
}
