# Survival Sandbox – Projektplan und Entscheidungsprotokoll

Stand: 26.12.2026 · Etappe 1 offen. [Technischer Waldtest](waldtest.md) für Etappe 2, getrennt vom [lokalen Grafiktest](grafiktest.md). Noch keine Survival-Abnahme. Werkbank, Lagerfeuer mit Brennstoff, Tag und Nacht, Speer, Bogen mit fallenden Pfeilen und zugabhängiger Reichweite, Jagdpistole mit fliegender Kugel, Spielerkampf, Blut, die Rehjagd samt Wildschweinen und Hasen, ein Server-Weltspeicher und die Steinaufrüstung fertiger Holzwände und Fundamente sind im Waldtest spielbar.

## Grundlage

- Projekt unter `Game/`, nicht im Workspace-Stamm. Das [Bild](reference/compound-yard.jpg) ist eine Blickwinkelreferenz, kein freigegebenes Spiel-Asset.
- Windows-Rechner: Ryzen 9 3900X, RTX 2080 Ti, 64 GiB RAM. Blender 5.2.3 LTS per Kommandozeile gestartet (`--version`); Python und Git vorhanden. .NET-Runtime 6.0.11, kein separates .NET SDK, keine von `vswhere` erkannte Visual-Studio-Instanz.
- Lokal bestätigt: Unity Hub, Unity 6000.7.1f1, Win64-Player (Mono) und Windows Dedicated Server Build Support (Mono und IL2CPP).

## Fest vorgegeben

Eigenständiges PvPvE-Survival in einer persistenten, aus einem Seed erzeugten Waldwelt. Unity 6/C#, Client und separater autoritativer Dedicated Server, zunächst lokaler Dateispeicher auf dem Server. Keine sicheren Zonen. Leerer Start, Hunger ab Spawn, Essen heilt nicht. Exklusives Baurecht je Flagge, erst Bauplan, dann Material, später Upgrade am selben Objekt. Keine externe Übertragung von Projektdateien oder kostenpflichtigen Dienste ohne Freigabe.

**Änderung vom 20.12.2026:** Wald statt Wasser begrenzt die Welt auf allen Seiten. Die Insel- und Strandvorgaben im ursprünglichen Auftrag sind damit überholt. Der Techniktest startet auf einer Lichtung; bis zu den Schlafstellen erfolgt der Respawn zufällig in ihrer Nähe. Binnengewässer sind eine separate Frage.

## Beschluss vom 21.12.2026 – Inventarlayout

- Handrezepte und die geöffnete Truhe stehen über dem Inventar. Die Truhe nutzt zwei Reihen mit je zehn Plätzen, passend zu den Inventarspalten. Die Hotbar bleibt unten.

## Beschluss vom 20.12.2026 – Funde unter fertigen Bauteilen

- Lose Funde und abgelegte Stapel auf der Grundfläche eines fertigen Bauteils werden zerstört. Das gilt für Fundamente, Wände, Feuer, Truhe und Schlafsack. Der unfertige Plan lässt sie liegen. Bäume und Felsen sperren den Bauplatz weiterhin. Todesbeutel bleiben erhalten und liegen auf einem neuen Fundament.

## Beschlüsse vom 20.12.2026 – 6 Tag und Nacht

- Ein Zyklus dauert 40 Minuten Tag und 20 Minuten Nacht. Die Weltzeit läuft ab Serverstart. Der Start liegt im vollen Tag; wer später beitritt, kommt in die aktuelle Phase. Dämmerung und Morgengrauen dauern je 90 Sekunden.
- Nachts gilt die halbe Sichtweite für lose Gegenstände und Figuren. Gelände und Gebäude bleiben sichtbar. Licht am Ziel genügt: Was im Radius eines Feuers oder einer Fackel liegt, bleibt bis zur Tagessicht erkennbar.
- Die Blickrichtung blendet keine Figuren und kein loses Loot aus. Die Blickdrehung ist auf 210°/s begrenzt. Figuren und loses Loot blenden ein und aus. Nur Gebäude verdecken sie. Der Server filtert vor der Übertragung. Der eigene Todesbeutel behält den Richtungsmarker.
- Eine Fackel kostet 1 Ast + 1 Faser, Stapel bis 5, und leuchtet nur ausgerüstet in der Hotbar. Testwerte: Feuer 12 m, Fackel 8 m. Ein Holz brennt 60 Sekunden. Kochen und die Werkbank sind im Waldtest spielbar.

## Beschluss vom 21.12.2026 – Wand mit Tür- oder Fensteraussparung

- Im Rohbau stehen neben der Holzwand die **Wand mit Türaussparung** und die **Wand mit Fensteraussparung**. Beide lassen sich auf eine freie Fundamentkante setzen oder über eine fertige Holzwand legen. Eine fertige Öffnungswand lässt sich wieder durch eine Holzwand ersetzen. Der Umbau behält Kante, Raum und Dach.
- Tür, Glasscheibe und Fenstergitter bleiben Einsätze unter **Türen & Fenster**. Aussägen und Verschließen entfallen als eigene Aktionen.

## Beschlüsse vom 20.12.2026 – 5.5 Wandöffnungen und Einsätze

- Das separate Eingangsbauteil aus 5.2 entfällt. Jede Wand kostet 3 Holz. Erst nach Fertigstellung schneidet der Besitzer kostenlos eine mittige Tür- oder Fensteröffnung aus. Der Rahmen bleibt Teil der Wand und trägt weiterhin das Dach.
- Tür, Glasscheibe oder Fenstergitter anschließend kostenlos einsetzen. Einsätze lassen sich wieder ausbauen. Eine leere Öffnung für 1 Holz verschließen. Eine Einraumhütte mit Fahne und Tür kostet jetzt 19 Holz und 3 Fasern.

## Beschlüsse vom 20.12.2026 – 5.4 Geschosse und Treppen

- Vier Geschosse einschließlich Erdgeschoss. Das kostenlose Dach jedes geschlossenen Raums ist der Boden der nächsten Etage. Räume darüber werden separat gebaut; keine automatische Kopie der Wände. Über dem vierten Geschoss endet der Ausbau.
- Ecktreppe, gerade Innentreppe und Außentreppe kosten jeweils 5 Holz. Der Einbau erfolgt über einen drehbaren Plan. Erst die Fertigstellung öffnet die Decke. Die Kamera folgt der Höhe und blendet darüberliegende Etagen aus.

## Beschlüsse vom 20.12.2026 – 5.2 Fahnenfundament und Holzbau

- Das erste Fundament und die mittige Fahne bilden **einen** 4 × 4 m großen Plan für 7 Holz + 3 Fasern. Er setzt keine bestehende Baufläche voraus. Erst der abgeschlossene Plan gewährt das Baurecht. Die 2,45 m hohe Fahne bleibt unter dem Dach. Baupläne und Platzierungsvorschauen sind leicht transparent.
- Weitere Fundamente kosten je 5 Holz und können auch freistehend im Raster der Fahne gesetzt werden. Gemeinsame Kanten bleiben wahlweise offen oder tragen genau eine Wand (3 Holz) bzw. einen Eingang mit Tür (5 Holz). Türbedienung nur durch den Besitzer. Noch kein Abriss fertiger Teile.
- Ein geschlossener Ring einschließlich fertiger Türrahmen erzeugt das Flachdach automatisch und **ohne zusätzliche Kosten**, auch über mehreren Feldern. Das ersetzt die Dachkosten vom 19.12. Die Einraumhütte auf dem Fahnenfundament kostet einschließlich Fahne 21 Holz + 3 Fasern, dazu 3 Holz + 4 Stein für die Feuerstelle.
- Testregeln: Alle Ecken eines Fundaments müssen in die Baufläche passen. Für die erste Ebene gilt die Höhe des Fahnenfundaments. Im Raum werden Decke und kameraseitige Wände ausgeblendet bzw. abgesenkt.

