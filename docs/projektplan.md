# Survival Sandbox – Projektplan

Stand: 29.12.2026. Dieses Dokument ist die gültige Planung. Was im Waldtest bereits gilt, ist die Regel. Spätere Biome, Durst und Temperatur kommen dazu. Ressourcen und Tiere wachsen außerhalb der Flaggenflächen nach. Die Welt läuft weiter.

Techniktest: [Waldtest](waldtest.md). Kameraprobe: [Grafiktest](grafiktest.md). Tasten: [Tastenbelegung](tastenbelegung.md).

## Zielbild

Eigenständiges PvPvE-Survival in einer persistenten Welt, erzeugt aus einem Seed. Der Spieler startet leer, mit Hunger ab dem Spawn. Essen heilt nicht. Es gibt keine sicheren Zonen. Baurecht ist exklusiv je Flagge. Zuerst kommt der Bauplan, dann das Material, später das Upgrade am selben Objekt.

Das erste Biom ist der Wald. Wald begrenzt diese erste Karte auf allen Seiten. Der Einstieg liegt auf einer Lichtung. Survival ist die Seed-Welt aus Wald, Grasland und Ebene. Grasland und Ebene bleiben zusätzlich eigene Gestaltungskarten. Weitere Biome folgen später.

Nexus bleibt die spätere Bedrohung: Maschinen der abgezogenen Firma bewachen und betreiben ehemalige Standorte. Der Waldtest spielt bisher ohne Nexus.

PvP-Schaden ist überall möglich. Zusammenarbeit läuft über die gemeinsame Welt, Lager und Übergabe von Gegenständen.

## Technik

- Projekt unter `Game/`. Unity 6000.7.1f1, C#, URP.
- Windows x64, Maus und Tastatur, Windows Dedicated Server.
- Autoritativer Server für Hunger, Inventar, Bauen, Schaden und KI. Clients senden Eingaben und zeigen den freigegebenen Zustand.
- Netcode for GameObjects, Unity Transport, PhysX mit CharacterController.
- Erster Netztest lokal mit zwei Clients und einem eigenen Serverprozess.
- Lokaler Dateispeicher auf dem Server. Keine externe Übertragung von Projektdateien und keine kostenpflichtigen Dienste ohne Freigabe.
- Grafik aus den lokalen Animpic-POLY-Paketen. Ton aus den ithappy-Paketen. Keine durchgehende Hintergrundmusik.
- Referenzbild `docs/reference/compound-yard.jpg` ist eine Blickwinkelhilfe, kein freigegebenes Spiel-Asset.

Arbeitsrechner: Ryzen 9 3900X, RTX 2080 Ti, 64 GiB RAM. 50 gleichzeitige Spieler bleiben ein späteres Lastziel, keine Kapazitätszusage.

## Welt

- Eine Seed-Welt pro Server. Standardkarte 2000 m Kantenlänge, spielbar von 1000 bis 4000 m.
- Erstes Biom: Wald mit Lichtungen, Tannen, Felsen, Holzwurzeln, kleinen Bäumen, Sträuchern und seltenen Steinpilzen im geschlossenen Bestand.
- Der Boden der ersten Karte ist eben. Eine helle Linie markiert die spielbare Grenze, dahinter verdichtet sich der Wald.
- Der öffentliche Seed bestimmt Bäume, Felsen, Wurzeln, kleine Bäume und Stein. Lose Funde bestimmt der Server getrennt davon.
- Start auf der Lichtung, 10 % der Kantenlänge nördlich der Südgrenze.

## Weltzeit und Speichern

- Ein Zyklus dauert 40 Minuten Tag und 20 Minuten Nacht. Dämmerung und Morgengrauen dauern je 90 Sekunden.
- Die Welt startet im Hellen. Wer später beitritt, kommt in die aktuelle Phase.
- Die Welt läuft weiter: Weltzeit, Nachwachsen und Weltzustand gehen weiter, auch wenn niemand online ist. Der Dedicated Server bleibt auf eigener Hardware dauerhaft an.
- Der Dedicated Server schreibt `world.json` neben `layout.json`. Gespeichert werden Bauten samt Teilzahlungen, Besitz, Schlafstellen, Lager, Feuerstellen, Hochöfen, veränderte Sammelstellen, Drops, Todesbeutel, Tiere, Weltzeit und Spielerstände.
- Schreiben läuft zuerst in eine temporäre Datei, danach wird die letzte gültige Datei zur Sicherung. Eine unlesbare Hauptdatei fällt auf die Sicherung zurück. Fehlen beide Dateien, startet eine neue Welt.
- Nach Verbindungsabbruch oder Neustart erkennt der Server dieselbe Figur am Client-Token und gibt Inventar, Position, Besitz und Schlafstelle zurück.
- `-Play` speichert unter `Game\Builds\Woodland\Worlds\<Seed>-<Größe>`.

