# Tempus 1.1.0 · M450

Die 32 manuellen Fälle bleiben die Grundlage. Die [33 ausgewählten Prüfungen](TEST_RESULTS.md) ergänzen sie vor allem bei Rollenrechten auf dem Server, Berechnungen, Zustandswechseln und gleichzeitigen Schreibzugriffen. 31 laufen mit MSTest, je ein zusätzlicher Ablauf prüft den Browser und den Windows-Starter. [Anforderungen und Bewertungsraster](TEST_MATRIX.md) · [Befunde und offene Prüfungen](KNOWN_ISSUES.md)

## Ausführen im Repository-Stamm

.NET 10 SDK, NuGet-Zugang oder befüllter Paketcache, beschreibbares Temp-Verzeichnis und freie Loopback-Ports genügen für MSTest. Bei jedem Lauf ein neues Ergebnisverzeichnis verwenden.

```powershell
dotnet restore Tempus.sln
dotnet build Tempus.sln -c Release
dotnet test Tempus.sln -c Release --no-build --logger trx --results-directory "artifacts/lauf-$(Get-Date -Format yyyyMMdd-HHmmss)"
```

Bei unverändertem Tempus 1.1.0 endet der Lauf wegen **M450-01 mit Exitcode 1**. Den Test einzeln mit `dotnet test tests/Tempus.IntegrationTests -c Release --filter FullyQualifiedName~Unter60Sekunden` wiederholen. Die [GitHub Action](../../.github/workflows/tests.yml) läuft bei Push und Pull Request auf Windows, lässt Fehler sichtbar und lädt die TRX-Dateien auch bei Fehlern hoch. Die zwei folgenden Prüfungen werden separat lokal ausgeführt.

```powershell
# Einmalig mit Node.js 24 und npm
npm.cmd --prefix tests/e2e ci
npm.cmd --prefix tests/e2e run browser

# Nach dem Release-Build
$env:TEMPUS_BUILD = 'Release'
npm.cmd --prefix tests/e2e test
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\tests\windows\Portable.Tests.ps1
```

E2E-01 braucht Chromium und schreibt Screenshots, CSV und Filterwerte nach `artifacts/e2e/run-*`. WIN-01 braucht Windows x64 mit SDK und Runtime-Paketen für den einmaligen Publish. Der Starter läuft ohne Browserfenster. Der Test auf einem Offline-Rechner ohne SDK steht separat aus.

## Testdaten und Methoden

- [WebTest](../../tests/TestInfrastructure/WebTest.cs) kopiert die Demo pro Fall. Buchungen, Anträge, Abschlüsse, Uhren, Lohnblätter und Audit sind leer. Eintritt und Planbeginn sind grundsätzlich am 01.01.2025, Vortrag 0. I05 setzt einen eigenen Wochenplan. Jeder Test startet Kestrel auf einem freien lokalen Port. Die Fixture schliesst Clients, Prozess und SQLite und entfernt die Kopie. E2E nutzt einen eigenen Reset, WIN die unveränderte Demo in einem temporären Ordner. Kennwörter werden für Tests erzeugt oder zum lokalen Erststart aus der vorhandenen Demoanleitung gelesen.
- **P1 · R1/R2 → TZ-2/3** Falsche Saldi und Löhne betreffen die Auszahlung. MSTest prüft feste Minuten- und CHF-Werte. Die Integration prüft zusätzlich Speicherung und Sperren. **R3 → TZ-4** Wegen Datenschutz prüfen getrennte HTTP-Sitzungen Antwort und Datenbank. `nora` und `luca` bearbeiten eigene Zeiten, `samira` und `mara` sehen zugewiesene Projekte, `jonas` alle Projekte ohne HR-Rechte. `hr` bearbeitet fremde Personaldaten, `admin` verwaltet Projekte und entscheidet über HR-Eigenanträge.
- **P1 · R4 → TZ-1** Falsche Zeiten verfälschen alle Berichte. Dauer und Neustart werden direkt geprüft. **P2 · R5/R6 → TZ-5/6** Gegen Fehlbuchungen prüfen wir Meldung, Bestand, synchron freigegebene Requests und Abbruch. **P3 · R7 → mobile Ergänzung zu TZ-1** TF-23 belegt echte Gerätenutzung. Falsche Vorbelegungen oder verdeckte Werte können Eingaben verfälschen. Playwright prüft denselben Buchungsablauf bei zwei Breiten, Lesbarkeit bleibt eine Geräteprüfung.

## Anlagen ausserhalb von Git

A · `Testfallkatalog_Protokoll_Arbeitszeiten_fertig.docx` enthält Schritte, Soll, Ist und Status. B · `Screenshots Tests 1.zip` gehört unverändert dazu. C · Das verlinkte `Testkonzept_Tempus.docx` (Entwurf 0.4, ohne Namenszusatz „(1)“) bleibt das zentrale Konzept. Massgeblich sind ausserdem `Pflichtenheft Tempus.pdf` und `Aufgabenstellung und Bewertungsraster.pdf`, S. 4–5.

**Für die Word-Fassung** Versionshistorie ergänzen, die [Bildzuordnung](TEST_MATRIX.md) beilegen und Testumfang, Methoden, Umgebung und Termine auf den tatsächlich erreichten Stand bringen. NZ-3 (Mitternacht) und die Fachfälle von NZ-5 (Wiederöffnung, Lohn und CSV) sind jetzt ausgeführt. NZ-2 bleibt teilweise offen, NZ-4 ist blockiert und zu NZ-6 existiert eine historische Messung. In den Abschlusskriterien A1 nach manueller Serie und neuen Prüfungen trennen, A2 „0 Fehler“ streichen, A3 bis zur Korrektur und zum Nachtest offen lassen und A4 nach Übernahme der [Empfehlung](KNOWN_ISSUES.md) aktualisieren. Platzhalter und alte Terminaussagen prüfen. Alte Protokolle unverändert archivieren.