## Beschlüsse vom 20.12.2026 – Basisbau, erster Durchgang

- Zunächst Flagge, Baurechte, Baupläne und Lagerfeuer. Die Hütte folgt getrennt. Noch kein Verfall oder dauerhafter Besitz über einen Serverneustart hinweg.
- **B** öffnet die Bauauswahl ohne Bauwerkzeug. Der Eigentümer sieht seine Baufläche nur im Baumodus. **F** zahlt alle passenden Materialien bis zum tatsächlichen Restbedarf ein. Teilmengen genügen.
- Bei Abbruch des eigenen Plans oder einem verlorenen Flaggenkonflikt wird das komplette eingezahlte Material am Plan für alle aufhebbar abgelegt, unabhängig vom freien Inventarplatz.
- Testwerte: 15 m Reichweite zum Setzen eines Bauplans, 5 m zum Bezahlen, Abbrechen und Benutzen, 45° Drehschritte, mindestens 1,6 m Abstand zwischen Bauplätzen. Der Mittelpunkt des Feuers entscheidet über die Zugehörigkeit zur quadratischen Baufläche mit 30 m Halbkante. Die Verbindungskennung bleibt über den Tod erhalten, ein neuer Spieler übernimmt keine Besitzrechte eines freigewordenen Testplatzes.
- Eine Flagge darf weder in der eigenen noch in einer fremden fertigen Baufläche gesetzt werden. Steht beim Abschluss einer Flagge bereits ein anderer Plan in diesem Bereich, entfällt der Plan und das eingezahlte Material liegt am Bauplatz. Abstand und Anzahl der Fahnenfundamente: Beschluss vom 27.12.2026.

## Beschlüsse vom 20.12.2026 – Herstellung und Abbau

- Die Handrezepte stehen über dem Inventar. Die Herstellung hat einen kurzen Fortschrittsbalken und läuft in Bewegung mit offenem und geschlossenem Inventar weiter.
- An Felsen und Bäumen Linksklick für mehrere Schläge halten. Der Treffer entsteht durch Kollision des Schlags in Blickrichtung. Kein Abbaubalken. Pro erfolgreichem Treffer ein Stück Material ins Inventar; der restliche Vorrat bleibt für alle erhalten. Kein Werkzeugverschleiß.
- Testwerte: ein Auftrag zur Zeit, Stiel 1,5 s, Steinwerkzeug 2 s, Spitzhacke und Axt je 3 s. Zutaten und Ergebnis werden bei Abschluss gemeinsam verbucht. Der Tod beendet einen laufenden Auftrag. Ein Fels liefert vier Stein, ein Baum fünf Holz. Eine Holzwurzel liefert mit der Axt ein Holz. Keine Auffüllung während der Sitzung.

## Beschlüsse vom 20.12.2026 – Hunger nur bei Bewegung

- Sättigung sinkt nur, solange die Figur läuft. Stehenbleiben, Umschauen und AFK verbrauchen keine Sättigung. Bei leerer Sättigung gilt dasselbe für den Hungerschaden. Die 30 Minuten gelten als Bewegungszeit.

## Beschlüsse vom 20.12.2026 – Überleben im Waldtest

- Volle Sättigung reicht **30 statt 20 Minuten**. Eine Waldbeere gibt drei Minuten zurück, ein Steinpilz vier Minuten, maximal bis voll. Essen heilt nicht. Nahrung in die Hotbar legen und die Platzzahl drücken; Q/E bleiben zum Lehnen. Unten links stehen Gesundheit, Sättigung und Ausdauer übereinander.
- Bei Tod bleiben alle Gegenstände zehn Minuten lang in einem öffentlich plünderbaren Beutel. Nur der Besitzer sieht Richtung und Entfernung auch außerhalb des Bildes. Enter startet in derselben Sitzung mit 25 % Sättigung und leerem Inventar an einem zufälligen freien Punkt nahe der Lichtung.
- Testwerte, keine endgültigen Beschlüsse: 120 Sekunden Hungerschaden bei voller Gesundheit, Radius 4–6 m für den Respawn, 25 % Ausdauer zum erneuten Sprint nach Erschöpfung. Sitzungsende, Wiederverbindung und spätere Schlafstellen bleiben offen.

Die Werte aus dem Auftrag sind konfigurierbare Startwerte. 50 gleichzeitige Spieler sind ein späteres Prüfziel, keine Kapazitätszusage.

## Beschlüsse vom 18.12.2026 – erste Runde

1. **Quellen:** Auftrag und Bild, ohne weiteres Referenzkonzept.
2. **Plattform:** Windows x64 mit Maus und Tastatur, Windows Dedicated Server. Ersttest lokal mit zwei Clients und einem separaten Serverprozess. Lokale Platzhalter für die erste Abnahme.
3. **Editor:** Der Nutzer installiert und aktiviert Unity selbst. Danach prüfen wir den tatsächlichen Patch und die Module.
4. **Erste Spielabnahme:** vollständiger zweistündiger PvPvE-Einstieg. Die erste Nacht allein genügt nicht. Frühere Builds sind technische Prüfstände.
5. **Einstieg:** Aus zwei losen Steinen ein Steinwerkzeug herstellen, damit einen Ast für die Spitzhacke bearbeiten. Keine direkt aus losem Startmaterial herstellbare Spitzhacke.

## Beschlüsse vom 19.12.2026 – Einstieg, Bauen und Physik

- **Werkzeug:** Das Steinwerkzeug bleibt nach der Bearbeitung erhalten. 1 Ast ergibt 1 Stiel. Die Spitzhacke kostet 1 Stiel, 2 weitere lose Steine und 2 Fasern. Für die Axt rechnet der Test mit dem vorgeschlagenen Startwert von 3 abgebauten Steinen, 1 Stiel und 1 Faser.
- **Flagge:** Auch die erste Flagge beginnt als Plan, ohne bestehenden eigenen Baukreis. Startpreis 2 Holz + 3 Fasern. Der Plan reserviert kein Gebiet. Bei Fertigstellung prüft der Server den Radius erneut und erteilt erst dann den Anspruch. Bei zwischenzeitlicher Überschneidung mit einem fremden Anspruch wird das Material zurückgegeben (Rückgabeweg am 20.12. festgelegt).
- **Feuer:** Plan nur im eigenen Flaggenkreis, 4 abgebaute Steine + 3 Holz. Unterwegs Licht durch eine tragbare Fackel; gekocht wird im Lager.
- **Raum:** Ein geschlossener Wandring auf Fundamenten oder Böden bildet einen Raum. Tür- und Fensterrahmen zählen zum Ring. Die Dachkosten sind im Raumbudget enthalten. Sobald der Raum geschlossen und vollständig bezahlt ist, entsteht automatisch das Flachdach. Keine separate Dachaktion. Nachts kann normal weitergebaut werden.
- **Holzhütte als Prüffall:** 5 Holz für das Fundament, 3 × 3 für Wände, 5 für Eingang mit Tür und 5 für das Flachdach, insgesamt 24 Holz. Das ist ein Kostenbeispiel für eine Bodenfläche, kein Zwang zu vorgefertigten Räumen.
- **Zweiter Tag:** Lager ausbauen, ein Bauteil verbessern und Vorräte für die zweite Nacht sichern. Eine Nexus-Konfrontation ist kein Pflichtziel für den Spieler. Der separate Test für Nexus und PvPvE bleibt bestehen.
- **Physik:** Eingebaute GameObject-Physik (PhysX) mit CharacterController. Kein zusätzliches DOTS-Paket Unity Physics.

## Materialprüfung ohne Unity

