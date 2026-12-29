# survival-sandbox-design

PvPvE-Survival in Unity. Gültige Planung: [docs/projektplan.md](docs/projektplan.md).

Erstes Biom ist der Wald. Spielbarer Techniktest: [docs/waldtest.md](docs/waldtest.md).

`Start.cmd` öffnet den Client. **Spiel starten** öffnet die Kartenwahl: Waldwelt, Schießstand, Tierweide oder Grasland. Bauen bleibt bei `.\tools\woodland.ps1 -Build` bzw. `-BuildPreview`, oder über `.\tools\launcher.ps1`.

Die bisherigen Startskripte bleiben für Tests und Sonderfälle:

```powershell
.\tools\woodland.ps1 -Play
.\tools\range.ps1
.\tools\fauna.ps1
.\tools\meadow.ps1
```
