# Build-Prompt: Survival Sandbox in Unity

## Auftrag

Du bist für Game Design, technische Planung, Umsetzung und Tests eines spielbaren PvPvE-Survival-Spiels in Unity verantwortlich. Plane zuerst, kläre die Entscheidungen mit mir und baue das Spiel anschließend in überprüfbaren Etappen. Liefere nicht nur ein Konzept, sondern ein startbares Unity-Projekt mit einem spielbaren Client und einem Dedicated Server.

Dieser Prompt enthält die Spielvorgaben.

## Zusammenarbeit und Entscheidungsprozess

- Prüfe zuerst den Workspace: vorhandene Unity-Dateien, installierte Version, Pakete, Assets, Build-Möglichkeiten und verfügbare Werkzeuge. Versprich keine Integration, die du nicht geprüft hast.
- Beginne mit einem Plan: Zielbild, erster spielbarer Umfang, Abhängigkeiten, Risiken, Etappen und Abnahmekriterien. Trenne persönliche Designentscheidungen von technischen Empfehlungen.
- Ich möchte möglichst viele Entscheidungen selbst treffen. Stelle pro Etappe gebündelte Rückfragen, auch zu Gestaltung, Komfort und Spielgefühl. Priorisiere Entscheidungen, die den nächsten Schritt blockieren, und führe die übrigen als offene Punkte mit.
- Gib pro Frage eine konkrete Empfehlung, zwei bis drei sinnvolle Optionen, ihre Auswirkungen und den Zeitpunkt an, bis zu dem die Antwort nötig ist. Erlaube eigene Antworten. Frage nicht erneut nach Punkten, die ich schon entschieden habe.
- Warte mit der betroffenen Umsetzung auf Entscheidungen zu Spielregeln, Umfang, Plattform, Grafikstil oder kostenpflichtigen Diensten. Nicht betroffene Planung und reversible technische Vorarbeit dürfen weiterlaufen. Größere Richtungswechsel besprichst du vor ihrer Umsetzung.
- Nutze bestehende Tools, Unity-Pakete und Editorfunktionen oder baue eigene Hilfsmittel, etwa für Weltgenerierung, Rezeptvalidierung, Blockout, Test-Clients und Debug-Anzeigen. Begründe neue Abhängigkeiten. Lege wiederholbare Tools und ihre Anleitung im Projekt ab.
- Halte Entscheidungen, offene Fragen und ausdrücklich akzeptierte Annahmen im Projekt fest. Gib nach jeder Etappe an, was spielbar ist, wie ich es starte, welche Tests bestanden haben und was noch offen ist.

## Spielversprechen und Kernschleife

- Insel, 2030 bis 2032. Die Nexus Corporation hat ihr Personal abgezogen. Ihre Maschinen betreiben und bewachen die Standorte weiter.
- PvPvE-Survival nach dem Grundprinzip von Rust. Der Spieler strandet ohne Werkzeug und Unterkunft. Er hält ein Lager gegen Hunger, Tiere, andere Spieler und Nexus.
- Ziel ab Minute eins: Nahrung finden, bevor der Hunger aufgebraucht ist. Danach Werkzeug, Feuer und ein eigenes Dach vor der ersten Nacht sichern. Die Nacht mit Essen, Feuer und weiterhin eigenem Lager zu erreichen, ist ein frühes Erfolgskriterium.
- Sammeln, essen, craften, Baupläne mit Material füllen, die Nacht überstehen, am nächsten Tag weiter vordringen. Hunger läuft von Beginn an. Rohkost aus Sträuchern gibt weniger Sättigung als gegartes Fleisch oder Ernte. Essen heilt nicht.
- Waffen, Tiere, Roboter, Spikes und leerer Hunger verursachen Gesundheitsschaden. Bei null Gesundheit stirbt der Spieler. Getragene Gegenstände bleiben in einem zeitlich begrenzten, für alle lootbaren Beutel am Sterbeort.
- Respawn an der eigenen Schlafstelle, sonst am Strand. Hunger startet nach dem Respawn niedrig, aber nicht unmittelbar gefährlich. Schlafstellen überspringen die Nacht nicht. Das Verhältnis von Tod, Sitzungsende und Respawn ist zu klären.
- Inventar mit begrenzten Slots und Hotbar. Überschüssige Gegenstände kommen in Lagerbehälter oder bleiben in der Welt.

