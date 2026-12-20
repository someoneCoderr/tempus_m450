# Lauf vom 20.12.2026 · test/m450-focused-suite

Tempus 1.1.0, Produkt `009b57c734c803caec9c251e35cf710875018091`. Der lokale Teststand wurde nach dem Hauptlauf als `ae0edceff14444496350b683907e796a4686ee3f` einschliesslich CI versioniert. Windows x64, .NET SDK 10.0.400, Runtime 10.0.11, MSTest 4.0.2. Browserlauf mit Node 24.13.0, playwright-core 1.63.0, Chromium 153.0.8010.12.

| Ausführung | Anzahl | Bestanden | Fehler | Übersprungen / blockiert |
|---|---:|---:|---:|---:|
| [Unit](../../tests/Tempus.Core.Tests) | 8 | 8 | 0 | 0 / 0 |
| [HTTP-API](../../tests/Tempus.Api.Tests) | 10 | 10 | 0 | 0 / 0 |
| [Integration](../../tests/Tempus.IntegrationTests) ohne P01–03 | 10 | 9 | 1 | 0 / 0 |
| [Parallelität und Abbruch](../../tests/Tempus.IntegrationTests/ParallelitaetTests.cs) im Integrationsprojekt | 3 | 3 | 0 | 0 / 0 |
| [Browser](../../tests/e2e/journal.test.cjs) | 1 | 1 | 0 | 0 / 0 |
| [Windows](../../tests/windows/Portable.Tests.ps1) | 1 | 1 | 0 | 0 / 0 |
| **Neue Serie** | **33** | **32** | **1** | **0 / 0** |

Beim Kürzen des Parallelitätstests fehlte zunächst die Variable für die HTTP-Antwort (CS0103). Im Test korrigiert. Anschliessend waren Restore und Release-Build erfolgreich, 0 Warnungen und 0 Fehler. MSTest 01:44:22–01:46:01 MEZ, **30/31 bestanden, Exitcode 1** wegen [M450-01](KNOWN_ISSUES.md). Die beiden Zusatzskripte endeten mit 0. Der Kontrolllauf mit den CI-Befehlen aus einem frischen Git-Export von `ae0edce` bestätigte von 01:47:06 bis 01:48:01 MEZ dieselben 31 Einzelresultate. Keine Mehrfachzählung. GitHub Actions selbst wurde nicht ausgelöst.

Lokale Originalprotokolle unter `artifacts/focused-20261220-0145/` (TRX in `trx/` und `clean/trx/`, Browser- und Windows-Log daneben). Neue Bild- und CSV-Belege unter `artifacts/e2e/run-RLNPKm/`. Die Rohdaten bleiben ausserhalb von Git. Die lokale Abgabebeilage `artifacts/Tempus-M450-Focused-Nachweise-20261220.zip` enthält das Laufregister, die Protokolle mit bereinigten Rechnernamen und Pfaden sowie die neuen Browserbelege. SHA-256 der Demo vor und nach den Läufen `02102128CBAA8FF66C06A6CCB0C6441907B4FBCB725721C9085C9F34C70415E0`.

## Auswahl und Einzelresultate

