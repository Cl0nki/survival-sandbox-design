# Auftrag: Survival Sandbox

Gültige Planung: [projektplan.md](projektplan.md). Was im Waldtest bereits gilt, ist die Regel.

## Ziel

Spielbares PvPvE-Survival in Unity 6. Persistente Seed-Welt, Dedicated Server, leerer Start, Hunger ab Spawn, exklusives Flaggenbaurecht, Bauplan vor Material, Upgrade am selben Objekt. Keine sicheren Zonen. Essen heilt nicht.

Das erste Biom ist der Wald. Weitere Biome folgen. Nexus bleibt die spätere Bedrohung. Durst und Temperatur kommen später. Ressourcen und Tiere wachsen nach. Die Welt läuft weiter.

## Zusammenarbeit

- Vorhandenen Workspace, Unity-Stand, Pakete und Assets prüfen.
- Persönliche Designentscheidungen mit dem Nutzer klären, technische Empfehlungen davon trennen.
- Bereits entschiedene Punkte nicht erneut aufmachen.
- Entscheidungen in `docs/projektplan.md` festhalten.
- Lokal vorhandene Animpic-Grafik und ithappy-Töne verwenden. Keine Projektdateien extern übertragen und keine kostenpflichtigen Dienste ohne Freigabe.

## Aktueller Stand

Der Waldtest unter `Game/` ist der spielbare Technikstand. Start mit `Woodland.exe` im Projektstamm: **Spiel starten** öffnet die Kartenwahl im Client. Bauen von Vorschau oder Standard über `Build.cmd` oder `.\tools\woodland.ps1`. Ohne Kartenwahl: Wald `.\tools\woodland.ps1 -Play`, Survival `.\tools\survival.ps1`, Schießstand `.\tools\range.ps1`, Grasland `.\tools\meadow.ps1`, Ebene `.\tools\plains.ps1`. Beschreibung in [waldtest.md](waldtest.md).