## Kamera, Sicht und Bewegung

- Isometrischer Blick nach `docs/reference/compound-yard.jpg`. Feste Neigung, Drehung um die Spielfigur in 90-Grad-Schritten, begrenzter Zoom, keine Schulterkamera.
- Sichtkegel folgt der Blickrichtung, unabhängig von der Bewegungsrichtung. Der Spieler kann sich vorwärts bewegen und zugleich eine Tür beobachten. Deckung verdeckt die Sicht.
- Gegner und loses Loot außerhalb des Sichtkegels werden nicht dargestellt. Gelände und Gebäude bleiben sichtbar. Das Konzept nennt große Kettenfahrzeuge als Sichtausnahme und einen Marker für den eigenen Todesbeutel. Lege die genauen Ausnahmen vor der Implementierung zur Entscheidung vor.
- Nacht verkürzt die Sichtweite. Feuer, Fackel und Laterne stellen in ihrem Radius die Tagesreichweite wieder her. Kläre, ob das Licht den Beobachter, das Ziel oder beide betreffen muss.
- Bewegungsregeln bleiben an Strand, Hof und in engen Gassen gleich. Städte ändern die Geometrie, nicht das Tempo.
- Sprint: schnell, verbraucht Ausdauer, sperrt Schießen und Abbau. Sprint endet bei leerer Ausdauer. Außerhalb des Sprints kehrt Ausdauer zurück; das Zusammenspiel mit Schwimmen ist zu klären.
- Normales Laufen: Standardtempo, Schießen möglich. Langsames Laufen: beim Zuschlagen oder Werkzeugabbau bis zum Ende der Aktion. Geducktes Laufen: kleinere Trefferfläche, leiser, schwerer zu entdecken; Schießen und Lehnen sind möglich.
- Lehnen ist außerhalb des Sprints möglich: Blick und Mündung gehen um die Ecke, der Körper bleibt in Deckung. Bauplan setzen und Baumaterial einbringen gehen auch beim Laufen und Sprinten.

## Kampf

- Langsam und taktisch. Dieselben Regeln in Gebäuden und im Freien. Wer eine Linie hält, soll im Vorteil sein. Beim Nehmen einer Ecke erst Blick und Mündung ausrichten, dann die Deckung verlassen. Feste Hindernisse blockieren Sicht und Schüsse.
- Schüsse gehen von der Mündung in Blickrichtung. Treffer senken Gesundheit. Waffenstufen folgen der Technikprogression: unten Nahkampf und einfache Fernwaffen, oben schwere Waffen. Primitive Waffen sind vor allem gegen niedrige Baustufen wirksam. Schwere Waffen können höhere Baustufen spürbar beschädigen und benötigen eine längere Herstellungskette.
- Fernwaffen brauchen hergestellte Munition. Nahkampf braucht keine Munition. Schussgeräusche alarmieren Nexus im Hörbereich.
- Heilung nur mit einem Verband aus früh verfügbarer Pflanzenfaser. Anwenden im Stillstand; während der Anwendung keine Bewegung.
- PvP-Schaden ist überall möglich. Es gibt keine sicheren Zonen.

## Insel, Ressourcen und Tiere