Solange der Server läuft, gehen Weltzeit, Nachwachsen und Weltzustand weiter. Eine Pause mit ausgeschaltetem Server holt keine Zeit nach.

## Überleben

- Gesundheit, Sättigung und Ausdauer. Hunger läuft ab Spawn.
- Volle Sättigung reicht 30 Minuten Bewegung. Sättigung und Hungerschaden laufen nur, solange die Figur läuft. Stehen, Umschauen und AFK verbrauchen keine Sättigung.
- Bei leerer Sättigung verliert die Figur in Bewegung Gesundheit. Testwert: 120 Sekunden von voll bis zum Tod.
- Essen heilt nicht. Nahrung kommt in die Hotbar, die Platzzahl isst ein Stück.
- Waldbeere roh 3 Minuten, gebraten 5 Minuten. Steinpilz roh 4 Minuten, gebraten 7 Minuten. Fleisch roh 6 Minuten, gebraten 10 Minuten.
- Ein Verband heilt 25 % im Stillstand und wird dabei verbraucht.
- Sprint erschöpft nach 4,5 Sekunden. Danach normales Laufen, bis mindestens 25 % Ausdauer zurück sind. Während des Sprints sind Abbau und Nahkampf gesperrt.
- Durst und Temperatur kommen später dazu. Bis dahin bleibt Hunger das laufende Bedürfnis.

### Tod und Respawn

- Bei null Gesundheit stirbt der Spieler. Rucksack, Hotbar und der Stapel am Mauszeiger liegen zehn Minuten in einem öffentlich plünderbaren Beutel. Bei leerem Inventar entsteht kein Beutel.
- Nur der Besitzer sieht Richtung und Entfernung zum eigenen Beutel, auch außerhalb des Bildes.
- **Enter** startet dieselbe Figur mit leeren Händen, voller Gesundheit und 25 % Sättigung an der aktiven Schlafstelle. Fehlt sie oder ist sie blockiert, sucht der Server einen freien Platz nahe der Startlichtung.
- Schlafstellen überspringen keine Zeit. Der zuletzt fertiggestellte eigene Schlafsack oder das eigene Einzelbett wird Startpunkt. Mit **F** lässt sich eine andere eigene Schlafstelle wählen.
- Baurechte bleiben über Tod, Verbindungsabbruch und Serverneustart erhalten.

## Sammeln, Inventar und Herstellung

Auf der Lichtung und im Wald liegen Stein und Äste. Wacholder liefert Fasern, Himbeere Waldbeeren. Himbeersträucher stehen nur im Wald. Steinpilze wachsen selten im geschlossenen Wald. Die größeren grauen Prop-Steine lassen sich mit **F** als Stein aufheben. Kleine Bodensteine bleiben Deko. Im Grasland fehlen aufhebbare Funde, weil das hohe Gras sie verdeckt.

- Aufheben bis 2,5 m mit freier Sichtlinie. Wände, geschlossene Türen, Bäume, Felsen und Böden anderer Geschosse sperren.
- 30 Rucksackplätze und 10 Hotbarplätze, ohne Gewichtslimit.
- Stapel: 20 Nahrung oder Pfeile, 60 Kugeln, 50 Rohstoffe, 5 Fackeln, Wandfackeln oder Verbände, 1 Werkzeug oder Waffe.
- Der Server schickt jedem Spieler nur das eigene Inventar.
- Bei vollem Inventar bleibt ein Fund liegen.

Ressourcen wachsen nach. Abgebaute Bäume, Felsen, Wurzeln, kleine Bäume, Sträucher, Pilze und lose Funde kehren zurück. Lose Funde und Beeren nach 8 Minuten, Steinpilze nach 12 Minuten, Wurzeln und kleine Bäume nach 10 Minuten, Bäume und Felsen nach 20 Minuten. In einer fertigen Flaggenfläche bleibt die Auffüllung aus, damit der Weg in den Wald weiter lohnt.

### Handwerk

Handrezepte stehen über dem Inventar. Ein Auftrag zur Zeit, Fortschritt auch beim Laufen. Der Tod beendet den Auftrag. Werkzeuge verschleißen nicht.

