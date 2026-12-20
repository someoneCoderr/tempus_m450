const { test } = require("node:test");
const assert = require("node:assert/strict");
const { DatabaseSync } = require("node:sqlite");
const { pbkdf2Sync, randomBytes } = require("node:crypto");
const { spawn } = require("node:child_process");
const { createInterface } = require("node:readline");
const { copyFile, mkdir, mkdtemp, readFile, rm, writeFile } = require("node:fs/promises");
const { tmpdir } = require("node:os");
const path = require("node:path");
const { chromium } = require("playwright-core");

const root = path.resolve(__dirname, "../..");
const dll = path.join(root, "Tempus.Web/bin", process.env.TEMPUS_BUILD || "Debug", "net10.0/Tempus.dll");

async function prepareData(folder) {
  const file = path.join(folder, "tempus.sqlite3");
  await copyFile(path.join(root, "Demodaten/tempus.sqlite3"), file);
  const db = new DatabaseSync(file);
  const password = randomBytes(20).toString("hex");
  try {
    db.exec(`
      DELETE FROM entries;
      DELETE FROM timers;
      DELETE FROM absences;
      DELETE FROM closings;
      DELETE FROM payroll;
      DELETE FROM audit;
      UPDATE people SET start='2025-01-01', opening=0;
      UPDATE plans SET since='2025-01-01';
    `);
    // Gleiches Speicherformat wie Datenbank.Hash, nur in der temporären Kopie.
    const salt = randomBytes(16);
    const key = pbkdf2Sync(password, salt, 210000, 32, "sha256");
    const hash = salt.toString("base64") + "." + key.toString("base64");
    db.prepare("UPDATE people SET hash=?").run(hash);
    return password;
  } finally {
    db.close();
  }
}

function ready(server) {
  // Kestrel gibt die Adresse erst nach dem erfolgreichen Start bekannt.
  return new Promise((resolve, reject) => {
    const lines = createInterface({ input: server.stdout });
    const timer = setTimeout(() => reject(new Error("Timeout beim Tempus-Start")), 60000);
    server.once("error", reject);
    server.once("close", code => {
      clearTimeout(timer);
      reject(new Error("Tempus vorzeitig beendet (Code " + code + ")"));
    });
    lines.on("line", line => {
      if (/^http:\/\/127\.0\.0\.1:\d+$/.test(line)) {
        clearTimeout(timer);
        resolve(line);
      }
    });
  });
}