- Eine prozedurale Insel pro Server, erzeugt aus einem Seed. Küste, Binnenland und Flüsse. Flüsse erzwingen die Wahl eines Ufers; Schwimmen kostet Ausdauer, gebaute Brücken ermöglichen eine trockene Querung. Biome verändern Boden, Licht und Ressourcen, nicht die Bewegungsregeln.
- Abbau: Erz und Stein mit Spitzhacke, Bäume mit Axt, Sträucher und loses Gut von Hand. Am Strand liegt einfaches Startmaterial für das erste Inventarrezept, keine frei verfügbare hochwertige Ausrüstung.
- Frühe Kette: Startmaterial von Hand sammeln, erstes Werkzeug im Inventar herstellen, danach Spitzhacke, Stein, Axt, Holz und Lagerfeuer. Vollständige Startrezepte und Flaggenbau sind vorab zu klären.
- Viele Materialien haben mehrere Verwendungen. Frühe Rezepte im Inventar. Spätere Arbeitsgänge: schmelzen, brennen, fügen und kochen. Bänke für frühe Rezepte, Werkbänke für spätere, Öfen zum Schmelzen, Feuer zum Kochen.
- Drei bis vier Technikstufen. Glas, Legierungen, Treibstoff und schwere Waffen benötigen fortgeschrittene Ketten. Rezepte und Materialklassen datengetrieben; kein vollständiger Gegenstandskatalog im Prompt.
- Tiere sind biomgebunden und kehren in geleerte Gebiete zurück. Fliehende Tiere weichen aus, sobald sie den Spieler sehen. Treffer verwunden oder töten je nach Größe; erlegte Tiere lassen sich von Hand für Fleisch ausnehmen.
- Warnende Tiere halten zunächst Abstand und geben einen Ruf ab. Sie greifen bei Annäherung an und haben nachts eine größere Angriffsreichweite. Der Ruf warnt den Spieler, alarmiert aber Nexus nicht. Tiere folgen den allgemeinen Trefferregeln; Wände bleiben wirksame Hindernisse.

## Nexus

- Inselweite Bedrohung, kein einzelner Endboss. Maschinen patrouillieren auf Wegpunktrouten und bewachen ehemalige Firmenstandorte. Im inneren Bereich eines bewachten Standorts lösen Sichtkontakt oder ein gehörter Schuss einen Angriff aus.
- Humanoide nutzen Wege durch Türen und Gebäude. Spot-ähnliche Vierbeiner sind schnell und niedrig, treten paarweise oder in kleinen Gruppen auf und schließen die Distanz. Schwere, laute Kettenfahrzeuge bleiben auf Straßen und vor Toren; ihnen auszuweichen soll oft sinnvoller sein als zu kämpfen.
- Entdeckung über Sicht und Gehör. Schüsse reichen akustisch weiter als die Maschinensicht. Sprint ist laut, normales Laufen leiser, geducktes Laufen am leisesten. Nach Ende der Verfolgung nimmt die Maschine ihre Patrouille wieder auf.
- Jedes ausgeschaltete Chassis lässt sich ausnehmen. Mechanische Teile dienen dem Crafting. Der Spieler entscheidet situativ, ob sich das Risiko lohnt.
- Lärm am Lager oder eine Flagge zu nah an einem bewachten Standort kann Angriffe auf die Basis auslösen. Verfolgungsgrenze, Alarmstufen, Angriffsauslösung und Ende eines Basisangriffs sind zu klären.

## Bauen: Flagge, Bauplan und Upgrades