Startkette:

1. 2 Stein ergeben ein Steinwerkzeug. Es bleibt erhalten.
2. 1 Ast mit dem Steinwerkzeug ergibt 1 Stiel.
3. 1 Stiel, 2 Stein und 2 Fasern ergeben eine Spitzhacke.
4. 1 Stiel, 3 Stein und 1 Faser ergeben eine Axt.
5. 1 Steinwerkzeug und 1 Stiel ergeben einen Speer.

Weitere Handrezepte: Fackel aus 1 Ast und 1 Faser. Wandfackel aus 1 Fackel und 2 Holz.

Abbau: Linksklick halten, Treffer durch Kollision in Blickrichtung. Ein Fels liefert 4 Stein, ein Baum 5 Holz, eine Holzwurzel 1 Holz. Ein kleiner Baum liefert zweimal je 1 Faser und 1 Ast. Der Restvorrat gilt für alle, bis die Stelle nachwächst.

Werkbankrezepte: Verband aus 4 Fasern. Bogen aus 2 Holz und 2 Fasern. 1 Holz und 1 Faser ergeben 3 Pfeile. Jagdpistole aus 6 Stein, 2 Holz, 1 Stiel und 2 Fasern. 2 Stein und 1 Faser ergeben ein leeres Pistolenmagazin. 1 Stein und 1 Faser ergeben 4 Patronen. Jagdgewehr aus 8 Stein, 4 Holz, 1 Stiel und 3 Fasern. 3 Stein und 1 Faser ergeben ein leeres Gewehrmagazin. 2 Stein und 1 Faser ergeben 3 Gewehrpatronen. Patronen auf ein Magazin legen füllt es.

Lagerfeuer, großes Lagerfeuer und Grill brauchen Holz und Anzünden. Ein Holz brennt 60 Sekunden. Beeren, Pilze und Fleisch garen in 8 Sekunden. Der Hochofen macht aus Holz Kohle. Brennstoff ist Holz, Kohle oder Äste. Ein Ast brennt 30 Sekunden, Holz 60 Sekunden, Kohle 90 Sekunden. Ein Holz wird in 12 Sekunden zu Kohle. Schmelzen fehlt noch.

## Sicht, Kamera und Bewegung

- Isometrischer Blick, Neigung 36°, freies Drehen mit der mittleren Maustaste. **Z** oder **Y** dreht 90° nach links. Mausrad zoomt.
- Laufen kamera-relativ, Blick unabhängig zur Maus. Die Figur bleibt aufrecht.
- Gehen 3,7 m/s, Sprint 6,4 m/s, Ducken und Schlag 1,7 m/s, Lehnen 1,25 m/s, Bogenzug 1,85 m/s.
- Die Blickrichtung blendet keine Figuren und kein loses Loot aus. Nur Gebäude verdecken sie. Bäume, Felsen und Gelände tun das nicht. Gelände und Gebäude bleiben sichtbar.
- Figuren und loses Loot bleiben 45 m sichtbar, nachts die Hälfte. Licht am Ziel stellt die Tagessicht wieder her: Feuer 12 m, Fackel und Wandfackel 8 m, Baustrahler 14 m im Kegel.
- Figuren und loses Loot blenden in 0,34 s ein und aus. Die Blickdrehung ist auf 210°/s begrenzt.
- Der Server filtert vor der Übertragung.

## Kampf und Tiere

Langsamer Nahkampf und erste Fernwaffen. Linksklick schlägt in Blickrichtung. Pfeil und Kugel fliegen auf den Cursorpunkt, außer etwas liegt im Weg. Ein Cursor auf der eigenen Figur zielt nach vorn. F bleibt für Aufheben und Stationen.

Nahkampf: Reichweite 2,6 m, Speer 3,4 m, Abstand 0,65 s. Schaden: Axt 34 %, Speer 28 %, Spitzhacke 22 %, Steinwerkzeug 18 %, Fackel 12 %, sonst 10 %.

Bogen: Zug 0,48 s, Schuss ab etwa einem Fünftel. Abschuss 14 bis 38 m/s, gerader Flug ohne Fall, 50 % Schaden, ein Pfeil je Schuss.

Jagdpistole: Magazin 8, helle Leuchtspur mit 112 m/s, ohne Fall, 55 % Schaden, Mündungsfeuer und Rauch am Lauf. **R** wechselt ein Magazin. Das entnommene Magazin bleibt im Inventar, auch leer. Leeres Magazin klickt.

