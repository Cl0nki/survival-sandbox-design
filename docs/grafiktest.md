# Nexus Yard – lokaler Grafiktest

**Windows:** `Game\Builds\Windows\NexusYard.exe` starten. Der Ordner daneben mit den Spieldaten muss erhalten bleiben. Alternativ im Workspace `.\tools\yard.ps1 -Play` ausführen.

**Unity:** In Unity Hub das Verzeichnis `Game` mit Editor `6000.7.1f1` öffnen. In `Assets` die Szene `Yard` doppelklicken, Play drücken und die Game-Ansicht fokussieren. Die Umgebung entsteht erst im Play-Modus. `Sandbox → Prepare visual test` richtet bei Bedarf die Testszene und den Renderer ein; vor dem Aufruf andere Szenen speichern.

## Was lässt sich beurteilen?

Die Belegung folgt [tastenbelegung.md](tastenbelegung.md). Im Grafiktest sind davon nur Bewegung, Kamera und die Haltungen aktiv.

- **WASD** oder **Pfeiltasten** laufen kamera-relativ. Die Maus richtet die Figur unabhängig davon aus.
- **Shift** sprintet, solange Ausdauer da ist. **Strg** halten duckt. **Q** / **E** halten lehnt nach links oder rechts.
- **Mittlere Maustaste** halten und horizontal ziehen dreht die Kamera frei um die Figur, auch über mehrere volle Umdrehungen. Beim Loslassen bleibt der Blickwinkel erhalten. **Z** oder **Y** dreht von dort 90° nach links. **Mausrad** zoomt.
- **1–0** wählen einen Hotbar-Slot. Inventar, Kampf, Interaktion und Bauen sind in diesem Test noch nicht vorhanden.
- **F1** öffnet die Debug-Anzeige. **Esc** schließt sie, sonst beendet Esc den Windows-Player.
- Nur für diesen Grafiktest: **N** wechselt Tag und Nacht, **P** vergleicht Perspektive und Orthografie.

Vom Feuerplatz über die Veranda durch den mittleren Türrahmen ins Forsthaus laufen. Beim Betreten werden das Flachdach und die kameraseitigen Wände ausgeblendet. Beim Verlassen erscheinen sie wieder. Die Kollisionen bleiben aktiv und die Bäume bleiben auch dann sichtbar, wenn sie die Figur verdecken. Am Holzschuppen alle vier Kameraseiten prüfen und mit **P** wiederholen. Bei Nacht prüfen, ob sich der Weg zur beleuchteten Veranda noch gut erkennen lässt.

Der Forstposten ist ein lokaler Kameratest mit vereinfachten Kollisionen, kein vernetztes Spiel. Kein tatsächliches Sammeln, Bauen, Kochen, Schaden, Gegnerverhalten, Speichern oder serverseitiger Sichtfilter. Nacht und Feuer dienen nur der Lichtprobe. Der Waldboden ist eine feste Testfläche, keine prozedurale Waldwelt. Sprint, Ducken und Lehnen sind Haltungsproben ohne Kampfregeln.

## Wiederholen

Unity schließen. In PowerShell vom Workspace aus:

```powershell
.\tools\yard.ps1 -ExportProps -Build -Capture
.\tools\yard.ps1 -Play
```

Die Schalter sind unabhängig. `-ExportProps` benötigt Blender 5.2 und die lokal bereitgestellten Quellpakete; ohne Export und ohne bereits erzeugte Dateien verwendet die Szene einfache Ersatzkörper. `-Build` baut nur den Windows-Client. Für Bilder braucht Windows eine aktive Grafiksitzung. Logs: `Game\Build.log`, `Game\Capture.log`. Abweichende Installationspfade lassen sich mit `-Blender` und `-Unity` angeben.

`-Capture` startet den gebauten Client, schreibt acht PNGs in `Game\Builds\Shots` und beendet ihn. **0** Lager, **1** Nacht, **2** Holzschuppen, **3–5** die drei weiteren Blickwinkel am Lager, **6** Waldweg orthografisch, **7** Innenraum. Im letzten Prüffall läuft der CharacterController durch den Eingang. Die Prüfung schlägt fehl, wenn die Projektion nicht umschaltet, die Figur den Innenraum nicht erreicht, das Dach sichtbar bleibt oder eine Aufnahme fehlt. Die Bilder müssen zusätzlich visuell beurteilt werden; die Prüfung simuliert keine Tastatur- oder Mauseingaben.

## Herkunft und Aufbau

- Animpic Studio, [POLY – Lite Survival Collection](https://animpicstudio.itch.io/poly-lite-survival-collection-unity-ue-godot), [Lizenz](https://www.animpic.studio/license). Nutzerdownload in `assets/`. Die Rohdaten und Exporte bleiben lokal und gehören nicht in öffentliche Repositories. Die separate `.unitypackage` liegt unter `assets offen/` und wird nicht zusätzlich importiert.
- Collection #3 liegt lokal unter `assets/POLY_Collection3`. Nature Pack bleibt unter `assets/POLY_NaturePack_Blender/BlenderData`. Die Unity-Pakete werden nicht komplett ins Projekt importiert. [Extrakt](../tools/extract_collection.py) und [Survival-Export](../tools/export_survival.py) übernehmen nur eine Auswahl für den Grafiktest. Fantasy-Camp, Sci-Fi-, Gewehr-, Subway- und Builder-Pakete liegen unter `assets offen/`. Tower- und Fantasy-House-Texturen speisen die Stein- und Holzflächen. POLY Sci-Fi Character fehlt im lokalen Download.
- [Blender-Export](../tools/export_props.py): zehn benannte Objekte auswählen, Anzeige-Drehung und Skalierung einbacken, Pivot unten mittig, FBX mit Y nach oben und gemeinsamer Farbtextur in `Game/Assets/Resources/Animpic`. Die Quelldatei bleibt unverändert. Im Test entspricht eine Unity-Einheit einem Meter; einzelne Kleinteile sind für die Lesbarkeit vergrößert. Keine Rigs oder LODs für diese statischen Requisiten.
- [Nature-Export](../tools/export_nature.py) verbindet Stamm und Laub ausgewählter Bäume und Büsche. Laub, Farne und Gras nutzen Alpha-Clip statt der Original-Foliage-Shader.
- Die ithappy-Clips aus `assets/sound` liefern Wald, Schritte und Feuer. Die Klangbank unter `.\tools\soundbank.ps1` wählt und stimmt die Clips; `tools/extract_ithappy_sound.ps1` legt die verwendeten Dateien nach `Game/Assets/Resources/WoodlandSound`. Ohne sie bleibt der Grafiktest stumm.
- Die Wände, Fenster, Bodenplatten und der offene Türrahmen stammen aus dem Construction Kit. Der Survival-Charakter trägt ein festes Waldarbeiter-Outfit mit Rucksack. Idle kommt aus dem Charakter-FBX. Gehen, Rennen und Sprinten nutzen die lokalen Humanoid-Clips mit acht Richtungen, während die Figur aufrecht der Maus folgt. Ducken senkt diese Laufpose. Der Nahkampfschlag bleibt der lokale Blender-Clip. Kein Customizer.
- [Geometrie](../Game/Assets/YardGeometry.cs) bündelt statische Details nach Material. [Umgebung](../Game/Assets/YardScene.cs) erzeugt lokal Waldweg, Forsthaus, Holzschuppen, Feuerplatz und separate Kollisionskörper. [Steuerung](../Game/Assets/YardPreview.cs) verwendet Input System, CharacterController und Cinemachine. Die Szene nutzt Standardmaterialien der URP ohne eigenen Vollbildeffekt.