- Die gesetzte Flagge definiert einen kreisförmigen Baubereich nach dem Rust-Cupboard-Prinzip. Nur ihr Besitzer darf im Bereich bauen und Material einbringen. Keine Registrierung weiterer Spieler und kein gemeinsames Baurecht an der Flagge.
- Andere sehen die Flagge, aber nur der Besitzer sieht ihren Radius. Fremde Flaggenkreise dürfen sich nicht überschneiden. Eine zweite eigene Flagge ersetzt die erste nicht.
- Die Flagge sperrt fremdes Bauen, nicht Zutritt, Handel oder Schaden. Materialnachschub hält den Anspruch aufrecht. Ohne Nachschub verfällt der Anspruch; Bauteile verlieren Haltbarkeit, bis sie einstürzen und einen Teil der Materialien abgeben. Kläre die Regeln für offline verstrichene Zeit und zerstörte oder neu gesetzte Flaggen.
- Blueprint-First für Hausbauteile und Deployables: zuerst Bauplan setzen, danach Material heranschaffen und schrittweise einbringen. Kein fertiges Objekt beim Platzieren. Der sichtbare Plan hat geringe Haltbarkeit und keinen Stufenschutz. Das Objekt steht erst mit vollständiger Materialmenge.
- Upgrade am selben Objekt: bessere Materialien für die nächste Stufe einbringen. Die höhere Stufe ersetzt die vorige an gleicher Stelle. Drei bis vier Baustufen analog zur Technikprogression; einfache Materialien unten, robustere Materialien mit besserem Schutz oben. Zuordnung über Datenassets.
- Schaden senkt Haltbarkeit. Bei null wird das Bauteil zerstört und gibt einen Teil der eingebrachten Materialien ab. Eine Reparatur verbraucht Material der aktuellen Stufe, stellt Haltbarkeit wieder her und wechselt die Stufe nicht.
- Wände, Böden und andere Hausbauteile müssen in der isometrischen Ansicht lesbar bleiben. Hausbauteile: Fundamente, Wände, Böden, Dächer, Türen, Fenster, Treppen und Brücken. Nur der Besitzer öffnet Türen; fremde Spieler können sie aufbrechen.
- Deployables sind einzeln platzierte Objekte: Bänke, Werkbänke, Öfen, Lagerbehälter, Feuer, tragbare Fackeln, stationäre Laternen, Beete, Zäune, Spikes, Barrikaden, Schlafstellen und Regenfässer. Das ist eine Funktionsliste, kein abschließender Katalog.
- Behälter lagern Gegenstände und geben sie bei Zerstörung frei. Feuer kocht Fleisch und spendet Licht. Beete nutzen wilde Saat; Ernte wächst mit Spielzeit, Anbau ist optional. Regenfässer sammeln Wasser fürs Kochen. Zäune blockieren Wege, Spikes verursachen Schaden, Barrikaden bieten schwächere Deckung als Wände. Schlafstellen setzen den Respawn-Punkt.

## Mehrspieler, Einstieg, Oberfläche und Ton

- Persistente gemeinsame Insel auf einem Server, auch wenn niemand online ist. Fremde Lager können betreten, beschossen und aufgebrochen werden. Offline-Bauten bleiben angreifbar; Flaggenpflege und Angriffsschaden sind getrennte Regeln.
- Zusammenarbeit über Handel oder Materialübergabe. Handel nur in Reichweite: beide legen ein Angebot vor, beide sperren es, beide bestätigen. Erst dann wechselt der Besitz. Bricht der Handel vorher ab, bleiben alle Gegenstände bei ihren Eigentümern. Textchat in der Nähe, kein globaler Kanal.
- Erste zwei Stunden: Spawn am Strand mit leeren Händen und laufendem Hunger. Hand sammeln, erstes Werkzeug craften, Nahrung sichern, primitive Waffen herstellen, Ressourcen abbauen, kleine Hütte mit Lagerfeuer und Craftingbank errichten. Mindestens eine Nacht erleben.
- Kein Menü-Tutorial. Fünf einmalige, aktionsbezogene Hinweise: erste Aufnahme, erstes Crafting, erster Hungerhinweis, erster Bauplan, erste Flagge. Die Reihenfolge muss mit den tatsächlichen Bauvoraussetzungen funktionieren.
- HUD: Gesundheit, Hunger, Ausdauer, Hotbar, Tagesphase und Alarm bei Entdeckung durch Nexus. Inventar und offener Behälter werden getrennt angezeigt. Interaktionszeile am Zielobjekt, etwa Aufnehmen, Essen, Füllen, Öffnen oder Ausnehmen.
- Crafting: nur Rezepte für den aktuellen Kontext anzeigen, fehlendes Material kennzeichnen und Start verhindern. Bauen: Teileauswahl, Platzierungsvorschau, fehlendes Material der aktuellen Stufe, eigener Flaggenradius. Handel: zwei Spalten, Sperrstatus und Bestätigung nach beidseitiger Sperre.
- Tod: Hinweis auf den Respawn; der eigene Beutel bleibt bis zur Leerung oder zum Ablauf markiert. Verdeckte Gegner und loses Loot erhalten grundsätzlich weder Modell noch Icon; vereinbare explizite Ausnahmen.
- Ton vermittelt Informationen außerhalb des Bildes. Laufarten haben unterscheidbare Schrittlautstärke; dieselben Geräuschklassen bestimmen die Nexus-Hörbarkeit. Werkzeugschläge und Schüsse sind hörbar, Schüsse lauter als Schritte. Humanoide klingen leise mechanisch, Vierbeiner kurz und hoch, Kettenfahrzeuge sind weit hörbar. Warnende Tiere kündigen Angriffe an.
- Feuer knistert, Regen am Fass ist hörbar, niedriger Hunger hat ein leises wiederkehrendes Signal. Kurze Rückmeldungen für Crafting, Bau und Handel. Keine durchgehende Hintergrundmusik.

