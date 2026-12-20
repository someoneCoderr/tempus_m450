using System.Text.Json;
using Tempus.Web;

namespace Tempus.IntegrationTests;

[TestClass]
public sealed class ProjektberichtTests : WebTest
{
    const string Januar = "/api/project-report?month=2025-01";
    const string Leitung = "/api/projects/1/lead";

    [TestMethod]
    public async Task WechselUndEntfernung_DerProjektleitungWirkenSofortInBestehendenSitzungen()
    {
        using var samira = await Login("samira");
        using var mara = await Login("mara");
        using var admin = await Login("admin");
        await PruefeAuswahl(samira, 1);
        await PruefeAuswahl(mara, 2, 3);

        await Write(admin, HttpMethod.Put, Leitung, new Leitungswechsel(6));

        await PruefeAuswahl(samira);
        await PruefeAuswahl(mara, 1, 2, 3);
        Assert.AreEqual("Mara Vogel", Projekt(await Get(mara, Januar), 1).GetProperty("leitung").GetString());

        await Write(admin, HttpMethod.Put, Leitung, new Leitungswechsel(null));
        await PruefeAuswahl(mara, 2, 3);
        await PruefeAuswahl(samira);
        var ohneLeitung = Projekt(await Get(admin, Januar), 1);
        Assert.AreEqual(JsonValueKind.Null, ohneLeitung.GetProperty("leitung").ValueKind);
        Assert.AreEqual(0, ohneLeitung.GetProperty("minuten").GetInt32());
    }

    static JsonElement Projekt(JsonElement bericht, int id) =>
        bericht.GetProperty("projekte").EnumerateArray().Single(p => p.GetProperty("id").GetInt32() == id);

    async Task PruefeAuswahl(HttpClient client, params int[] ids)
    {
        var projekte = (await Get(client, Januar)).GetProperty("projekte");
        CollectionAssert.AreEquivalent(ids, projekte.EnumerateArray().Select(p => p.GetProperty("id").GetInt32()).ToArray());
    }
}
