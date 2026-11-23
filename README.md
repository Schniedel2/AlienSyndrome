# Void Relay

Lokaler Top-down-Shooter in C# mit MonoGame. In der Koop-Mission kämpft ihr euch gemeinsam durch vier Sektoren einer Forschungsstation und trefft auf die Bosse Sentinel und Warden. Im Deathmatch treten Menschen und Bots in einer festen Arena gegeneinander an.

## Start unter Windows

Unter Windows startet `game.cmd` das Spiel nach einem aktuellen Release-Build. Zum Bauen aus dem Quellcode ist das .NET 10 SDK erforderlich:

```powershell
dotnet run -c Release
```

Die erste Wiederherstellung lädt MonoGame über NuGet. 2,5D-Modelle und den Montagepunkt-Standard findest du in `Content/Models`. Die sechs Partikelatlanten in `Content/Sprites/ParticleAtlases` enthalten je acht Varianten für Rauch, Flammen, Funken, Glitzer, Explosionen und Mündungsfeuer. Einzelbilder liegen in `Content/Sprites/Particles`. Im Ordner `Content/Audio` liegen 27 WAV-Varianten für Schüsse, Treffer, Explosionen, Pickups, Schleusen und Alarme. Du kannst die Dateien direkt austauschen.

## Steuerung

| Aktion | Tastatur und Maus | Xbox-kompatibles Gamepad |
| --- | --- | --- |
| Koop/Deathmatch wählen | Hoch/Runter oder Maus | Steuerkreuz hoch/runter |
| Deathmatch-Regel wählen | Links/Rechts | Steuerkreuz links/rechts |
| Deathmatch-Teilnehmer ändern | BildAuf/BildAb | LB/RB |
| In der Lobby beitreten / verlassen | Leertaste | A / B |
| Runde starten | Enter oder Startschaltfläche | Menü-Taste (Start) |
| Laufen | WASD | Linker Stick |
| Zielen | Maus | Rechter Stick |
| Schießen | Linke Maustaste oder linke Strg-Taste | RT oder RB |
| Heraus- / hineinzoomen im Koop | E / Q | LB / LT |
| Pause | Esc | Menü-Taste (Start) |
| Ton umschalten | F | X |
| Vollbild umschalten | F11 | |

Bis zu vier lokale Eingabegeräte können beitreten. Im Deathmatch füllen Bots die gewählte Kämpferzahl bis maximal acht auf. Mit Hoch/Runter wählst du Koop oder Deathmatch, mit Links/Rechts die Deathmatch-Regel und mit BildAuf/BildAb oder LB/RB die Teilnehmerzahl. Teamkampf startet mit mindestens vier Kämpfern und verändert die Anzahl in Zweierschritten. Die Modi sind Frag-Limit (10 Abschüsse), Zeitlimit (3 Minuten), letzter Überlebender (ohne Respawn) und Teamkampf (20 Team-Abschüsse). Die Arena bleibt für alle Regeln auf einem Bildschirm. Berühre einen Waffen-Pickup zum Waffenwechsel. Bleib im Koop kurz neben einer gefallenen Spielfigur stehen, um sie wiederzubeleben.

## Projekt

- `Game/` enthält Karten, Kollision, gemeinsame Kamera, Eingabedaten, KI und Kampfregeln.
- `Presentation/` enthält Grafik, Oberfläche und Sounds.
- `Presentation/BlockbenchRenderer.cs` lädt die Blockbench-Modelle direkt zur Laufzeit, hält sie in einer hohen orthografischen 3D-Ansicht und lässt Bodenpositionen mit der 2D-Logik übereinstimmen.
- `tools/SplitSpriteAtlas.ps1` zerlegt Spriteatlanten mit konfigurierbarer Spalten- und Zeilenzahl in einzelne Dateien.
- `tools/RepairSpriteAlpha.ps1` entfernt fast transparente Hintergrundpixel aus den Effektatlanten und erzeugt daraus saubere Einzel-Sprites.
- `RelayGame.cs` verbindet Eingabe, Simulation und Darstellung im MonoGame-Spiel.
- [SPIELKONZEPT.md](SPIELKONZEPT.md) hält Vorgaben und Entscheidungen fest. [TODO.md](TODO.md) enthält den Arbeitsstand.

Das Projekt nutzt aktuell die DesktopGL-Laufzeit. Ein Xbox-Build braucht ein eigenes Plattformprojekt und Zugriff auf Monogames private Xbox-Integration. Laut aktueller MonoGame-Dokumentation setzt dieser Zugang eine aktive ID@Xbox-Freigabe voraus; Spiel und Backend sind daher noch nicht auf einer Xbox getestet. [MonoGame Console Access](https://docs.monogame.net/articles/console_access.html) · [Microsoft: ID@Xbox-Onboarding](https://learn.microsoft.com/en-us/gaming/game-publishing/onboarding/onboarding-join-id-at-xbox)