## Technik und Ausgangswerte

- Unity 6 mit C#. Autoritativer Unity Dedicated Server für Spielzustand und Validierung, insbesondere Hunger, Inventar, Bauen, Handel, Schaden und KI. Clients schicken Eingaben und stellen den freigegebenen Zustand dar.
- Unity-Pakete und Funktionen: URP fürs Rendering, Cinemachine für die Kamera, Input System für Bewegung und Aktionen, CharacterController für die Spielfigur, AI Navigation/NavMesh für Tiere und Nexus, UI Toolkit für Oberfläche und Unity Audio Mixer für Schritte, Waffen, Maschinen und Umgebung.
- Unity-Physik für Kollisionen, Projektile und Treffer. Kläre ausdrücklich, ob das Konzept die eingebaute GameObject-/PhysX-Physik meint oder das separate DOTS-Paket „Unity Physics“. Wähle keine zwei Physiksysteme ohne begründeten Bedarf.
- Unity Terrain für die aus einem Seed erzeugte Insel. Addressables für Inhalte wie Biome und Ressourcenknoten, ScriptableObjects für Rezepte und weitere Konfigurationsdaten. ProBuilder nur optional für Editor-Blockouts, kein Laufzeit-Bausystem.
- Eigene vernetzte Komponenten für Flagge, Bauplan, Materialfüllstand und Stufe. Server prüft Sichtkegel, Deckung, Treffer sowie KI-Wahrnehmung. Kläre, wie verdeckte Informationen pro Client gefiltert werden; reines Ausblenden auf dem Client ist keine vertrauliche Replikation.
- Netcode for GameObjects, Unity Transport, Dedicated-Server-Build und Multiplayer Tools für Netzwerktests. Prüfe kompatible Paketversionen. Trenne die KI-Geräuschintensität vom lokalen Lautstärkeregler, sodass Spieleroptionen Nexus nicht beeinflussen.
- In der ersten Fassung serverseitiger Dateispeicher ohne zweites Backend. Speichere mindestens Seed, Bauten, Behälter, Flaggen, Wracks und Spielerstände. Identität, Wiederverbindung, abgestürzte Speichervorgänge und Weltzeit nach Neustart sind vorab zu spezifizieren.
- Konfigurierbare Ausgangswerte: 40 Minuten Tag, 20 Minuten Nacht, Hunger von voll auf leer in 20 Minuten ohne Essen, 30 Meter Flaggenradius, 10 Minuten Beuteldauer, Flaggenpflege einmal je Tag-Nacht-Zyklus, 2 Kilometer Kartenkante. Nachts halbe Sichtweite; Lichtquellen stellen im Radius die Tagesreichweite wieder her.
- 50 gleichzeitige Spieler sind ein Ziel für die spätere Lastprüfung, keine zugesicherte Kapazität. Schlage für den ersten Mehrspielertest eine kleinere Besetzung vor, ohne das Ziel stillschweigend zu streichen.

## Fragen, die du mit mir klären sollst

Ergänze diese Liste anhand des Workspaces. Frage nicht alles auf einmal: Beginne mit den offenen Entscheidungen, die Umfang und erste spielbare Schleife bestimmen.