Im Projektordner mit Python 3.11, ohne weitere Pakete:

```powershell
python -B tools/startkette.py --spieler 2
python -B tools/startkette.py --spieler 2 --einrichtung
python -B -m unittest discover -s tools -p test_startkette.py -v
```

[Startkette](../tools/startkette.py) prüft eine feste Reihenfolge ab leerem Inventar. `ROUTE` enthält Verbräuche und Voraussetzungen, `ABBAU` die benötigten Werkzeuge, `HUETTE` das Raumbudget. Stein kommt von den größeren aufhebbaren Prop-Steinen und vom Felsabbau. Bei Änderungen die erwarteten Werte in den [Tests](../tools/test_startkette.py) abgleichen.

Pro Lager mit Werkzeugen, Hütte und Feuer: 11 Stein, 2 Äste, 6 Fasern und 22 Holz. Mit `--einrichtung` kommen je Lager 5 Holz für die Truhe sowie 2 Holz und 6 Fasern für den Schlafsack hinzu. Zwei eingerichtete Lager brauchen zusammen 22 Stein, 4 Äste, 24 Fasern und 58 Holz. Ohne Bank, Brennstoff, Fackel und Nahrung. Der Test setzt verfügbare Ressourcen und zwei konfliktfreie Bauplätze voraus. Er prüft keine reale Insel, Wandgeometrie, Bauzeit, Inventargröße oder Servertransaktionen.

## Lokaler Grafiktest – 19.12.2026

Der Nutzer hat den lokalen Test mit Animpic Lite, Wald, Holzhütte, Feuer und Industriehof freigegeben. Kein Kauf, kein Upload. Der Test nutzt den tatsächlich installierten Editor 6000.7.1f1 statt der ursprünglich empfohlenen 6.3 LTS. Kein Downgrade des Projekts vornehmen. Die Projektdateien unter `Game/Packages` dokumentieren die verwendeten Paketversionen.

Kamerabeschluss vom 20.12.2026: Die mittlere Maustaste dreht frei ohne Einrasten. Z/Y dreht relativ zum aktuellen Blickwinkel 90° nach links. C dreht nicht mehr.

Testparameter, keine endgültigen Beschlüsse: Neigung 36°, Perspektive mit 28° vertikalem Bildwinkel oder orthografische Projektion, vereinfachte Beleuchtung, Dach beim Betreten ausblenden. Die Szenensprünge, die feste Testfläche und der manuelle Nachtwechsel dienen nur der Beurteilung.

## Vorschlag für die Abnahme

1. **Regeln und Prüfplan.** Freigegebene Quellen, Zielplattform, Spielumfang und Startrezepte festhalten. Vom leeren Inventar aus muss jeder Rohstoff für Werkzeug, Flagge, Feuer und Hütte erreichbar sein. Weder eine bereits gesetzte Flagge noch ein fertiger Arbeitsplatz darf für die erste Flagge nötig sein.
2. **Technische Basis.** Editor-Patch und Module prüfen, Paketversionen über Unity Package Manager auflösen und fixieren. Minimale URP-Szene mit Seed-Terrain, Kameradrehung, Zoom und getrennter Lauf- und Blickrichtung. Zwei eigenständige Clients verbinden sich mit einem separaten Server. Gleicher Seed und Generatorstand ergeben dieselben Referenzpunkte. Ein gespeicherter Testzustand übersteht einen Neustart. Mit einem Testobjekt prüfen, dass ein nicht berechtigter Client weder Objektzustand noch Positionsupdates erhält.
3. **Erste Nacht (Zwischentest).** Auf einem dokumentierten frischen Seed ohne Startgeschenke Nahrung finden, Werkzeuge herstellen, abbauen, Flagge setzen, Feuer, Bank und Hütte über Teilzahlungen fertigstellen. Inventar, Hotbar, HUD, Hinweise, Tageswechsel und Schlafstelle prüfen. Zweiter Client darf im fremden Radius weder bauen noch einzahlen. In einem separaten Durchlauf durch Hunger sterben, fremdes Looten und Respawn prüfen. Danach Neustart mit teilgefülltem Plan und erhaltenen Besitzrechten testen.
4. **PvPvE und erste Spielabnahme.** Sicht und Deckung mit zwei Perspektiven prüfen, primitive Spielausrüstung, Tiere, Nexus-Patrouille, Alarm, Rückkehr, Basisangriff, Beute und Verarbeitung integrieren. Handel bei Bestätigung, Abbruch, Distanzverlust, doppelten Eingaben und Disconnect auf Gegenstandserhalt prüfen. Wiederverbindung, lokalen Chat und das erste Upgrade am unveränderten Objekt testen. Den gesamten Einstieg über 120 reale Minuten ohne Debug-Geschenke mit zwei Clients und eigenständigem Server nachweisen. Bei 40 Minuten Tag und 20 Minuten Nacht sind das zwei volle Zyklen.
5. **Ausbau und Betrieb.** Weitere Biome, Flüsse, Bau- und Technikstufen, Inhalte, Ton, Grafik und Bedienoptionen. Last in Stufen von 2 über 4, 10 und 25 bis zum Ziel 50 auf separater Hardware messen. Client-Bildzeiten, Server-Tickzeiten, Bandbreite und Latenz getrennt ausweisen. Release-Builds, Startbefehle, Konfiguration, Asset-Nachweise, Tests und Grenzen dokumentieren.

## Nächste Entscheidungen und Risiken

- **Vor Abschluss von Etappe 1:** weitere Rezeptmengen, garantierte Nahrung und Rohstoffe, Auffüllung, Nachtbeitritt, Tod und Sitzungsende. Regeln für späteren Abriss und nachträgliche Wandentfernung bleiben offen.
- **Nach dem lokalen Netzwerktest:** Freie Kamerafahrt, Lesbarkeit an der Waldgrenze und Spielgefühl mit zwei Personen prüfen. Der Sichtfilter für das eigentliche Spiel bleibt offen.
- **Nach dem Grafiktest:** Projektion, Zoom, Dach- und Wandausblendung, Eingabeprioritäten und Stil anhand der Testszene abstimmen. Das Bild allein legt weder exakte Projektion noch Grafikstil fest.
- **Vor Replikation und Speichern:** Identität, Reconnect, Logout, Weltzeit bei leerem bzw. gestopptem Server, Verfall, Wipes und Sichtausnahmen einschließlich Licht und Beutelmarker entscheiden. Empfehlung: serverseitige Empfängerauswahl vor Übertragung; verdeckte dynamische Zustände nicht aus dem öffentlichen Seed ableitbar machen. Versionierten Spielstand zunächst in eine temporäre Datei schreiben, prüfen und mit letzter gültiger Sicherung ersetzen. Schreibabbruch und Wiederherstellung testen.
- **Vor Bau und PvPvE:** Bauprüfung, Rückzahlungen, Statik, Verfall, Konflikte um Flaggen, Bewegungsregeln im Wasser, Spielwerte, KI-Grenzen, Handel, Chat, Audio- und Bedienhilfen entscheiden. Geräuschereignisse der Simulation vom lokalen Mixer getrennt halten.
- **Vor Leistungsabnahme:** Testhardware, Auflösung, Bildzeitbudget, Server-Tickrate und Netzbedingungen vereinbaren. Ein lokaler Mehrprozess-Test ersetzt keinen Test mit getrennten Rechnern.

## Beschluss vom 25.12.2026 – Server-Weltspeicher

