# POI 01 – Verlassene Waldhütte

Die Hütte ist fest in der Waldwelt und auf Survival platziert, 32 m östlich und 20 m nördlich der Startlichtung. Die Sonderkarten (Schießstand, Grasland und Ebene) bleiben unverändert.

- 4,8 × 4 m Innenfläche, niedriger Holzboden und offene Veranda.
- Freier südlicher Eingang, zwei Fenster, geneigtes Blechdach.
- Identische Kollision auf Server und Client; das clientseitige Cutaway blendet beim Betreten nur Dach und kameranahe Wände aus.
- Der Platz um die Hütte bleibt frei von natürlicher Vegetation und Spielerbauten. Es ist keine sichere Zone.
- Öffentliche POI-ID: `WoodlandPoi.HutId` (1).

## Loot-Anbindung

`WoodlandWorld.Hut` stellt drei dauerhafte `LootSlot_01`–`LootSlot_03`-Marker bereit. `WoodlandPoiHut.LootSlot(index)` liefert deren Weltposition; `WoodlandPoi.LootSlot(index)` liefert die lokale Position. Die Slots sind für Kisten bis etwa 0,8 × 0,8 m Grundfläche vorgesehen. Der mittlere Gang bleibt frei.

Am ersten Marker steht eine öffentliche Truhe mit einem Bogen und zehn Pfeilen. Sie wird serverseitig einmalig angelegt und über das vorhandene Lagersystem geöffnet und geplündert. Inhalt und Truhen-ID werden mit der Welt gespeichert; auch eine leere Truhe bleibt nach einem Neustart leer. Die beiden übrigen Marker sind für spätere Loot-Crates reserviert. Ein automatischer Loot-Respawn ist noch nicht aktiv. Der Seed bestimmt nur öffentlich sichtbare Geometrie und Marker, nicht die tatsächlichen Loot-Inhalte.

Der Geometrietest `WoodlandHutHasAReservedWalkableInteriorAndThreeLootSlots` prüft den freien Türdurchgang und die drei kollisionsfreien Kistenpositionen.
