# Nachweismatrix · Tempus 1.1.0

**Manuelle Testserie** Laut Anlage A sind 32 von 32 Fällen bestanden. TF-01–18 liefen am 26.11., TF-19–21 am 03.12., TF-22–32 am 10.12.2026. 23 Fälle lokal auf `009b57c`, neun auf g01 (22–28, 31–32, genauer Server-Build offen). TF-24 lief vor TF-23. Die neue [automatisierte Serie mit Auswahl, Methode und Ist](TEST_RESULTS.md) wird separat gezählt.

## Anforderungen

Bewertung für A/B und den neuen Lauf auf Ebene der fachlichen Regeln. **V** = im beschriebenen Umfang vollständig geprüft, **T** = teilweise, **F** = Abweichung, **–** = kein entsprechender Fall. V bezieht sich auf die geprüften Geschäftsabläufe. Es bedeutet keine vollständige Kombination aller Eingabewerte, Rollen und Monate. TF-Nummern sind die Schlüssel in A und die Dateipräfixe in B. **H** verweist ausschliesslich auf [historische Einzelresultate vom 19.12.](https://github.com/someoneCoderr/tempus_m450/blob/ba31767faf14bf4646f983966bdd4a8fb3579895/docs/testing/evidence/lauf.csv) derselben Produktbasis. Diese Belege bleiben erhalten, liegen aber ausserhalb des neuen Laufs. M verweist auf [offene Schritte](KNOWN_ISSUES.md).

| Anforderung | Bereits manuell getestet | Manueller Nachweis | Neuer Codetest | Noch offen | Grund |
|---|---|---|---|---|---|
| F01 **T** Buchungen | 01,03,12,23,24 | 4:00 → 4:30, Neustart, gelöscht, 5G | I01–02, A10, E2E-01 | Projekt- und Notizgrenzen im Kurzlauf | H BuchungTests, JournalTests prüfen ungültiges Projekt und 300/301 Zeichen |
| F02 **T** Zeitgrenzen | 02,04 | Ende vor Beginn und volle Pause mit Meldung | U01–02, I04, E2E-01 | Datumsbereich, Eintritt, Jetzt und negative Pause im Kurzlauf | H ZeitvalidierungTests, JournalTests, ArbeitszeitTests |
| F03 **V** Konflikte | 05,11,15,30,31 | Buchung, Absenz, Uhr und Abschluss sperren | I02, I06, P01 | – | Anschluss um 12:30 erlaubt, auch Konkurrenz geprüft |
| F04 **F** Stempeluhr | 13–15 | 11:59–12:02, Verwerfen, Konflikt | I03 rot | M450-01 beheben und nachtesten | Minutenwechsel unter 60 s. Doppelstart und volle Minute auch H StempeluhrTests |
| F05 **T** Tagesgrenze | – | TF-13 nur tagsüber | I04 | Manuelle Nachtteilung im Kurzlauf | Vorbereitete Uhr, echte Aufteilung. H JournalTests prüft Handbuchungen über Jahreswechsel |
| F06 **T** Journal | 01,03,13,24 | 240 min, Kundenportal 51:50 → 52:20, laufende Uhr | I01, E2E-01 | Saldoverlauf visuell abgleichen M2 | Filter geprüft, Summen allein belegen keine korrekte Kurve |
| F07 **T** Wochenplan | 06,17,18,20 | 60 %, über 40 h und vor Eintritt abgewiesen | I06 | Datierter Wechsel und Tagesgrenzen im Kurzlauf | H PensumTests |
| F08 **T** Zeitkonto | 06,19–21 | Freier Tag +4:00, Saldo −7:30 → −3:30, Stichtag | U03, I05, E2E-01 | Feiertag und Zukunft separat M2 | H PensumTests prüft Heute und Vorschau |
| F09 **T** Antrag | 07,16,21 | Beantragt, Konflikt, drei Arten | I05, A08 | Vor Eintritt und rückwärts M2 | Rückzug nur H AbwesenheitTests. Sichtbarer Button allein reicht nicht |
| F10 **T** Entscheid | 08–10,21 | Bewilligt und widerrufen | I05–06, A08 | Ablehnung und Arbeit/Uhr vor Bewilligung im Kurzlauf | H AbwesenheitTests. Eigenantrag HR direkt geprüft |
| F11 **T** Gutschrift | 07–10,21 | 16:00 bezahlt, 24:00 Soll, −8:00 Saldo | U04–06, I05 | Sabbatical im Kurzlauf | H GleitzeitTests und StundenberichtTests |
| F12 **T** Monatsauswertung | 01,03,06,08,21 | Arbeit 148:30 → 149:00, Saldo und Tageswerte | I01, I05, E2E-01 | Druck M3 | CSV mit 31 Tagen und Stichwerten geprüft |
| F13 **T** Abschluss | 30 | November geschlossen, Stand 88:20 bleibt | A08, I06–07, I09 | Laufender Monat, Uhr und offener Antrag im Kurzlauf | H MonatsabschlussTests. Oktober nur laut Ablauf |
| F14 **V** Wiederöffnung | – | TF-30 zeigt nur Schaltfläche | I06–07, I09 | – | Jüngster Monat zuerst, definitives Blatt sperrt, anschliessend korrigierbar |
| F15 **V** Projektsicht | 26,27 | Nur Kundenportal bzw. vier Serverprojekte | A05–07, I01, I10 | – | Rechte, Personen, leeres Projekt, Gesamtsumme und Korrektur geprüft |
| F16 **V** Leitung | – | TF-26 zeigt Sicht, keinen Wechsel | A09, I01, I10 | – | Eindeutigkeit, gültige Rolle, sofortiger Wechsel und Entzug in offenen Sitzungen |
| F17 **T** Protokoll | – | TF-28 belegt Journalzugriff | I01, A05–07, A10 | Grenze 50 im Kurzlauf | Akteur, Zeit und drei Aktionen geprüft. H JournalTests prüft letzte 50 und Zugriff |
| F18 **T** HR-Liste | 08,28,29 | Vorher-Liste, Journaleinsicht, Einzelzeile 88:20 | I05, E2E-01 | Ausdruck M3 | CSV 50 Personen. Eintritt und unbezahlte Minuten auch H StundenberichtTests |
| F19 **V** Grundlohn | 29 | 5’300 min zu CHF 30 ergeben 2’650 | U07–08, I05, I08 | – | Stunden inklusive Gutschrift, Rundung und Monatsbetrag mit CHF-Korrektur |
| F20 **T** Auszahlung | 29 | 2’650 + 20 − 35 = CHF 2’635 | U07, I05, I08–09 | Ungültige Geldwerte im Kurzlauf | H LohnTests prüft Betragsgrenzen, Dezimalstellen und negatives Ergebnis |
| F21 **T** Lohnblatt | 29 | Gespeicherter Entwurf | I05, I08–09 | Ausdruck/PDF M3 | Neuberechnung, Sperre und Öffnung geprüft |
| F22 **T** Konto | 20 | Mitarbeit, Beginn 01.12., 100 %, Vortrag 0 | – | Login- und Saldogrenzen im Kurzlauf | H KontenTests. Kontoanlage manuell abgedeckt |
| F23 **T** Zugang | 22,24 | HTTPS-Ablehnung und erneute Anmeldung | A04, E2E-01 | Falsches Altpasswort und Längengrenzen im Kurzlauf | H AuthentifizierungTests. A04 prüft zwei ungültige Sitzungen |
| Q01 **T** Sitzungen | 22,24 | Loginverhalten, keine Ablaufmessung | A01, A04 | Zwölf Stunden M5 | H prüft Cookies, Salze, Fehlversuche. Keine Abnahme der Ablaufzeit |
| Q02 **T** Serverschutz | 25–28 | Menüs und Datensicht der vier Rollen | A01–10, I10 | Herkunft, Host, Einbettung im Kurzlauf | H SchreibschutzTests ergänzt diese Fälle. Neue Negativtests prüfen auch no-store |
| Q03 **T** Bedienung | 02,04,05,17,22–25,30 | Meldungen, Status, echtes Smartphone | E2E-01 | Sprache und Tabellen M2 | B2/B6. Kein Seitenüberlauf bei 390 px schliesst internes Scrollen nicht aus |
| Q04 **T** Windows | 19 | Start mit dotnet run | WIN-01 | Ohne SDK offline M4 | Paket, Loopback und Ports belegt, Browserstart unterdrückt |
| Q05 **T** HTTPS | 22–24,28 | Demo gesperrt, 5G und PC jeweils 5:30 | – | Büro und Homeoffice M1 | Mobilfunk belegt. H HttpsTests ergänzt lokale Zertifikatsprüfung |
| Q06 **V** Konsistenz | 31,32 | Ein Konflikt zeitversetzt, drei Messungen | P01–03, I01–02, I04 | Leistungsabnahme separat M6 | Gemeinsamer Start, Abbruch, Integrität und Neustart. H StempeluhrTests ergänzt Rollback am zweiten Tag |
| Q07 **T** Demo und Sicherung | 19 | Lokaler Reset mit Vergleichswerten | WIN-01 | Vollzählung und Rücksicherung im Kurzlauf | H DatenbestandTests prüft 50 Personen, 3 Projekte, 1’896 Buchungen und Wiederherstellung |
| Q08 **T** Altbestand | – | Keine echte Altdatei | WebTest, Unit, WIN-01 | Migration M7 blockiert | Isolierte Starts und Core-Trennung geprüft. H nur simulierter Altbestand |

Damit haben **6 Anforderungen V, 24 T und eine F**. Keine Anforderung ist ganz ohne Beleg. Einzelne Teilprüfungen wie die echte Migration fehlen vollständig.

## Abgleich A/B

Alle 123 PNGs waren lesbar und wurden den Fällen inhaltlich zugeordnet. Drei Bilder mit Kontoeingaben (TF-20 und TF-22) wurden über gefilterte Texterkennung geprüft. Bei 121 von 123 Referenzen stimmt der Dateiname exakt. Zwei der passenden Namen in TF-08 zeigen jedoch ein anderes Stadium. In der Abgabekopie folgende Zuordnung ergänzen, die Originale erhalten.

| Referenz in A | Datei in B | Bildinhalt |
|---|---|---|
| TF-08_HR_Antrag_offen.png | TF-08.1_HR_Antrag_offen.png | Beantragt |
| TF-08_HR_Liste_vorher.png | TF-08_HR_Antrag_offen.png | HR-Liste vor Entscheid, 0 Gutschrift, −3:40 Differenz |
| TF-08_HR_Antrag_bewilligt.png | TF-08_HR_Liste_vorher.png | Bewilligt, Aktion Widerrufen |
| TF-23_PC_Ist_Uebersicht.png | TF-23_PC_Ist_Journal.png | PC-Übersicht mit 5:30 Arbeit, 64:00 Soll und −72:50 Saldo |

Bilder pro TF in Nummernfolge, jeweils acht Fälle pro Gruppe. Die übrigen Bilder tragen das passende Präfix. Bei TF-23 zeigt `Handy_Ist_Journal` die Übersicht und `Handy_Ist_Journal2` das Journal.

| 01–08 | 09–16 | 17–24 | 25–32 |
|---|---|---|---|
| 3, 4, 6, 4, 4, 7, 3, 5 | 3, 3, 4, 4, 3, 4, 4, 4 | 4, 3, 6, 3, 4, 2, 5, 10 | 2, 2, 2, 2, 3, 3, 4, 3 |

## Bewertungsraster · 30 Teilaspekte

M = manuell belegt, A = automatisiert, K = Kombination, T = teilweise, O = offen. Für die Konzeptkriterien bezeichnet M die dokumentierte Arbeit in Anlage C. Die Einstufung beschreibt verfügbares Belegmaterial. Über die Punkte entscheidet die Lehrperson.

| Kriterium | a | b | c |
|---|---|---|---|
| 1 Risiken | **M** C, R1–7 decken den Auftrag ab | **K** Folgen für Lohn, Daten und Zeit in C und [Risikoübersicht](README.md) | **K** P1–3 bestimmen Reihenfolge und Tiefe |
| 2 Ziele | **K** R1–7 → TZ-1–6 plus Mobilziel im README | **K** Sollwerte in A und I01/05, A01–10, P01–03 und M2 | **M** OF-1–6, B1–9 und Annahme TF-32 |
| 3 Methoden | **K** C Strategie und Zuordnung oben | **K** README begründet Geräteprüfung, HTTP, SQLite und Browser | **K** TF-01, U02, I02 für Normal-, Grenz- und Fehlerdaten |
| 4 Zeit | **K** TF-01/03 und E2E-01 erfassen und ändern | **T** TF-23 unterwegs, M1 Büro/Homeoffice offen | **K** TF-03/24 und I01 bestätigen Persistenz |
| 5 Abrechnung | **K** TF-03 und I01 Projekt und Monat +30 min | **K** TF-06 Teilsaldo +4 h, U03 +30 min | **K** TF-08/21 und I05 mit Gutschrift nachgerechnet |
| 6 Rollen | **K** Sollrechte und Konten im README sowie A | **K** TF-25–28, A05–09, I05 erlaubte Zugriffe | **A** A05–10 getrennte Sitzungen, Lesen und Ändern untersagt |
| 7 Eingaben | **K** TF-02/04/05, U02, I02 | **K** Ursache im Dialog TF-02/04 und E2E-01 | **K** TF-05 und I02 vorher/nachher |
| 8 Gleichzeitigkeit | **A** P01/02 definierte Aktionen mit Startsignal | **T** TF-32 misst gegen internes Soll, OF-3/M6 offen | **A** P01–03 Fehler, gezielter Abbruch, Endbestand |
| 9 Wiederholbarkeit | **K** Schritte und Soll in A und Skripten | **K** TF-19, WebTest und WIN-01 stellen den Stand wieder her | **T** [Befehle](README.md) und sauberer Kontrolllauf vorhanden, unabhängige Person M8 ausstehend |
| 10 Ergebnisse | **K** A und [Laufregister](TEST_RESULTS.md) mit Version, Ist und Status. Exakter Server-Build offen | **K** Bildabgleich, M450-01 zweimal reproduziert | **K** [Empfehlung](KNOWN_ISSUES.md) mit Befunden und Risiken |

**27 belegt, 3 teilweise (4b, 8b, 9c), 0 ohne jeden Nachweis.** Diese Einschätzung ist keine Punktzusage. Der fehlgeschlagene I03 belegt eine tatsächlich durchgeführte Fehlerprüfung.