- **Umfang und Zielplattform:** PC, weitere Plattformen oder Controller-Support? Welche Systeme müssen im ersten spielbaren Stand vorhanden sein? Welche Inhalte dürfen Platzhalter sein? Welche Spielzeit, Hardware und Leistungsziele sollen wir abnehmen?
- **Überleben und Fortschritt:** Ist Tod das Ende eines Versuchs oder der Sitzung? Was bleibt nach Tod, Respawn und Reconnect erhalten? Ist „Dach vor der ersten Nacht“ ein Pflichtziel oder eine Empfehlung? Wie funktioniert der Einstieg auf einem Server, der bereits Nacht hat? Welches Ziel treibt den Spieler nach der ersten Nacht weiter? Bleibt Hunger das einzige Nahrungsbedürfnis oder sollen etwa Durst und Temperatur hinzukommen?
- **Startkette und Ökonomie:** Welches Startrezept funktioniert ohne Werkzeug? Was kostet die Flagge, und wird sie im Inventar hergestellt oder als Sonderfall platziert? Sind Lagerfeuer und Fackeln auch unterwegs nutzbar? Benötigt Kochen Wasser? Welche Ressourcen sind am Spawn zuverlässig erreichbar? Wie füllen sich Knoten, Pflanzen, Tiere und Loot wieder auf? Was schaltet Technikstufen frei, und wofür braucht man erstmals ein Nexus-Teil?
- **Kamera und Bedienung:** Welche Sichtausnahmen gelten für Kettenfahrzeuge, den Todesbeutel und andere Spieler? Wie funktionieren Beleuchtung, Wände, Dächer und Kegelanzeige? Wie haben Sprint, Ducken, langsamer Abbau, Schwimmen und Lehnen Vorrang bei konkurrierenden Eingaben? Was geschieht bei leerer Ausdauer im Wasser?
- **Kampf:** Wie wird gezielt und nachgeladen? Welche Trefferzonen gelten beim Lehnen und Ducken? Wie werden Treffer, Munition und Verbände angezeigt? Welche Deckung blockiert Sicht bzw. Projektile? Lege für die erste Waffe und die erste Baustufe konkrete Werte für Schaden und Haltbarkeit vor; sie stehen noch nicht in den Ausgangswerten.
- **Welt und Gegner:** Welche Biome und Standorte braucht die erste Insel? Sollen Städte begehbare Orte sein, und welche Funktion haben sie? Wie groß sind sichere Startabstände zu Nexus? Wann warnen oder greifen Tiere an? Was beendet eine Maschinenverfolgung? Was löst einen Basisangriff aus, wie wird er angekündigt und beendet, und wie kehren Gegner zurück?
- **Bauen:** Wie werden Baupläne ausgerichtet, geprüft und abgebrochen, wie werden Teilzahlungen behandelt und was geschieht mit ungestützten Teilen? Wie funktionieren Fackeln, Feuer und Brücken unter der Flaggenregel? Welche Deployables erhalten Tiers? Was passiert bei mehreren eigenen Flaggen, zerstörter Flagge, verfallenem Anspruch, Wiederbeanspruchung und Konflikten am Kreisrand? Ist Einsturz nur das Entfernen eines verfallenen Teils oder betrifft er auch getragene Teile?
- **Mehrspieler und Lebenszyklus:** Was passiert mit der Figur beim Logout? Läuft Verfall weiter, wenn der Spieler offline ist, niemand online ist oder der Server abgeschaltet ist? Können Flaggen vorab versorgt werden? Gibt es Wipes, und was setzen sie zurück? Welche Gruppenfunktionen sind erwünscht, ohne das exklusive Baurecht des Besitzers zu ändern? Welche Regeln braucht der Textchat? Was passiert beim Handel mit Verbindungsabbruch, Reichweitenverlust oder vollem Inventar?
- **UI und Audio:** Welche Rückmeldungen braucht der Einstieg zuerst? Welche Optionen für Eingabe, Lesbarkeit und Untertitel oder optische Alternativen zu Geräuschwarnungen soll es geben? Welche Sounds und visuellen Elemente darfst du selbst erzeugen oder aus lizenzierten Quellen beziehen?
- **Hosting und Betrieb:** Wie werden Server gestartet und gefunden, wie werden Spieler identifiziert und wieder zugeordnet? Was bleibt nach Neustart erhalten? Wie prüfen wir Speicherkonsistenz, Client-Latenz, Sichtfilter, doppelte Transaktionen und die angestrebte Spielerzahl? Lege fest, welche Tests lokal laufen und welche einen separaten Server benötigen.