- Der Dedicated Server schreibt `world.json` neben `layout.json`. Gespeichert werden Bauten samt Teilzahlungen, Besitz, Betten, Truhen, Feuerstellen, veränderte Sammelstellen, Drops, Todesbeutel, Rehe, Wildschweine, Hasen, Weltzeit und beide Testfiguren.
- Schreiben läuft zuerst in eine temporäre Datei, danach wird die letzte gültige Datei zur Sicherung. Eine unlesbare Hauptdatei fällt auf die Sicherung zurück. Fehlen beide Dateien, startet eine neue Welt.
- Die Weltzeit steht still, solange der Server aus ist. Nach einem Verbindungsabbruch oder Neustart erkennt der Server dieselbe Figur am Client-Token und gibt Inventar, Position, Besitz und Schlafsack zurück.
- `-Play` speichert unter `Game\Builds\Woodland\Worlds\<Seed>-<Größe>`. Der automatisierte `-Check` nutzt einen eigenen Laufordner, lädt den Speicher nach dem Durchlauf und verbindet beide Clients erneut mit denselben Tokens.

## Beschluss vom 26.12.2026 – Steinwand

- Unter **B → Aufrüsten** wird eine fertige eigene Holzwand, Türwand oder Fensterwand für 4 Stein zur Steinwand. Lage, Öffnung und Dach bleiben. Die Aufrüstung gilt nur einmal. Abreißen gibt die Hälfte des Holzes und 2 Stein zurück.

## Beschluss vom 26.12.2026 – Steinstufe und Fundament

- Die zweite Baustufe ist Stein. Wände, Türwände, Fensterwände und Eckpfosten zeigen dunkle gesetzte Quader mit dunklen Fugen. Fundament, Geschossdecke und Treppe zeigen hellere, etwas größere Bodenplatten, damit die Lauffläche von den Wänden ablesbar bleibt. Tür- und Fensterwände behalten ihre Öffnung und die vorhandenen Einsätze.
- Unter **B → Aufrüsten** werden auch fertige eigene Fahnenfundamente und Holzfundamente für 6 Stein zum Steinfundament. Lage und Flagge bleiben. Die Geschossdecke darüber zeigt dieselben hellen Bodenplatten und behält die Treppenöffnung. Abreißen gibt die Hälfte des Holzes und 3 Stein zurück.
- Unter **B → Aufrüsten** wird eine fertige eigene Ecktreppe, gerade Treppe oder Außentreppe für 5 Stein zur Steintreppe. Lage, Lauf und Geländer bleiben. Abreißen gibt die Hälfte des Holzes und 2 Stein zurück.

## Beschluss vom 27.12.2026 – Ein Fahnenfundament und Bauzonenabstand

- Jeder Spieler darf gleichzeitig nur ein Fahnenfundament besitzen, einschließlich unfertigem Plan. Nach Abbruch oder Abriss kann ein neues gesetzt werden.
- Fertige Bauflächen dürfen sich nicht überschneiden und halten 10 m Abstand. Unfertige Pläne reservieren weiterhin kein Gebiet. Die erste fertige Flagge gewinnt. Zu nahe Pläne entfallen und geben das eingezahlte Material am Bauplatz frei.

## Beschluss vom 27.12.2026 – Bauauswahl vor und nach der Flagge

- Solange der Spieler kein eigenes Fahnenfundament besitzt, zeigt **B** nur die Flagge. Nach dem Setzen des Plans, auch unfertig, erscheint die Flagge nicht mehr in der Auswahl. Nach Abbruch oder Abriss ist sie wieder das einzige Angebot.

## Beschluss vom 27.12.2026 – Zaun und Palisade

- Unter **B → Zäune & Tore** steht der **Zaun**. Das bisherige Stück **Holzzaun mit Draht** trägt diesen Namen. Die Palisade ist kein eigenes Bauteil mehr.
- Ein Zaunstück ist 4 m lang, so lang wie zwei bisherige Palisaden. Unter **B → Aufrüsten** wird ein fertiger eigener Zaun für 3 Holz zur Palisade. Lage und Länge bleiben. Die Palisade zeigt zwei der bisherigen Palisadenstücke hintereinander. Eine zweite Aufrüstung ist nicht möglich. Beim Abreißen kommt die Hälfte des Holzes zurück.
- Bereits gesetzte 2-m-Palisaden bleiben in gespeicherten Welten stehen.

## Beschluss vom 27.12.2026 – Wehrgang

- Unter **B → Zäune & Tore** steht der **Wehrgang** für 5 Holz. Er rastet an einen fertigen eigenen 4-m-Zaun oder eine daraus aufgerüstete Palisade. Die Lauffläche liegt 2 m hoch und ist 1,5 m breit, so lang wie das Zaunstück. **R** wechselt die Zaunseite. Gedrücktes Ziehen legt eine Reihe entlang vorhandener Zaunstücke.
- Die vorhandene **Treppe** unter **B → Treppen** rastet an die freie Seite eines fertigen eigenen Wehrgangs. Sie ist kleiner als die Haustreppe, läuft parallel zum Wehrgang und endet nach der obersten Stufe auf einer Landung. Die Landung ist 80 cm breit und 1 m tief, sitzt nach der obersten Stufe und schließt an die Wehrgangbretter an. **R** wechselt die Laufrichtung. Im Haus bleibt dieselbe Treppe am Bodenraster. Bereits gesetzte 2-m-Palisaden tragen keinen Wehrgang. Wird der Zaun oder der Wehrgang abgerissen, fallen die abhängigen Teile mit und geben die Hälfte ihres Holzes ab.

## Beschluss vom 27.12.2026 – Hochofen

- Unter **B → Feuer & Licht** steht der Hochofen für 8 Stein. Er lässt sich nur draußen auf freiem Boden in der eigenen Baufläche setzen, rastet im Meterraster ein und dreht in 90°-Schritten. Fundament und Geschoss sind gesperrt.
- Die Steine folgen der Quaderoptik der Steinwand, ohne zusätzliche Verzierung. Der Schornstein bleibt oben offen und ist innen verrußt. Der Feuerraum ist schwarz ausgekleidet. Aufbau wie beim Lagerfeuer: Plan setzen, Material einzahlen, fertiges Teil mit **F** öffnen.
- Der fertige Hochofen hat 4 Eingänge, 1 Brennstoffplatz und 3 Ausgänge. Schmelzen und Brennen fehlen noch.

## Prüfprotokoll

27.12.2026: **Offene Tür- und Fensteröffnungen.** Die dunkle Rückwand der Holzwand füllt Tür- und Fensterlöcher nicht mehr. Leere Öffnungen, die geöffnete Tür, die Glasscheibe und das Fenstergitter bleiben durchsichtig. 130/130 Unity-EditMode-Tests bestanden. Client neu gebaut.

27.12.2026: **Landung nach links und breiter.** Die Landung der Wehrgangstreppe rückt um ihre bisherige Breite hinter die oberste Stufe und ist danach 80 cm breit und 1 m tief. Sie schließt an die Wehrgangbretter an. 131/131 Unity-EditMode-Tests und 7/7 Python-Tests bestanden. Dedicated Server und Client gebaut. Der Zweispieler-Playtest lief in diesem Schritt nicht.

27.12.2026: **Landung um 90 Grad gedreht.** Nach der obersten Stufe der Wehrgangstreppe folgt die Landung. Sie ist 40 cm breit und 1 m tief und schließt an die Wehrgangbretter an.

27.12.2026: **Wehrgangstreppe ohne Reling.** Die Wehrgangstreppe hat keine Reling. Stufen, Setzstufen und Wangen folgen der Haustreppe, der obere Tritt setzt die Bretter des Wehrgangs fort. 131/131 Unity-EditMode-Tests bestanden.

27.12.2026: **Tritt am Wehrgang.** Der obere Tritt der Wehrgangstreppe schließt an die Bretter des Wehrgangs an und liegt auf derselben Höhe. 131/131 Unity-EditMode-Tests bestanden. Vorschauserver und Vorschauclient gebaut, weil die Standardfassung noch lief. Der Zweispieler-Playtest lief in diesem Schritt nicht.

