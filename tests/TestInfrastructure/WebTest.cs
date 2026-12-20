using System.Diagnostics;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text.Json;
using Dapper;
using Microsoft.Data.Sqlite;
using Tempus.Web;

[assembly: DoNotParallelize]

namespace Tempus.Tests;

/// <summary>Jeder Test bekommt einen eigenen Kestrel-Prozess, Port und Datenordner.</summary>
[TestClass]
public abstract class WebTest
{
    private readonly List<HttpClient> clients = [];
    private DirectoryInfo? directory;
    private Process? server;
    private Uri address = null!;
    protected SqliteConnection Db { get; private set; } = null!;
    protected static string Password { get; } = Convert.ToHexString(RandomNumberGenerator.GetBytes(16));
    private static readonly string Hash = Datenbank.Hash(Password);

    [TestInitialize]
    public async Task SetUp()
    {
        directory = Directory.CreateTempSubdirectory("Tempus-M450-");
        var file = Path.Combine(directory.FullName, "tempus.sqlite3");
        File.Copy(Path.Combine(AppContext.BaseDirectory, "Demodaten", "tempus.sqlite3"), file);
        Db = new SqliteConnection(new SqliteConnectionStringBuilder
        {
            DataSource = file, Pooling = false, ForeignKeys = true, Mode = SqliteOpenMode.ReadWrite
        }.ToString());
        Db.Open();
        Db.Execute("""
            delete from entries;
            delete from absences;
            delete from closings;
            delete from timers;
            delete from payroll;
            delete from audit;
            update people set start='2025-01-01', opening=0, hash=@hash;
            update plans set since='2025-01-01';
            """, new { hash = Hash });
        await StartServer();
    }

    protected async Task StartServer()
    {
        var info = new ProcessStartInfo("dotnet")
        {
            WorkingDirectory = AppContext.BaseDirectory,
            UseShellExecute = false, CreateNoWindow = true,
            RedirectStandardOutput = true, RedirectStandardError = true,
            ArgumentList = { "Tempus.dll", "--DataDir", directory!.FullName, "--Port", "0", "--NoBrowser", "true" }
        };
        info.Environment.Remove("FreigabeUrl");
        info.Environment.Remove("TEMPUS_PFX_PASSWORT");
        server = Process.Start(info) ?? throw new InvalidOperationException("Tempus startet nicht.");
        server.ErrorDataReceived += (_, e) => { if (e.Data != null) Console.Error.WriteLine(e.Data); };
        server.BeginErrorReadLine();
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        while (await server.StandardOutput.ReadLineAsync(timeout.Token) is { } line)
        {
            if (!line.StartsWith("http://127.0.0.1:", StringComparison.Ordinal)) continue;
            address = new Uri(line);
            _ = server.StandardOutput.ReadToEndAsync();
            return;
        }
        Assert.Fail("Tempus hat keine lokale Adresse gemeldet.");
    }

    protected void StopServer()
    {
        if (server == null) return;
        if (!server.HasExited) server.Kill(entireProcessTree: true);
        server.WaitForExit();
        server.Dispose();
        server = null;
    }

    protected HttpClient Client()
    {
        var client = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false, UseProxy = false })
            { BaseAddress = address };
        client.DefaultRequestHeaders.Add("X-Tempus", "1");
        clients.Add(client);
        return client;
    }

    protected async Task<HttpClient> Login(string login)
    {
        var client = Client();
        await Write(client, HttpMethod.Post, "/api/login", new Anmeldung(login, Password));
        return client;
    }

    protected static async Task<JsonElement> Get(HttpClient client, string path)
    {
        using var response = await client.GetAsync(path);
        Assert.AreEqual(200, (int)response.StatusCode, path);
        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }

    protected static async Task Write(HttpClient client, HttpMethod method, string path,
        object? body = null, int expected = 204)
    {
        using var request = new HttpRequestMessage(method, path);
        if (body != null) request.Content = JsonContent.Create(body);
        using var response = await client.SendAsync(request);
        Assert.AreEqual(expected, (int)response.StatusCode,
            $"{method} {path} {await response.Content.ReadAsStringAsync()}");
    }

    [TestCleanup]
    public void CleanUp()
    {
        foreach (var client in clients) client.Dispose();
        StopServer();
        Db?.Dispose();
        directory?.Delete(recursive: true);
    }
}
