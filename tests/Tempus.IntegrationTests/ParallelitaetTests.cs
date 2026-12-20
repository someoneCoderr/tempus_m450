using System.Net.Http.Json;
using System.Text;
using Dapper;
using Tempus.Web;

namespace Tempus.IntegrationTests;

[TestClass]
public class ParallelitaetTests : WebTest
{
    private static readonly Buchung A = new("2025-01-06", "08:00", "12:30", 30, 1, "A");
    private static readonly Buchung B = new("2025-01-06", "10:00", "11:00", 0, 2, "B");

    // Erst freigeben, wenn alle Aufrufer auf dasselbe Startsignal warten.
    private static async Task<T[]> Gleichzeitig<T>(IEnumerable<Func<Task<T>>> actions)
    {
        var signal = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var tasks = actions.Select(async action =>
        {
            await signal.Task;
            return await action();
        }).ToArray();
        signal.SetResult();
        return await Task.WhenAll(tasks);
    }

    private static async Task<int> Speichern(HttpClient client, Buchung entry)
    {
        using var response = await client.PostAsJsonAsync("/api/entries", entry);
        return (int)response.StatusCode;
    }

    [TestMethod]
    public async Task ZweiSitzungenMitUeberschneidung_GenauEineBuchungMitPassenderProjektsumme()
    {
        var first = await Login("nora");
        var second = await Login("nora");
        var result = await Gleichzeitig<int>([() => Speichern(first, A), () => Speichern(second, B)]);
        CollectionAssert.AreEquivalent(new[] { 204, 400 }, result);
        var winner = result[0] == 204 ? A : B;
        var state = await Get(first, "/api/state?month=2025-01");
        var entry = state.GetProperty("entries").EnumerateArray().Single();
        Assert.AreEqual(winner.Note, entry.GetProperty("note").GetString());
        Assert.AreEqual(winner.ProjectId, entry.GetProperty("projectId").GetInt32());
        int minutes = winner == A ? 240 : 60;
        Assert.AreEqual(minutes, state.GetProperty("stats").EnumerateArray().Single().GetProperty("minutes").GetInt32());
        Assert.AreEqual(minutes, state.GetProperty("summary").GetProperty("actual").GetInt32());
        Assert.AreEqual(1, Db.ExecuteScalar<int>("select count(*) from audit"));
    }

    [TestMethod]
    public async Task ZweiPersonenSpeichernParallel_BeideBuchungenBleibenNachNeustartErhalten()
    {
        var nora = await Login("nora");
        var luca = await Login("luca");
        var result = await Gleichzeitig<int>([() => Speichern(nora, A), () => Speichern(luca, B)]);
        CollectionAssert.AreEqual(new[] { 204, 204 }, result);
        StopServer();
        await StartServer();
        var rows = Db.Query<string>("select owner||':'||note||':'||(toMin-fromMin-pause) from entries order by owner");
        CollectionAssert.AreEqual(new[] { "1:A:240", "2:B:60" }, rows.ToArray());
        Assert.AreEqual(2, Db.ExecuteScalar<int>("select count(*) from audit"));
    }

    [TestMethod]
    public async Task AbbruchBeiUnvollstaendigemBody_KeineTeildaten_FolgezugriffMoeglich()
    {
        var nora = await Login("nora");
        await Write(nora, HttpMethod.Post, "/api/entries", A);
        using var cancellation = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        using var body = new Teilinhalt();
        var request = nora.PostAsync("/api/entries", body, cancellation.Token);
        await body.Sent.Task.WaitAsync(cancellation.Token);
        cancellation.Cancel();
        await Assert.ThrowsAsync<OperationCanceledException>(async () => { using var response = await request; });
        await Write(nora, HttpMethod.Post, "/api/entries", B with { Day = "2025-01-07" });
        CollectionAssert.AreEqual(new[] { "A", "B" }, Db.Query<string>("select note from entries order by day").ToArray());
        Assert.AreEqual(2, Db.ExecuteScalar<int>("select count(*) from audit"));
        Assert.AreEqual("ok", Db.QuerySingle<string>("pragma integrity_check"));
    }

    private sealed class Teilinhalt : HttpContent
    {
        public TaskCompletionSource Sent { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public Teilinhalt() => Headers.ContentType = new("application/json");
        protected override bool TryComputeLength(out long length) { length = 0; return false; }
        protected override Task SerializeToStreamAsync(Stream stream, System.Net.TransportContext? context) =>
            throw new NotSupportedException("Abbruchsignal wird benötigt.");
        protected override async Task SerializeToStreamAsync(Stream stream, System.Net.TransportContext? context,
            CancellationToken token)
        {
            await stream.WriteAsync(Encoding.UTF8.GetBytes("{\"day\":\"2025-01-08\","), token);
            await stream.FlushAsync(token);
            Sent.TrySetResult();
            await Task.Delay(Timeout.Infinite, token);
        }
    }
}