27.12.2026: **Treppe am Wehrgang.** Die Leiter ist aus der Bauauswahl genommen. Die vorhandene Treppe rastet an die freie Seite eines fertigen Wehrgangs, läuft parallel dazu und endet auf einem Tritt, der den Wehrgang nach hinten verlängert. Die Wehrgangstreppe ist kleiner als die Haustreppe. **R** wechselt die Laufrichtung. Im Haus bleibt dieselbe Treppe am Bodenraster. Die Wehrgangstreppe öffnet keine Geschossdecke. 131/131 Unity-EditMode-Tests und 10/10 Python-Tests bestanden. Dedicated Server und Client gebaut. Zweispielertest auf Seed 2031 bestanden.

27.12.2026: **Wehrgang und Leiter.** Die Pfosten des Wehrgangs stehen unter den Längsbalken und enden darunter, ohne gemeinsame Flächen mit Brettern oder Balken. Schräghölzer und die feste Leiter sind entfernt. Die Leiter steht unter **B → Zäune & Tore** für 3 Holz und rastet an die freie Seite eines fertigen Wehrgangs. 130/130 Unity-EditMode-Tests und 10/10 Python-Tests bestanden. Vorschauserver und Vorschauclient gebaut, weil die Standardfassung noch lief. Der Zweispieler-Playtest lief in diesem Schritt nicht.

27.12.2026: **Werkbank mit Schrank, Regal und Schraubstock.** Unter der Platte sitzt ein Schrank mit zwei Brettertüren, oben ein Regal an der Rückwand, auf der Platte ein eiserner Schraubstock. Holz und Eisen bleiben dieselben wie bei Kiste und Fass. 130/130 Unity-EditMode-Tests bestanden. Vorschauserver und Vorschauclient gebaut, weil die Standardfassung noch lief.

27.12.2026: **Werkbank im Lagerstil.** Die Werkbank nutzt dieselben Holzbretter, dieselbe Holzfaser und dasselbe Eisen wie Kiste und Fass. Rahmen, Platte, Ablage und Rückwand sind gefast wie Boden und Wand. 130/130 Unity-EditMode-Tests bestanden. Vorschauserver und Vorschauclient gebaut, weil die Standardfassung noch lief.

27.12.2026: **Stein statt Bruchstein und Kieselstein.** Der Rohstoff heißt durchgehend Stein. Steinwerkzeug und Spitzhacke brauchen Stein. Kieselstein spawnt nicht mehr; die kleinen Bodensteine bleiben Deko. Gespeicherte Kieselsteine werden zu Stein. Im Zweispielertest rennt der bauende Spieler, sobald der Weg lang genug ist. 128/128 Unity-EditMode-Tests und 7/7 Python-Tests bestanden. Dedicated Server und Client gebaut. Zweispielertest auf Seed 2031 bestanden.

27.12.2026: **Heller Steinboden.** Fundament, Geschossdecke und Steintreppe zeigen etwas größere Platten, heller als die dunklen Wandquader und dunkler als die erste helle Fassung. Prüfclient gebaut, weil die Standardfassung noch lief.

27.12.2026: **Bauauswahl vor und nach der Flagge.** Ohne eigenes Fahnenfundament zeigt **B** nur die Flagge. Nach dem gesetzten Plan, auch unfertig, fehlt die Flagge in der Auswahl. 126/126 Unity-EditMode-Tests bestanden. Dedicated Server und Client gebaut. Zweispielertest auf Seed 2031 und Port 7778 bestanden.

27.12.2026: **Schritte auf Holz und Stein.** Auf Gras bleiben die bisherigen Schritte. Fertige Holzfundamente, Holzdecken und Holztreppen spielen die Holzschritte aus der Klangbank, die Steinaufrüstung dieselben Flächen mit Betonschritten. Sprint und Ducken behalten eigene Lautstärke und Tonhöhe. 126/126 Unity-EditMode-Tests bestanden. Dedicated Server und Client gebaut. Zweispielertest auf Seed 2031 und Port 7778 bestanden.

27.12.2026: **Kiste und Fass mit Bretttiefe.** Die lange Lagerkiste und das Fass nutzen dieselbe Holzfaser und gefaste Brettkanten wie Boden und Wand. Die Kistenflächen hatten zuvor großteils zusammengeklappte UVs, deshalb fehlten Faser und Normalen. Das Fass zeigt eingezogene Daubenfugen und einen Deckel aus Brettern. Vorschauclient gebaut, weil die Standardfassung noch lief. Der volle Zweispielercheck entfiel, weil nur die Darstellung der beiden Lagermeshes geändert wurde.

27.12.2026: **Aufhebbarer Stein.** Die größeren grauen Prop-Steine lassen sich mit **F** als Stein aufheben. Unaufhebbare mittlere Steine bleiben nicht liegen. Große Felsen liefern Stein weiter nur mit der Spitzhacke.

27.12.2026: **Dunkle Kiesel.** Die hellen Kiesel entfallen. Die kleinen dunkelgrauen Bodensteine sind die aufhebbaren Kiesel; unaufhebbare kleine Steine bleiben nicht liegen. Stein bleibt unverändert.

27.12.2026: **Lagerkiste zurückgestellt.** Die Lagerkiste steht nicht mehr unter **B → Lager**. Bereits gesetzte Kisten bleiben in gespeicherten Welten stehen und lassen sich weiter öffnen.

27.12.2026: **Holzfass.** Unter **B → Lager** steht neben dem Metall-Lagerfass ein Holzfass aus Dauben und Eisenreifen. Es hat dasselbe Format, 20 Plätze und kostet 3 Holz. Die Dauben nutzen dieselbe Holzfaser wie Wände und Boden. 121/121 Unity-EditMode-Tests bestanden. Dedicated Server und Client gebaut. Zweispielertest auf Seed 2031 bestanden. Der lokale Spielstand 2031-2000 ist danach geleert.

27.12.2026: **Ein Fahnenfundament und 10 m Bauzonenabstand.** Jeder Spieler hält gleichzeitig nur ein Fahnenfundament, einschließlich unfertigem Plan. Fertige Bauflächen halten 10 m Abstand. 121/121 Unity-EditMode-Tests bestanden. Vorschauserver und Vorschauclient gebaut, weil die Standardfassung noch lief. Zweispielertest auf Seed 2031 und Port 7778 bestanden.

27.12.2026: **Steindecke an der Treppe.** Die Steingeschossdecke an der Treppenöffnung zeigt dieselben grauen Quader wie Dach und Wand. Dedicated Server und Client gebaut, weil die Vorschaufassung noch lief.

27.12.2026: **Lagerkiste für drei auf einem Fundament.** Die Lagerkiste ist so weit verkleinert, dass drei Stück nebeneinander auf ein 4 × 4 m Fundament passen. 120/120 Unity-EditMode-Tests bestanden. Vorschauserver und Vorschauclient gebaut, weil die Standardfassung noch lief. Zweispielertest auf Seed 2031 und Port 7778 bestanden.

27.12.2026: **Steindecke mit Treppenloch.** Die Steingeschossdecke lässt dieselbe Treppenöffnung frei wie die Holzdecke. 119/119 Unity-EditMode-Tests bestanden. Dedicated Server und Client gebaut.

27.12.2026: **Helle Quader und Steintreppe.** Die Steinstufe ist etwas heller. Fertige Holztreppen rüsten für 5 Stein zur Steintreppe auf. 119/119 Unity-EditMode-Tests bestanden. Vorschauserver und Vorschauclient gebaut, weil die Standardfassung noch lief.