## Grafik- und Asset-Pipeline

- Ich erstelle keine Grafiken selbst. Lege mir frühe Stilbeispiele und Alternativen zur Entscheidung vor, übernimm aber die Erstellung, den Import und die Integration der Assets.
- Empfohlener Start: prozedurale oder per Code erzeugte Unity-Assets. Parametrisierbare Insel, modulare Hausbauteile, Industrieobjekte, einfache Robotersilhouetten, Materialien und Platzhalter für UI-Symbole. Prüfe zuerst die Lesbarkeit im Kamerawinkel des Referenzbilds.
- Alternative Blender: Erzeuge und bearbeite ausgewählte Modelle per Blender oder Blender-Python. Definiere reproduzierbaren Unity-Import, Maßstab, Pivot, Materialzuordnung, Kollisionsgeometrie und bei Bedarf Rig oder LODs.
- Alternative Meshy: Schlage einen Workflow für ausgewählte Modelle vor, falls Zugang, Kosten und Nutzungsrechte geklärt sind. Plane Stilangleichung, Mesh-Bereinigung, Collider, Rigging bei Bedarf und Unity-Import ein. Verwende keine kostenpflichtigen Dienste und lade keine Projektdateien extern hoch, bevor ich dem zugestimmt habe.
- Halte Herkunft, Rechte und Generierungsschritte fest. Das Spiel muss mit lokal erzeugten Platzhaltern baubar bleiben, falls ein externer Dienst ausfällt. Die Grafikpipeline ist kein Grund, den ersten spielbaren Test zu blockieren.

## Etappen und Abnahme

Teile den Bau sinnvoll auf. Der folgende Ablauf ist ein Vorschlag, den du nach Prüfung des Workspaces anpassen kannst:

1. **Planung und Entscheidungen:** Umfang und Prioritäten festlegen, Widersprüche auflösen, erste Startrezepte und Prüfabläufe definieren.
2. **Technische Basis:** Unity-Projekt und Pakete, Testszene, prozedurales Gelände, Kamera und Eingaben, Client-Server-Verbindung und erster Speichertest.
3. **Erste spielbare Schleife:** Nahrung, Abbau, Inventar, Crafting, Flagge, Blueprint-First, Feuer und Hütte, Dunkelheit, Tod und Respawn. Zeige den Ablauf von einem frischen Spawn aus ohne Debug-Geschenke.
4. **Taktik und PvPvE:** Sicht und Deckung, Waffen, Tiere und Nexus, Beute und erste Weiterverarbeitung, Handel, fremde Baurechte, Basisangriffe und Wiederverbindung.
5. **Ausbau und Härtung:** weitere Progression, Bau-Tiers und Inhalte, Grafik, Ton und UX, Mehrspieler- und Lasttests, Dokumentation und Builds.

- Prüfe reproduzierbar mindestens: Startschleife mit einem gültigen Seed, Bauplan ohne Sofortbau, Fremdspieler ohne Baurecht, Upgrade desselben Bauteils, Deckung und Sicht, Nexus-Alarm, Tod und fremdes Looten, bestätigten und abgebrochenen Handel, Wiederverbindung und Erhalt des Weltstands nach Neustart.
- Nutze Unity Test Framework für geeignete EditMode- und PlayMode-Tests sowie Tests mit mehreren Clients für serverseitige Regeln. Ergänze manuelle Tests für Kameralesbarkeit, Bedienung und Spielgefühl. Markiere offen, was mangels Laufzeit oder Infrastruktur nicht getestet wurde.
- Liefere zum Abschluss eine Anleitung für Editor, Client, Server und Testabläufe, einen Überblick über Konfigurationsdaten und Assets sowie bekannte Grenzen. Nenne keine Funktion fertig, wenn nur das Menü oder ein Platzhalter dafür existiert.

**Deine erste Antwort:** Beschreibe den geprüften Ausgangszustand, schlage Umfang und Etappen vor und stelle die priorisierten Rückfragen für die erste Entscheidung. Setze danach die abgestimmten Etappen um.