Jagdgewehr: Magazin 5, Repetierer, längere helle Leuchtspur mit 240 m/s, ohne Fall, 92 % Schaden, 1,15 s zwischen den Schüssen, größeres Mündungsfeuer und Rauch. **R** wechselt ein Magazin. Das entnommene Magazin bleibt im Inventar, auch leer. Leeres Magazin klickt.

Schießstand: eigene lokale Karte mit drei Bahnen, Scheiben, einer Reihe Lochwände mit je zwei oder drei Waffen in realer Länge, Magazinen als eigenen Wandstücken und einer vollen Kiste je Munitionstyp samt Magazinen. Die Kisten stehen in zwei Reihen an der linken Seite, mit einem Gang dazwischen. Die Kisten tragen den Namen ihres Kalibers. Start mit `.\tools\range.ps1`. Hunger steht still. Dieselbe Kamera wie im Wald. Die zusätzlichen Waffen aus dem lokalen Paket hängen nur dort und sind noch nicht herstellbar.

Grasland: eigene lokale Karte für das gemäßigte Grasland. Start mit `.\tools\meadow.ps1`. Die ganze Karte ist eine grünere Wiese mit durchgehend hohem Gras, kleinen Oasen aus Eichen um einen Teich, vereinzelten Einzelbäumen und einzelnen Felsen. Hunger steht still, kein Weltspeicher. Dieselbe Kamera wie im Wald.

Ebene: eigene lokale Karte zum Gestalten. Start mit `.\tools\plains.ps1`. Birken, kurzes Gras mit vereinzelten Wildblumen, dichtere große Felsen, Seen etwa fünfmal so groß und tiefer als die Graslandteiche, ohne Schilf. Hohes Gras bleibt im Grasland. Hunger steht still, kein Weltspeicher. Dieselbe Kamera wie im Wald. Die Kantenlänge bleibt 1000 m.

Survival: Seed-Welt aus Wald, Grasland und Ebene. Start mit `.\tools\survival.ps1`. Der Einstieg liegt auf der Waldlichtung mit Hütte und Lager. Grasland bringt hohes Gras, Eichen, Teiche und Schilf, ohne aufhebbare Funde. Himbeersträucher mit Waldbeeren stehen nur im Wald. Die Ebene bringt kurzes Gras, Birken, Blumen, große Steine und Seen ohne Schilf. Die Biomränder laufen rund und unregelmäßig ineinander, der Waldrand öffnet sich wie eine Lichtung. Hunger, Sammeln, Bauen, Jagd, POIs und Weltspeicher gelten wie in der Waldwelt. Seed und Größe wie in der Waldwelt, Standard 2031 und 2000 m. Dieselbe Kamera wie im Wald.

Tiere im ersten Biom:

- Reh: flieht bei Sicht, 4 Fleisch, drei Axttreffer.
- Wildschwein: greift an und stürmt geradeaus, 5 Fleisch, fünf Axttreffer, Ansturm 28 % Schaden.
- Hase: drei schnelle Sprints, danach langsame Flucht, 2 Fleisch, zwei Axttreffer.

Kadaver werden mit dem Steinwerkzeug zerlegt. Tiere kehren 12 Minuten nach dem Zerlegen zurück, sofern der Platz nicht in einer fertigen Flaggenfläche liegt. Neue Tiere erscheinen ebenfalls nicht in beanspruchten Flächen.

Wölfe und Nexus fehlen noch. Spieler können sich mit Nahkampf, Bogen, Pistole und Jagdgewehr treffen.

## Bauen

**B** öffnet die Bauauswahl. Ohne eigenes Fahnenfundament steht dort nur die Flagge. Jeder Spieler hält gleichzeitig nur ein Fahnenfundament, einschließlich unfertigem Plan. Fertige Bauflächen halten 10 m Abstand. Unfertige Pläne reservieren kein Gebiet. Die erste fertige Flagge gewinnt.

- Plan setzen bis 15 m, bezahlen, abbrechen, benutzen und abreißen bis 5 m, jeweils mit freier Sichtlinie.
- **F** zahlt bis zum Restbedarf. Teilzahlungen bleiben. **X** bricht den eigenen Plan ab und legt das Material für alle hin.
- Fertige Teile lassen sich markieren und abreißen. Zurück kommt die Hälfte des Holzes und die Hälfte des zusätzlichen Steins oder Holzes.
- Lose Funde auf der Grundfläche eines fertigen Bauteils verschwinden. Todesbeutel bleiben und rutschen auf ein neues Fundament.
- Bäume und Felsen sperren den Bauplatz, wenn Stamm oder Mittelpunkt auf dem Teil steht.