27.12.2026: **Quaderwand.** Die Steinstufe zeigt große gesetzte Quader mit dunklen Fugen über Wand, Türwand, Fensterwand, Eckpfosten, Fundament und Geschossdecke. 118/118 Unity-EditMode-Tests bestanden. Dedicated Server und Client gebaut, weil die Vorschaufassung noch lief.

27.12.2026: **Steinmuster.** Die Steinstufe zeigt ein dunkles Steinmuster über Wand, Türwand, Fensterwand, Eckpfosten, Fundament und Geschossdecke. 118/118 Unity-EditMode-Tests bestanden. Dedicated Server und Vorschauclient gebaut, weil die Standardfassung noch lief.

27.12.2026: **Quaderstein.** Die Steinstufe zeigt gesetzte Quader im POLY-Stil der Holzwände. Sichtbar sind `SM_Stone_Wall_Lvl_1` und `SM_Stone_Floor_Lvl_1`. 118/118 Unity-EditMode-Tests bestanden. Client und Vorschauserver gebaut, weil die vorherige Paarung noch lief.

26.12.2026: **Steinstufe.** Fertige Holzwände und Holzfundamente rüsten auf gesetzte Feldsteine auf. Sichtbar sind `SM_Stone_Wall_Lvl_1` und `SM_Stone_Floor_Lvl_1`. 118/118 Unity-EditMode-Tests bestanden. Dedicated Server und Vorschauclient gebaut, weil die Standardfassung noch lief.

26.12.2026: **Steinwand.** Unter **B → Aufrüsten** wird eine fertige eigene Holzwand, Türwand oder Fensterwand für 4 Stein zur Steinwand. 117/117 Unity-EditMode-Tests bestanden. Dedicated Server und Vorschauclient gebaut, weil die Standardfassung noch lief.

26.12.2026: **Leeres Pistolenmagazin.** Ein Trockenabzug ohne Patrone klickt und zeigt keine Fehlermeldung. Sind noch Patronen da, lädt das Magazin nach. 116/116 Unity-EditMode-Tests bestanden. Vorschauclient und Vorschauserver gebaut, weil die Standardfassung noch lief.

26.12.2026: **Playtest ohne Jagd.** Der Zweispieler-Check jagt kein Reh mehr. Nach der Werkzeugkette sammelt Slot 1 direkt das Bauholz. EditMode-Tests zur Jagd bleiben.

26.12.2026: **Playtest-Hütte 2×2.** Der Zweispieler-Check baut nach dem Fahnenfundament drei weitere Holzfundamente, schließt das 2×2-Haus und setzt die Lagerkiste auf das Westfeld. Die Ecktreppe bleibt auf dem Fahnenfeld. Slot 0 prüft die geschlossene Tür von außen, geht nach dem Öffnen über den Nordgang zur Kiste und nimmt einen Stein. 115/115 Unity-EditMode-Tests bestanden. Windows-Client und Dedicated Server gebaut. Zweispielertest auf Seed 2031 bestanden.

26.12.2026: **Sammeln bleibt flüssig.** Eingeblendete Funde schreiben ihre Materialien nicht mehr in jedem Bild neu. Der Server prüft die Gebäudesicht erst, wenn ein Fund in Reichweite liegt, und nur an den fertigen Bauteilen. Der Weltspeicher schreibt kompakt. Windows-Client und Dedicated Server gebaut.

26.12.2026: **Seltene Waldpilze.** Steinpilze stehen nur noch im geschlossenen Wald, nicht auf Lichtungen, und deutlich seltener als zuvor. Die Startlichtung bleibt ohne Pilzgruppen. 115/115 Unity-EditMode-Tests bestanden.

26.12.2026: **HUD ohne Hungertext.** Unter den Statusbalken stehen keine Warnmeldungen mehr. Niedrige Sättigung bleibt am Balken und am Hungersignal erkennbar. 114/114 Unity-EditMode-Tests bestanden. Windows-Client neu gebaut.

26.12.2026: **Richtungslauf.** Die Figur zielt weiter mit der Maus und läuft unabhängig davon. Idle, Gehen, Rennen und Sprinten nutzen die lokalen Humanoid-Clips in acht Richtungen. Ducken behält den Laufzyklus in der gesenkten Pose. Der Nahkampfschlag bleibt der Blender-Clip. Grafiktest-Aufnahmen zeigen Vorwärtslauf, Seitwärtsschritt, Rückwärtslauf, Sprint seitwärts und Ducken. 114/114 Unity-EditMode-Tests bestanden. Grafiktest und Waldclient neu gebaut.

26.12.2026: **Ruhige Laufpose.** Die Waldanimation folgt der geglätteten Figurenbewegung. Die Netzposition kommt mit 30 Hz; die Pose springt dadurch nicht mehr zwischen Idle, Gehen und Sprint.

26.12.2026: **Aufrechte Figur.** Die Waldfigur bleibt senkrecht, auch wenn der Cursor auf dem Boden liegt. Blickneigung steuert weiter Schuss und Blick, kippt aber nicht den ganzen Körper. Windows-Client neu gebaut.

26.12.2026: **Steinpilze.** Pilzgruppen im Wald und auf der Startlichtung lassen sich mit **F** aufsammeln. Ein Steinpilz gibt 4 Minuten Sättigung, gebraten 7 Minuten. Die Welt zeigt das Nature-Pack-Mesh, Inventar und Ablage das Food-Pack-Mesh. 114/114 Unity-EditMode-Tests bestanden.

26.12.2026: **Hasen.** Hasen sprinten bei Sicht, Treffer oder Schuss dreimal mit 8,2 m/s davon, schneller als der Spielersprint, und fliehen danach mit 2,6 m/s. Zwei Axttreffer erlegen einen Hasen, das Zerlegen liefert 2 Fleisch. 112/112 Unity-EditMode-Tests bestanden. Vorschauclient und Vorschauserver gebaut, weil die Standardfassung noch lief.

25.12.2026: **Spieleranimationen.** Blender erzeugt Gehen, Sprint, Ducken und den Nahkampfschlag auf dem Survival-Rig. Idle bleibt der vorhandene Clip. Die Wiedergabe folgt der Bewegungsgeschwindigkeit; Ducken nutzt die Crouch-Clips statt der bisherigen Stauchung. Die Animations-FBX speichert Knochenlagen in Zentimetern und die Rig-Wurzel mit Maßstab 0,01; die Wiedergabe tastet diese Clips auf dem Animationsrig ab und überträgt die Pose in Metern auf die Figur. Idle, Gehen, Sprint, Ducken und Schlag behalten eine stehende Netzhöhe von etwa 1,8–1,9 m. 110/110 Unity-EditMode-Tests bestanden. Windows-Client neu gebaut.

25.12.2026: **Server-Weltspeicher.** 110/110 Unity-EditMode-Tests bestanden, einschließlich Sicherungskopie und wiederhergestellter Beutelzeit. Windows-Client und Dedicated Server gebaut. Ein gespeicherter Lauf mit 11 Bauteilen und zwei Figuren lud nach dem Neustart mit unveränderter Weltzeit; beide Clients kehrten mit denselben Tokens auf ihre bisherigen Testplätze zurück. `-Play` speichert unter `Game\Builds\Woodland\Worlds\<Seed>-<Größe>`. Der volle `-Check` bleibt am bekannten Hüttenweg nach der fertigen Lagerkiste stehen.

25.12.2026: **Pistolenkugel und Bogenzug.** 110/110 Unity-EditMode-Tests bestanden. Die Jagdpistole schießt eine fliegende Kugel mit Flugzeit. Der Bogen löst ab etwa einem Fünftel Zug; längeres Zielen erhöht die Abschussgeschwindigkeit und damit die Reichweite. Windows-Client und Dedicated Server gebaut. Der Zweispieler-Playtest lief in diesem Schritt nicht.