Je Zeile eine Ausführung. **Alle Zeilen ausser I03 bestanden**. Die letzte Spalte nennt den zusätzlichen Prüfzweck und den festgestellten Wert. TF verweist auf die nächstliegende manuelle Prüfung. Die Kürzel beziehen sich auf die Methoden im [Quellstand ba31767](https://github.com/someoneCoderr/tempus_m450/tree/ba31767faf14bf4646f983966bdd4a8fb3579895/tests). „+“ markiert zusätzliche Assertions, Pfeile führen vom alten zum neuen Methodenanfang. Vorangestellte Klassennamen zeigen die Quelle verschobener Testfälle. Die übrigen Fälle wurden gezielt übernommen. Mehrere Zeilen derselben Methode sind einzeln gezählte Datenzeilen.

| ID und Fall | Bezug | TF | Quelle und Anpassung | Geprüftes Ergebnis |
|---|---|---|---|---|
| U01 Nettozeit | F02 | 01 | `Netto_ZiehtPause` → `Netto_VonAcht` | Eine Referenzrechnung mit 30 min Pause ergibt 240 min. |
| U02 Pausengrenze | F02 | 04 | `Netto_WeistNegative` → `Netto_Pause` | Exakte Gleichheit 270/270 löst Fachfehler aus. |
| U03 Teilzeittag | F08 | 06 | `OhneAbsenz_Wertet` → `Teilzeittag` | Bei 240 min Soll und 270 min Arbeit bleiben +30 min. |
| U04 Krankheit | F11 | 21 | `BewilligteAbsenz_Erhaelt` → `BewilligteAbsenz_Bestimmt` | Ohne Stichtagseinfluss 480 Soll, 480 Gutschrift, Differenz 0. |
| U05 Unbezahlt | F11 | 10 | `BewilligteAbsenz_Erhaelt` → `BewilligteAbsenz_Bestimmt` | Der Plan bleibt 480, Soll und Differenz sind 0. |
| U06 Gleitzeitabbau | F11 | 21 | `BewilligteAbsenz_Erhaelt` → `BewilligteAbsenz_Bestimmt` | Bei gleichem Plan bleibt Soll 480, Differenz −480. |
| U07 Fünf Abzüge | F19/20 | 29 | `Stundenlohn_Acht` | Alle fünf Abzüge zusammen ergeben 35. CHF 240 + 20 − 35 = 225. |
| U08 Halber Rappen | F19 | 29 | `Stundenlohn_RundetErst` → `Stundenlohn_RundetHalben` | 30 min zu CHF 30.01 ergeben gerundet 15.01. |
| A01 Ohne Sitzung | Q01/02 | – | SchreibschutzTests.`OhneGueltigeSitzung` | GET und POST liefern 401 und no-store, Bestand und Audit leer. |
| A02 Header fehlt | Q02 | – | SchreibschutzTests.`FalscherSchreibschutz` | 403 ohne Eintrag. Mit X-Tempus 1 gelingt dieselbe Buchung. |
| A03 Header 0 | Q02 | – | SchreibschutzTests.`FalscherSchreibschutz` | Der blosse Header genügt nicht. 403, erst gültiger Wert schreibt. |
| A04 Passwortwechsel | F23/Q01 | 24 | `Passwortwechsel_Entwertet` | Zwei Sitzungen und altes Passwort gesperrt, neues Passwort und Luca gültig. |
| A05 Mitarbeit | F15/17/Q02 | 25 | + `OhnePersonalrechte_Nur` | Nur Nora sichtbar. Fremdjournal, Stunden, Lohn und Bericht liefern 403. |
| A06 Projektleitung | F15/Q02 | 26 | + `Bericht_Begrenzt` | Samira sieht nur Projekt 1 mit 60 min und keine HR-Daten. |
| A07 Entwicklungsleitung | F15/Q02 | 27 | + `Bericht_Begrenzt` | Jonas sieht 3 Projekte mit 60/120/0 min, Summe 180. Keine HR-Daten. |
| A08 Eigener HR-Antrag | F10/13/Q02 | 08,28 | `Hr_DarfEigenen` | HR erhält zweimal 403. Nur Admin bewilligt und schliesst hier ab. |
| A09 Projekt anlegen | F16/Q02 | 28 | KontenTests.`Admin_LegtEindeutiges` | HR gesperrt, Admin erfolgreich. Dublette und falsche Leitungsrolle abgewiesen. |
| A10 Fremde Buchung | F01/Q02 | 25 | SchreibschutzTests.`FremdeBuchung` | PUT und DELETE liefern 400. Lucas Intervall, Eigentümer und Audit bleiben erhalten. |
| I01 Korrektur und Neustart | F01/06/12/15/17 | 01,03,12,24 | + `Korrektur_Aktualisiert` | Monat und Leitungsbericht 240 → 270 min. Neustart erhält Korrektur, Löschen ergibt 0. Drei Audit-Einträge. |
| I02 Intervallgrenze | F03 | 05 | + `AngrenzendeIntervalle` | Überlappung um 1 min und Einschluss abgewiesen, vier Bestandsfelder unverändert. Anschluss ab 12:30 ergibt 300 min. |
| I03 Mindestdauer | F04 | 13 | + `Unter60Sekunden` | **Fehlgeschlagen** nach höchstens 29,495 s. HTTP 204, Uhr entfernt, eine Buchung. Soll 400, Uhr bleibt, keine Buchung. |
| I04 Tageswechsel | F05 | 13 | `Mitternacht_Nur` | Vorbereiteter Start 23:30. Pause beim Stopp abgewiesen, ohne Pause zwei Abschnitte. Nachtrag 5 min ergibt 25 min am ersten Tag. |
| I05 Bewilligung und Entwurf | F10/11/18–21 | 08,21,29 | + `Abnahmebeispiel_450` | 450 + 30 bezahlt, HR-Saldo −30 → 0. Nach erneutem Speichern CHF 210 → 225 netto. |
| I06 Bearbeitungssperre | F07/13/14 | 30 | + `AbschlussSperrt` | Buchung, Plan und Absenz gesperrt. Nach Öffnen Korrektur auf 270 min möglich. |
| I07 Reihenfolge | F13/14 | 30 | `ChronologieErzwingt` | Erst Januar, dann Februar schliessen. Nur umgekehrt öffnen. |
| I08 Monatslohn | F19–21 | 29 | `Monatslohn_Bleibt` | Bei 0 min nach Neustart CHF 5’000.65 − 100.45 + 20 − 35 = 4’885.20 einschliesslich gespeicherter Positionen. |
| I09 Definitives Blatt | F14/21 | 29,30 | + `DefinitivesBlatt` | Offen abgewiesen, geschlossen CHF 225 geschützt. Erst Blatt, dann Monat öffnen. Neuer Entwurf CHF 305. |
| I10 Leitungswechsel | F15/16 | 26 | `WechselUndEntfernung` | Projekt 1 wechselt von Samira zu Mara und entfällt danach ohne neues Login. |
| P01 Konflikt | Q06/F03 | 31 | `ZweiSitzungenMit` | Zwei Sitzungen derselben Person. Einmal 204, einmal 400, genau eine passende Summe und Audit-Zeile. |
| P02 Zwei Personen | Q06 | 31,32 | `ZweiPersonenSpeichern` | Zweimal 204. Nach Neustart 240 min für Nora und 60 für Luca. |
| P03 Abbruch | Q06 | 32 | `AbbruchBei` | Unvollständigen POST abbrechen. Nur Original und Folgeeintrag, zwei Audit-Einträge, SQLite-Integrität ok. |
| E2E-01 Journal bis HR | F06/12/18/Q03 | 01,03,23,24,28 | `journal.test.cjs` | Reload, ungültiges Ende, Korrektur, Filter, Rollenwechsel und CSV mit 31 Tagen bzw. 50 Personen. Beide Ansichten zeigen 4:30. |
| WIN-01 Windows-Starter | Q04/07 | 19 | `Portable.Tests.ps1` | Drei lokale Starts, dynamischer und fester Port, geänderter Zugang bleibt erhalten, Reset mit 22 Oktoberbuchungen. |

## Getrennte Zusatzbelege

- **Anlage A** dokumentiert 32 bestandene manuelle Fälle. TF-13 prüfte 3 Minuten. Der Stopp nach weniger als 60 Sekunden über einen Minutenwechsel war darin nicht enthalten. TF-31 speicherte ungefähr zwei Minuten versetzt. TF-32 ergab mit drei Sitzungen 123/140/120 ms Ladezeit bei je fünf Antworten mit HTTP 200. Alle lagen unter der internen Annahme von 2 s.
- **Archiv vom 19.12.** Der [grosse Testbranch](https://github.com/someoneCoderr/tempus_m450/blob/ba31767faf14bf4646f983966bdd4a8fb3579895/docs/testing/TEST_RESULTS.md) erfasste 98 Unit-, 47 API- und 55 Integrationsfälle plus zwei Skripte. 201 von 202 bestanden. Die dortige Messung mit 50 zuvor angemeldeten Personen ergab lokal p95 von 156,82 ms für POST und 29,54 ms für GET, jeweils ohne unerwartete Fehler. Das Lastprofil ist keine vereinbarte Leistungsabnahme. Diese alten Läufe zählen nicht zur neuen Statistik.