### Aktuelle Bauteile

| Teil | Kosten | Hinweis |
| --- | --- | --- |
| Fahnenfundament | 7 Holz + 3 Fasern | 4/3 × 4/3 m, Baufläche 30 m Halbkante |
| Fundament | 5 Holz | im Flaggenraster, ein Feld je Fundament; Ziehen legt Reihe oder Fläche |
| Holzwand, Türwand, Fensterwand | je 3 Holz | eine Wand je Fundamentkante, Öffnungswand direkt oder über fertige Holzwand; Ziehen legt eine Reihe |
| Tür, Glasscheibe, Fenstergitter | kostenlos | Einsätze, nur der Besitzer öffnet die Tür |
| Ecktreppe, Treppe | je 5 Holz | vier Geschosse, Dach wird Boden der nächsten Etage. Die Ecktreppe braucht 3 × 3 Felder, die gerade Treppe vier Felder plus Landung. Dieselbe Treppe dient innen, außen und am Wehrgang |
| Schlafsack | 2 Holz + 6 Fasern | Startpunkt |
| Einzelbett | 3 Holz | Startpunkt |
| Werkbank | 3 Holz | Werkbankrezepte |
| Lange Lagerkiste, Fass | je 3 Holz | je 20 Plätze |
| Kleines Lagerfeuer, großes Lagerfeuer, Grill | je 3 Holz | Brennstoff und Kochen |
| Hochofen | 8 Stein | nur draußen, Holz zu Kohle |
| Baustrahler | 3 Holz | gerichtetes Licht |
| Wandfackel | 1 Wandfackel | an eine fertige Wand ohne Öffnung; Licht 8 m |
| Zaun | 3 Holz | 4 m, Aufrüstung zur Palisade für 3 Holz |
| Wehrgang | 5 Holz | an Zaun oder Palisade, Treppe an der freien Seite |
| Kleine Spießsperre, Kreuzsperre | je 3 Holz | Spieße verletzen bei Kontakt |
| Pfahlwand, Holzbarriere, Sandsackstapel | je 3 Holz | Deckung |

Steinaufrüstung: Wand 4 Stein, Fundament 6 Stein, Treppe 5 Stein. Ein geschlossener Raum erhält das Flachdach kostenlos. Die kleinste Hütte mit Fahne und Tür kostet 19 Holz und 3 Fasern, mit Feuer 22 Holz und 3 Fasern, mit Kiste und Schlafsack 27 Holz und 9 Fasern, ohne Werkzeuge.

Zurückgestellte Meshes bleiben für spätere Deko und weitere Teile erhalten, darunter Palisadentor, weitere Betten, Lampen und übrige Barrikaden.

## Was schon spielbar ist

Im Waldtest spielbar: Sammeln, Inventar, Startkette, Abbau, Hunger, Kochen, Tod und Respawn, Tag und Nacht, Fahnenbau, Holz- und Steinbau, Türen und Fenster, Geschosse, Lager, Werkbank, Zaun, Wehrgang, Barrikaden, Speer, Bogen, Jagdpistole, Jagdgewehr, Rehe, Wildschweine, Hasen, Spielerkampf, Nachwachsen außerhalb der Flaggenflächen und Weltspeicher mit Wiederverbindung. Survival ist die Seed-Welt aus Wald, Grasland und Ebene. Der Schießstand mit drei Bahnen und Scheiben, das Grasland und die Ebene sind eigene lokale Karten. Start über `Woodland.exe` im Projektstamm mit Kartenwahl im Client, oder weiter mit `.\tools\survival.ps1`, `.\tools\range.ps1`, `.\tools\meadow.ps1` und `.\tools\plains.ps1`.

Start: `Woodland.exe` im Projektstamm. **Spiel starten** öffnet die Kartenwahl im Client. Bauen von Vorschau oder Standard: `Build.cmd` oder `.\tools\woodland.ps1 -Build` bzw. `-BuildPreview`. Wald ohne Kartenwahl: `.\tools\woodland.ps1 -Play`. Prüfung: `.\tools\woodland.ps1 -Test -Build -Check`.

## Beschlossen, im Waldtest noch offen

- Durst und Temperatur kommen später.
- Weitere Biome nach Wald, Grasland und Ebene.
- Nexus als spätere Bedrohung.
- Hochofen mit Schmelzen.