22.12.2026: **Nahkampf und Abbau per Kollision.** 102/102 Unity-EditMode-Tests bestanden. Linksklick schlägt in Blickrichtung. Der Server wertet die Berührung mit Fels, Baum, Wurzel, kleinem Baum, Tier oder Kadaver. Der Prüfstand folgt nach dem Bau.

22.12.2026: **Sichtlinie für F.** 100/100 Unity-EditMode-Tests bestanden. Aufheben, Stationen, Türen, Pläne und Abreißen brauchen eine freie Sichtlinie. Wände, geschlossene Türen, Bäume, Felsen und Böden anderer Geschosse sperren die Interaktion. Windows-Client und Dedicated Server gebaut. Der Zweispieler-Playtest folgt.

22.12.2026: **Jagd ohne F, Werkbankbogen und Pfeilflug.** 100/100 Unity-EditMode-Tests bestanden. Die Jagd läuft über Linksklick und Blickrichtung. F bleibt für Aufheben und Stationen. Bogen und Pfeile erscheinen nur an der Werkbank, nicht unter Tab. Der Bogen schießt ein Projektil mit Fall; zwei Treffer erlegen ein Reh. Windows-Client und Dedicated Server gebaut. Der Zweispieler-Playtest lief in diesem Schritt nicht.

22.12.2026: **Speer, Pfeile und Bogenjagd.** 99/99 Unity-EditMode-Tests bestanden. Der Speer entsteht unter Tab aus 1 Steinwerkzeug und 1 Stiel und reicht 3,4 m. An der Werkbank ergeben 1 Holz und 1 Pflanzenfaser 3 Pfeile. Der Bogen schießt bis 28 m, verbraucht je Schuss einen Pfeil und erlegt ein Reh mit zwei Treffern. Das tote Reh liegt am Boden und wird mit dem Steinwerkzeug in vier Treffern zerlegt. Windows-Client und Dedicated Server gebaut. Der Zweispieler-Playtest lief in diesem Schritt nicht.

22.12.2026: **Wildschweine.** Wildschweine laufen bei Nähe oder Treffer auf den Spieler zu und stürmen nach kurzem Ausholen geradeaus. Dem Ansturm weicht man seitlich aus. Die Tiere sind jagdbar und liefern Fleisch. Ohne eigenen EditMode- oder `-Check`-Lauf.

22.12.2026: **Bogen an der Werkbank.** 96/96 Unity-EditMode-Tests bestanden. Der Bogen entsteht nur an der Werkbank aus 2 Holz und 2 Pflanzenfasern, stapelt nicht und bleibt vom Handrezept getrennt.

22.12.2026: **Rehe und Nahkampf.** 95/95 Unity-EditMode-Tests bestanden. Rehe fliehen, sobald sie einen Spieler sehen, und ruhen danach kurz. Drei Axttreffer erlegen ein Reh, das Ausnehmen liefert 4 Fleisch. Fleisch gart am Lagerfeuer. Im Windows-Zweispielertest auf Seed 2031 jagte Slot 1 nach der Axt ein Reh, sah die Flucht und nahm 4 Fleisch. Geprüft über reguläre Servernachrichten, nicht über manuelle Mausklicks. Noch kein Spielerkampf und keine Rückkehr erlegter Tiere.

22.12.2026: **Verbände.** 92/92 Unity-EditMode-Tests bestanden. Ein Verband wird beim Heilen verbraucht, stapelt bis 5 und lässt sich mehrfach herstellen. Bei voller Gesundheit oder in Bewegung bleibt er erhalten.

22.12.2026: **Werkbank und Lagerfeuer.** 92/92 Unity-EditMode-Tests bestanden. Die Werkbank öffnet für jeden in Reichweite und stellt aus 4 Fasern einen Verband her. Lagerfeuer und Grill bleiben kalt, bis Holz nachgelegt und angezündet wird. Ein Holz brennt 60 Sekunden, Waldbeeren garen zu gebratenen Beeren. Im Windows-Zweispielertest auf Seed 2031 legte Slot 1 Holz nach, zündete das Feuer an und prüfte danach die Nachtsicht. Geprüft über reguläre Servernachrichten, nicht über manuelle Mausklicks.

22.12.2026: **Kleine Bäume mit der Axt.** Ein kleiner Baum liefert zwei Treffer mit je 1 Pflanzenfaser und 1 Ast, danach verschwindet er. Der neue EditMode-Test zur Jungbaumverteilung und zum doppelten Ertrag bestand. Im Windows-Zweispielertest auf Seed 2031 baute Slot 1 nach der Axt eine Wurzel und einen kleinen Baum ab und danach die Hütte. Geprüft über reguläre Servernachrichten, nicht über manuelle Mausklicks.

21.12.2026: **Holzwurzeln mit der Axt.** Eine Holzwurzel liefert einen Treffer und 1 Holz, danach verschwindet sie. Der neue EditMode-Test zur Wurzelverteilung bestand. Im Windows-Zweispielertest auf Seed 2031 baute Slot 1 nach der Axt eine Wurzel ab und danach die Hütte. Geprüft über reguläre Servernachrichten, nicht über manuelle Mausklicks.

21.12.2026: **Wand mit Tür- oder Fensteraussparung.** 79/79 Unity-EditMode-Tests bestanden. Im Windows-Zweispielertest auf Seed 2031 und Port 17891 setzte Slot 1 eine Fensterwand direkt, legte eine weitere über eine fertige Holzwand und ersetzte die Nordwand nacheinander durch Fensterwand, Holzwand und Türwand. Glasscheibe, Gitter und Tür blieben Einsätze. Slot 0 sah die Einsätze und durfte die fremde Tür nicht ausbauen. Geprüft über reguläre Servernachrichten und Bildschirmaufnahmen, nicht über manuelle Mausklicks.

20.12.2026: **Flagge im Bereich einer anderen Flagge.** 55/55 Unity-EditMode-Tests und 7/7 Python-Tests bestanden. Eine Flagge lässt sich weder in der eigenen noch in einer fremden fertigen Baufläche setzen. Ein eigener Plan im späteren Bereich entfällt beim Abschluss und gibt das Material am Bauplatz frei. Im Windows-Zweispielertest auf Seed 2031 und Port 7778 blieb die fremde überlappende Flagge nach dem ersten Anspruch gesperrt. Geprüft über reguläre Servernachrichten, nicht über manuelle Mausklicks.

20.12.2026: **Funde unter fertigen Bauteilen.** 54/54 Unity-EditMode-Tests bestanden. Im Windows-Zweispielertest auf Seed 2031 und Port 7778 lag nach dem fertigen Fahnenfundament kein loser Fund mehr auf der Plattform. Funde daneben blieben liegen. Geprüft über reguläre Servernachrichten, nicht über manuelle Mausklicks.

20.12.2026: **6 – Tag und Nacht.** 53/53 Unity-EditMode-Tests und 7/7 Python-Tests bestanden. Zyklus 40/20, Nachtsicht halb, Licht am Ziel, Fackel aus Ast und Faser. Im Windows-Zweispielertest auf Seed 2031 und Port 7778 stellte Slot 1 nach dem Schlafsack-Respawn eine Fackel her und rüstete sie aus. Beide Clients sprangen in die Nacht. Lose Funde jenseits der halben Sicht blieben verborgen, beleuchtete Ziele erkennbar. Geprüft über reguläre Servernachrichten und Bildschirmaufnahmen, nicht über manuelle Mausklicks. Brennstoff, Kochen und Werkbank folgen später.

20.12.2026: **Hunger nur bei Bewegung.** 43/43 Unity-EditMode-Tests bestanden. Stehenbleiben hält Sättigung und Gesundheit. Der Windows-Zweispielertest auf Seed 2031 und Port 7778 bestand einschließlich beschleunigtem Hungertod in Bewegung.

