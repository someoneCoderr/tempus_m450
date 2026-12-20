# Befunde und Abschlussarbeiten

## M450-01 · Stopp vor einer vollen Minute erzeugt eine Buchung

**Bestätigter Produktfehler, offen, hohe Priorität** wegen fehlerhafter Zeit- und möglicher Lohnsummen. Betroffen sind F04 und [Journal.Start/Stop](../../Tempus.Web/Journal.cs#L140). TF-13 hat den regulären Dreiminutenfall korrekt dokumentiert.

1. [I03](../../tests/Tempus.IntegrationTests/StempeluhrTests.cs) als `nora` starten, Projekt 1 in leerer Kopie. Der Test startet die Uhr in Sekunde 30–54 und verifiziert die gespeicherte Startminute.
2. Direkt nach dem Minutenwechsel mit Pause 0 stoppen. Die monotone Stoppuhr misst vom Senden des Starts bis zum Empfang der Stoppantwort. Der Messwert ist eine Obergrenze für die tatsächliche Laufzeit.
3. **Soll** unter 60 s HTTP 400, eine laufende Uhr, null Buchungen. **Ist** jeweils HTTP 204, null Uhren und eine Buchung. Startantwort um 01:45:30.833 mit höchstens 29,495 s Laufzeit. Im sauberen Kontrolllauf um 01:47:33.659 mit höchstens 26,677 s.

Die Anwendung speichert Tag und ganze Startminute und vergleicht beim Stopp nur die Minutenwerte. Eine mögliche Korrektur wäre ein zusätzlicher exakter Startzeitpunkt und eine Prüfung der tatsächlich verstrichenen Zeit vor dem Buchen. Danach 59 und 60 Sekunden sowie Mitternacht mit kontrollierbarer Zeitquelle nachtesten. Der Produktcode blieb unverändert. Die Prüfung verwendet die reale Uhr. Bei einem Zeitfenster von mindestens 60 s durch Host-Verzögerung meldet sie „Inconclusive“. Dann unverändert wiederholen.

## Beobachtungen aus Anlage A

| ID | Einordnung und Konsequenz |
|---|---|
| B1 | Fachfrage OF-1. Planfreier Samstag erhöht gemäss F08 den Saldo. Warnpflicht nicht festgelegt. |
| B2 | Bedienung. Sammelmeldung bei ungültigem Wochenplan. Einzelne verletzte Regel deutlicher benennen. |
| B3 | Fachfrage OF-2. Keine erneute Bewilligung nach Widerruf. F10 beschreibt Entscheidungen über offene Anträge. |
| B4 | Testgrenze. Tagessoll und Vorschau hängen vom Stichtag ab. Datum, Eintritt und Vortrag bei Wiederholung mitführen. |
| B5 | Offene Frage OF-4. HTTPS-Meldung erwähnt das Demopasswort. [Program.cs](../../Tempus.Web/Program.cs) prüft die Eingabe vor dem Kontovergleich. Daraus folgt kein Nachweis über das Passwort eines bestimmten Kontos. |
| B6 | Bedienung OF-5. Englische Datumsanzeige und horizontal scrollbare Tabellen am Smartphone, bei TF-24 auch im schmalen PC-Journal. Gerätesprache und Lesbarkeit nachprüfen. |
| B7 | Umgebung OF-6. g01 weicht von der lokalen Demo ab. Build und Reset mit Betreuung festhalten. |
| B8 | Umgebung. g01 enthielt zusätzlich „Fixture persistence A“. Vier Projekte im Serverbild und drei in der Demo sind getrennte Ausgangslagen. |
| B9 | Testgrenze. TF-31 speicherte rund zwei Minuten zeitversetzt. P01/02 geben zwei Requests gemeinsam frei. Der genaue Verarbeitungszeitpunkt auf dem Server bleibt dem Scheduler überlassen. |

**Zusätzliche Beobachtung aus E2E-01** Nach Nora → Abmelden → HR zeigt die Auswahl Dezember 2026. Der Projektfilter zeigt weiterhin Kundenportal. Arbeitstag und Vorbelegung im neuen Dialog bleiben beim 06.01.2025. Noras Buchung ist im eigenen HR-Journal nicht sichtbar. Risiko einer Fehleingabe, gewünschtes Zurücksetzen klären.

## Noch manuell zu prüfen

Alle folgenden Nachweise sind offen oder nur teilweise vorhanden. Pro Nachtest Datum, Person, Build, Datenstand, Schritte, Soll, Ist, Status und Bild/Protokoll als Ergänzung zu A erfassen. Nur freigegebene Testkopien und Testkonten verwenden.

| ID / Zuständig | Ablauf und Soll | Fehlender Beleg |
|---|---|---|
| M1 Silas und Leon | Auf derselben HTTPS-Testinstanz im Büro 08:00–12:30 mit 30 min Pause buchen. Im Homeoffice auf 13:00 ändern. Über Mobilfunk neu anmelden und 4:30 für dieselbe ID bzw. eindeutige Notiz prüfen. Lokalen Zugriff und gültiges Zertifikat mitprüfen. | Build/Reset g01 klären. TF-23 belegt 5G, Büro und Homeoffice getrennt mit Ort, Zeit und Screenshots ausweisen. |
| M2 Leon | Auf einem zweiten echten Gerät Sprache de-CH, Person, Monat, Status, Navigation, Datumsfelder und alle Tabellenspalten kontrollieren. Bei leerem Startsaldo am ersten Solltag mit 480 Soll und 270 Arbeit muss der Saldo −3:30 anzeigen. Plan auch am Feiertag prüfen, künftiges Soll nur in Vorschau. Antrag vor Eintritt und mit Ende vor Beginn je ohne neue Zeile abweisen. | Screenshots mit Gerätemodell und Sprache, Scrollbedarf festhalten. TF-23 bleibt gültig. |
| M3 Andreas | Monat, HR-Liste und Lohnblatt aus einer Testkopie drucken oder als PDF speichern. Person, Monat und alle Zeilen mit der Ansicht vergleichen. Für TF-29 88:20 und CHF 2’635 netto, keine abgeschnittenen Beträge. | Drei lesbare Ausgaben, CSV ersetzt keinen Druck. |
| M4 Andreas | Portables Paket auf Windows x64 ohne SDK, offline und als Standardbenutzer in beschreibbarem Ordner starten. Standardbrowser und Loopback prüfen. Testbuchung speichern, beenden, Datenordner sichern und aus einer Kopie neu starten. Gleiche Buchung nachweisen. | Sauberes Zielgerät und Paket. WIN-01 prüft den Starter auf dem Entwicklungsrechner. |
| M5 Silas | In stabiler Testinstanz mit derselben Sitzung kurz vor und nach zwölf Stunden geschützte Daten lesen. Vorher Zugriff, nach Ablauf erneute Anmeldung nötig. Keine Cookies dokumentieren. | Reale Laufzeit und Zeitstempel fehlen. |
| M6 Silas und Andreas | Vorab Personenanzahl, Operationen, Messpunkt, Dauer, Kennzahl und Grenzwert vereinbaren. Gleiche Aktionen gemeinsam starten. Zeit, Fehler, Abbrüche und gespeicherte Summen mit Soll vergleichen. | **Blockiert** bis OF-3 geklärt ist. TF-32 und lokale 50er-Messung sind Stichproben. |
| M7 Andreas | Gesicherte Kopie einer echten Vorgängerversion mit Referenzjournal und Testzugang zweimal öffnen. Gleiche Buchungen und Anmeldung, Teamleitung wird Projektleitung, Zuweisung durch Admin prüfen. | **Blockiert** bis eine echte Altdatei samt Referenzstand vorliegt. |
| M8 Zweite Person | Frischen Checkout mit README ausführen, 33 Ergebnisse mit dem Register vergleichen. TF-01/03 auf zurückgesetzter Kopie wiederholen. 240 → 270 min und entsprechender Summenzuwachs. Bei anderem Stichtag Differenzen vergleichen. | Kürzel, Zeit, Ausgangsstand, Abweichungen und unabhängiges Protokoll. |

## Einführungsempfehlung

Für die beaufsichtigte Schulvorführung kann die Gruppe Zeiten manuell erfassen. Vor produktiver Lohnabrechnung M450-01 beheben und nachtesten oder die Stempeluhr bis dahin verbindlich aus dem Einsatz nehmen. Für den vorgesehenen Betrieb zusätzlich Standorte, Offline-Paket, Zugangsablauf und Leistungsprofil bestätigen. Bei einer Übernahme bestehender Daten zuerst die Migration an einer Sicherung prüfen. Keine uneingeschränkte Freigabe.