test("E2E-01 | Nora erfasst und korrigiert Zeit, HR sieht dieselben Stunden", async t => {
  const data = await mkdtemp(path.join(tmpdir(), "tempus-e2e-"));
  const results = path.join(root, "artifacts/e2e");
  let server, browser;
  try {
    const password = await prepareData(data);
    await mkdir(results, { recursive: true });
    const out = await mkdtemp(path.join(results, "run-"));
    t.diagnostic("Nachweise " + path.relative(root, out));

    server = spawn("dotnet", [dll, "--DataDir", data, "--Port=0", "--NoBrowser=true", "--FreigabeUrl="],
      { windowsHide: true, stdio: ["ignore", "pipe", "inherit"] });
    const url = await ready(server);
    browser = await chromium.launch();
    t.diagnostic("Chromium " + browser.version() + " / Node " + process.version);
    const page = await browser.newPage({ locale: "de-CH", viewport: { width: 1440, height: 960 } });
    page.setDefaultTimeout(15000);
    const errors = [];
    page.on("pageerror", error => errors.push(error.message));
    const button = name => page.getByRole("button", { name, exact: true });
    const capture = file => page.screenshot({ path: path.join(out, file) });
    const dialog = page.getByRole("dialog");

    async function login(user, role) {
      await page.getByLabel("Benutzername").fill(user);
      await page.getByLabel("Passwort", { exact: true }).fill(password);
      await button("Anmelden").click();
      assert.equal(await page.locator(".account small").innerText(), role);
    }
    async function logout() {
      await button("Abmelden").click();
      await page.getByLabel("Benutzername").waitFor();
      assert.equal(await page.locator(".account").count(), 0);
    }
    async function january(tab) {
      // Nach einem Reload wählt Tempus wieder den aktuellen Monat.
      await page.locator("#month").fill("2025-01");
      await page.locator(".heading .eyebrow", { hasText: /Januar 2025/ }).waitFor();
      await button(tab).click();
      await page.getByRole("heading", { name: tab, exact: true }).waitFor();
    }
    async function entry(end, net) {
      const rows = page.locator("#view tbody tr");
      await rows.getByText(net, { exact: true }).waitFor();
      assert.equal(await rows.count(), 1);
      assert.deepEqual((await rows.locator("td").allTextContents()).slice(0, 7),
        ["06.01.2025", "Kundenportal", "08:00", end, "30 min", net, "E2E-01"]);
    }
    async function csv(label, filename, count) {
      const download = page.waitForEvent("download");
      await button(label).click();
      const file = await download;
      assert.equal(file.suggestedFilename(), filename);
      const target = path.join(out, filename);
      await file.saveAs(target);
      const text = await readFile(target, "utf8");
      assert.equal(text[0], "\uFEFF", "UTF-8-BOM fehlt");
      const lines = text.slice(1).split("\r\n");
      assert.equal(lines.length, count + 1);
      return lines;
    }

    await page.goto(url);
    await login("nora", "Mitarbeit");
    for (const name of ["Personalbüro", "Projektstunden", "Verwaltung"])
      assert.equal(await button(name).count(), 0, name);
    await january("Arbeitszeiten");
    await button("Zeit erfassen").click();
    await dialog.getByLabel("Arbeitstag").fill("2025-01-06");
    await dialog.getByLabel("Projekt").selectOption({ label: "Kundenportal" });
    await dialog.getByLabel("Beginn").fill("08:00");
    await dialog.getByLabel("Ende").fill("12:30");
    await dialog.getByLabel("Pause in Minuten").fill("30");
    await dialog.getByLabel("Bemerkung").fill("E2E-01");
    await button("Speichern").click();
    await entry("12:30", "4:00");

    await page.reload();
    await january("Arbeitszeiten");
    await entry("12:30", "4:00");
    await capture("01-buchung.png");
    await page.setViewportSize({ width: 390, height: 844 });
    const overflow = await page.evaluate(() => document.documentElement.scrollWidth - innerWidth);
    assert.ok(overflow <= 0, "Seitlicher Überlauf der Seite in Pixeln: " + overflow);
    await button("Ändern").click();
    await dialog.getByLabel("Ende").fill("08:00");
    await button("Speichern").click();
    await dialog.getByRole("alert").waitFor();
    assert.match(await dialog.getByRole("alert").innerText(), /Ende muss am selben Tag nach dem Beginn liegen/);
    await capture("02-validierung-mobil.png");
    await dialog.getByLabel("Ende").fill("13:00");
    await button("Speichern").click();
    await entry("13:00", "4:30");

    await page.reload();
    await january("Arbeitszeiten");
    await entry("13:00", "4:30");
    await page.getByText("4:30", { exact: true }).scrollIntoViewIfNeeded();
    await capture("03-korrektur-mobil.png");
    await page.setViewportSize({ width: 1440, height: 960 });
    await button("Monatsauswertung").click();
    const days = await csv("CSV exportieren", "Tempus-nora-2025-01.csv", 31);
    // 6. Januar = vierter Solltag, 270 - 4 × 480 = -1650 Minuten.
    assert.equal(days[6], '"Nora Keller";"2025-01";"2025-01-06";"";"480";"270";"0";"-210";"-1650"');
    assert.equal(days[31], '"Nora Keller";"2025-01";"2025-01-31";"";"480";"0";"0";"-480";"-10770"');
    await capture("04-monatsauswertung.png");

    // TC-Z08: Nicht passende Filter blenden die einzelne Buchung aus.
    await button("Arbeitszeiten").click();
    const project = page.getByLabel("Projektfilter");
    const date = page.getByLabel("Arbeitstag");
    const empty = page.getByText("Keine Buchungen für diese Auswahl.");
    await project.selectOption({ label: "Interne Weiterbildung" });
    await empty.waitFor();
    await project.selectOption({ label: "Kundenportal" });
    await entry("13:00", "4:30");
    await date.fill("2025-01-07");
    await empty.waitFor();
    await button("Filter löschen").click();
    assert.equal(await project.inputValue(), "");
    assert.equal(await date.inputValue(), "");
    await entry("13:00", "4:30");
    await project.selectOption({ label: "Kundenportal" });
    await date.fill("2025-01-06");
    await entry("13:00", "4:30");
    await capture("05-filter-nora.png");
    await logout();

    await login("hr", "HR");
    await button("Arbeitszeiten").click();
    assert.equal(await page.getByText("E2E-01", { exact: true }).count(), 0);
    // Kontowechsel: Filterzustand protokollieren, solange die Reset-Regel offen ist.
    await capture("06-filter-hr.png");
    const observed = {
      monat: await page.locator("#month").inputValue(),
      projektfilter: await project.locator("option:checked").innerText(),
      arbeitstag: await date.inputValue()
    };
    await button("Zeit erfassen").click();
    observed.vorbelegung = await dialog.getByLabel("Arbeitstag").inputValue();
    await capture("07-vorbelegung-hr.png");
    await button("Abbrechen").click();
    await writeFile(path.join(out, "filterwechsel.json"), JSON.stringify(observed, null, 2));
    t.diagnostic("Filter nach Wechsel auf HR " + JSON.stringify(observed));
    await button("Filter löschen").click();
    await january("Personalbüro");
    const row = page.getByRole("row").filter({ hasText: "Nora Keller" });
    assert.deepEqual(await row.locator("td").allTextContents(),
      ["Nora Keller", "4:30", "184:00", "0:00", "0:00", "−179:30", "−179:30", "Offen"]);
    const staff = await csv("Stundenliste als CSV", "HR-Stunden-2025-01.csv", 50);
    assert.ok(staff.includes('"2025-01";"Nora Keller";"270";"11040";"0";"0";"-10770";"-10770";"Offen"'));
    await row.scrollIntoViewIfNeeded();
    await capture("08-stundenliste-hr.png");
    await logout();
    assert.deepEqual(errors, [], "Unbehandelte JavaScript-Fehler");
  } finally {
    try {
      await browser?.close();
    } finally {
      if (server?.pid && server.exitCode === null && server.signalCode === null) {
        const closed = new Promise(resolve => server.once("close", resolve));
        server.kill();
        await closed;
      }
      await rm(data, { recursive: true, force: true, maxRetries: 5 });
    }
  }
});