20.12.2026: **5.5 – Wandöffnungen und Einsätze.** 42/42 Unity-EditMode-Tests, 7/7 Python-Tests und Windows-Zweispielertest auf Seed 2031 bestanden. Nach dem Einbau von Glasscheibe und Fenstergitter sah der zweite Client beide Varianten. Der Besitzer baute eine weitere Scheibe aus, verschloss die Öffnung für ein Holz und schnitt anschließend einen Durchgang für die Tür. Der Gast durfte die fremde Tür weder ausbauen noch öffnen. Geprüft über reguläre Servernachrichten und Bildschirmaufnahmen, nicht über manuelle Mausklicks.

20.12.2026: **5.4 – Geschosse und Treppen.** 41/41 Unity-EditMode-Tests bestanden. Geprüft wurden vier unabhängige Geschosse, die Höhengrenze, alle drei Treppenvarianten, gedrehte Pläne und Teilzahlungen. Im Windows-Zweispielertest auf Seed 2031 stieg der Bauherr die Ecktreppe hinauf, errichtete oben eine Wand und einen Schlafsack, stieg hinunter und startete nach dem Tod oben neu. Die gerade Treppe und die Außentreppe wurden auf Platzierung, nicht im Laufversuch geprüft.

20.12.2026: **5.3 – Holztruhe und Schlafsack.** 37/37 Unity-EditMode-Tests und 7/7 Python-Tests bestanden. Im Windows-Zweispielertest auf Seed 2031 wurden aus 35 Holz unter anderem eine Truhe und ein Schlafsack auf dem Fahnenfundament gebaut. 4 Holz blieben übrig. Die geschlossene Tür sperrte den fremden Zugriff. Bei offener Tür entnahm der Gast einen Stein, die Änderung kam beim Besitzer an. Schließen der Tür entzog dem Gast den Zugriff. Nach dem Hungertod startete der Besitzer auf dem Schlafsack. Wechsel und blockierter Startpunkt im EditMode geprüft. Reguläre Spielnachrichten, keine manuelle Eingabeabnahme. Kein Speichern über das Serverende hinaus.

20.12.2026: **5.2 – Fahnenfundament und Hütte.** 32/32 Unity-EditMode-Tests, 6/6 Python-Tests und der Windows-Zweispielertest auf Seed 2031 bestanden. Geprüft wurden u. a. gedrehtes Raster, freistehende Fundamente, geteilte Kanten und Dachbildung über zwei Feldern. Im Spiel sammelte der Bauherr mit selbst gebauten Werkzeugen 25 Holz, bezahlte Fahnenfundament, Feuer, drei Wände und Eingang und behielt 1 Holz. Der Server verweigerte dem anderen Spieler die Türbedienung. Der Besitzer öffnete die Tür, ging hindurch und schloss sie. Außen- und Innenansicht im Client geprüft. Test über Spielnachrichten, keine manuelle Mausabnahme.

20.12.2026: [Erster Basisbau](waldtest.md). 29/29 Unity-EditMode-Tests bestanden. Zwei Windows-Clients und ein Dedicated Server auf Seed 2031 bestätigten denselben Flaggen- und Feuerzustand. Die Flagge wurde in zwei Schritten bezahlt. Der fremde Client durfte weder einzahlen noch abbrechen, im fremden Kreis Feuer bauen oder eine überlappende Flagge errichten. Sein konkurrierender Plan wurde bei Fertigstellung entfernt. Rückgabe bereits eingezahlter Materialien am Plan im EditMode geprüft. Automatisierte Serveraktionen und Bilder, keine manuelle Eingabeabnahme.

20.12.2026: [Herstellung und Abbau](waldtest.md). 26/26 Unity-EditMode-Tests und 6/6 Python-Planungstests bestanden. Windows-Client und Dedicated Server gebaut. Zweispielertest auf Seed 2031 bestanden: Nach der Beutelübergabe sammelte der zweite Spieler zwei weitere Kiesel, stellte das Steinwerkzeug beim Laufen über das Schließen des Inventars hinweg her, fertigte zwei Stiele, Spitzhacke und Axt und baute einen Felsen und einen Baum vollständig ab. Endbestand: drei Werkzeuge, ein Stein und fünf Holz. Kein geschenktes Material. Nur zur Wegsuche erhält der Prüfclient Baum- und Felspositionen bis 32 m; die Aktionsreichweite bleibt 2,5 m. Getestet über reguläre Serveraktionen, nicht mit manuellen Mausklicks.

20.12.2026: [Überleben im Waldtest](waldtest.md). 22/22 EditMode-Tests bestanden. Windows-Client und Dedicated Server gebaut. Zwei lokale Prüfläufe mit je zwei Clients auf Seed 2031 bestanden: Sprint und Ausdauer, Beere aus der Hotbar, beschleunigter Hungertod, leerer Respawn mit 25 % Sättigung, privater Richtungsmarker und vollständiges Plündern durch den zweiten Spieler. Die Prüfung nutzt Servernachrichten statt physischer Tastendrücke. Keine Echtzeitmessung über 30 Minuten.

20.12.2026: [Waldtest mit Sammeln und Inventar](waldtest.md). Drei Reihen mit zehn Plätzen plus zehn Hotbarplätze entsprechend der Tastenbelegung (Bildvorlage: neun Spalten). 14/14 EditMode-Tests bestanden. Zwei Windows-Clients sammelten je Kiesel, Ast, Fasern und Beeren, teilten Stapel, rüsteten einen Ast aus und übergaben eine Beere über denselben Drop. Der Test verwendet die regulären Servernachrichten, keine automatisierten Maus- und Tastatureingaben. Inventar und Ressourcenstand sind noch nicht dauerhaft gespeichert. Werkzeugpflicht im Inventartest geprüft; die Herstellung und der spielbare Abbau mit selbst gebauten Werkzeugen stehen noch aus.

20.12.2026: Waldwelt, Seed 2031, 2000 m. 5/5 Unity-EditMode-Tests und 6/6 Python-Planungstests bestanden. Zwei Windows-Clients und ein separater Dedicated Server meldeten die Terrain-Prüfsumme `184107319`. Beide Clients erhielten beide Bewegungen. Der private Prüfkörper lieferte 12 Nachrichten an Slot 0, keine an Slot 1. Ein neuer Serverprozess lud dieselben Weltmetadaten mit identischer Terrain-Prüfsumme. Kein Test echter Spielstände oder verdeckter Gegner.

19.12.2026: 6/6 Python-Planungstests bestanden. Zweispieler-Materialrechnung ausgeführt. Blender-Export und Unity-Import abgeschlossen. Windows-x64-Grafiktest `NexusYard.exe` gebaut und gestartet. 10 Requisiten geladen, 8 Aufnahmen erzeugt; Wechsel der Projektion, Durchqueren der Tür und Dachausblendung im Player geprüft. Nach dem ersten Durchlauf verdeckende Bäume ausgeblendet und den sichtbaren Bodenrand korrigiert. Die Vorderwand verdeckt innen noch Teile der Figur. Tastatur und Maus nicht manuell abgenommen. Noch keine Unity-Test-Framework-, Netzwerk- oder Speichertests.

20.12.2026: Bäume bleiben sichtbar. Steuerung folgt `docs/tastenbelegung.md`, soweit der Grafiktest die Aktion schon hat.

20.12.2026: Collection #3 lokal übernommen, ohne die Unity-Pakete komplett zu importieren. Anschließend den gemischten Testhof durch einen Forstposten mit Veranda, Holzschuppen und Feuerstelle ersetzt. Im Innenraum werden Dach und kameraseitige Wände ausgeblendet. Der Grimdark-Versuch und sein Testschalter **B** sind entfernt. Tastatur und Maus weiterhin nicht manuell abgenommen.
