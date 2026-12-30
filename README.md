# Void Relay

Lokaler Top-down-Shooter in C# mit MonoGame. In der Koop-Mission kämpft ihr euch gemeinsam durch vier Sektoren einer Forschungsstation und trefft auf die Bosse Sentinel und Warden. Im Deathmatch treten Menschen und Bots in einer festen Arena gegeneinander an.

Für eine größere Koop-Herausforderung wählst du im Koop-Menü „Leviathan“. Nach dem Ausrüstungsraum erwarten euch drei Bosswellen. Holt den Nachschub am geöffneten Schott. Im Finale legt der Koloss beim Aufladen kurz seinen verwundbaren Kern frei.

Unter „Einstellungen → Boss-Schusslinien“ kannst du die Vorschau auf Boss-Salven einschalten. Die Option ist standardmäßig aus und wird sofort gespeichert. Markierungen für Bodeneinschläge bleiben sichtbar.

## Start unter Windows

Unter Windows startet `game.cmd` das Spiel nach einem aktuellen Release-Build. Zum Bauen aus dem Quellcode ist das .NET 10 SDK erforderlich:

```powershell
dotnet run -c Release
```

Die erste Wiederherstellung lädt MonoGame über NuGet. 2,5D-Modelle und den Montagepunkt-Standard findest du in `Content/Models`. Die sechs Partikelatlanten in `Content/Sprites/ParticleAtlases` enthalten je acht Varianten für Rauch, Flammen, Funken, Glitzer, Explosionen und Mündungsfeuer. Einzelbilder liegen in `Content/Sprites/Particles`. Im Ordner `Content/Audio` liegen 27 WAV-Varianten für Schüsse, Treffer, Explosionen, Pickups, Schleusen und Alarme. Du kannst die Dateien direkt austauschen.

Das Hauptmenü bietet als ersten Eintrag die Sprachwahl Deutsch/English mit Flaggen-Piktogramm. Die Auswahl wird zusammen mit den Anzeigeeinstellungen dauerhaft gespeichert. Die UI-Texte laufen zentral über `GameText`.

## Steuerung

| Aktion | Tastatur und Maus | Xbox-kompatibles Gamepad |
| --- | --- | --- |
| Hauptmenü wählen | Hoch/Runter / Enter | Steuerkreuz / A |
| Sprache umschalten (erster Menüpunkt) | Links/Rechts / Enter | Steuerkreuz links/rechts / A |
| Deathmatch-Einstellungen öffnen | Tab oder Deathmatch-Karte | Rechtsstick-Klick oder Deathmatch-Karte |
| Deathmatch-Option wählen/ändern | Pfeile / Enter | Steuerkreuz / A |
| Spielerteam wählen | Links/Rechts im Team-Bildschirm | Steuerkreuz links/rechts |
| In der Lobby beitreten / verlassen | Leertaste | A / B |
| Anleitung öffnen | F1 | LB |
| Einstellungen öffnen | F2 | Y |
| Runde starten | Enter oder Startschaltfläche | Menü-Taste (Start) |
| Laufen | WASD | Linker Stick |
| Zielen | Maus | Rechter Stick |
| Schießen | Linke Maustaste oder linke Strg-Taste | RT oder RB |
| Spieler-Ping / Figur finden | H | Y |
| Heraus- / hineinzoomen im Koop | E / Q | LB / LT |
| Pause | Esc / P | Menü-Taste (Start) |
| Vollbild umschalten | F11 | |
| Einstellungen in der Lobby öffnen | F2 | Y |

Bis zu vier lokale Eingabegeräte können beitreten. Das Hauptmenü zeigt Koop, Deathmatch, Einstellungen, Anleitung und Spiel beenden als eigene Menüpunkte. Pfeile/Steuerkreuz wählen; Enter/A öffnet. Ein neues Gamepad tritt mit A bei; ein bereits beigetretener Spieler kann A zur Menüübelegung verwenden. Gamepad-Start startet den aktuell ausgewählten Spielmodus. F1 oder Gamepad-LB öffnet im Startmenü die Anleitung. Sie hat getrennte Seiten für Kurzanleitung, Waffen und Schilde; die Waffenseite zeigt zwei Spalten. Links/Rechts oder Gamepad-Steuerkreuz blättert durch die Seiten, A geht weiter. Beschreibungen und Upgrade-Effekte kommen direkt aus den Spieldaten. Im Spiel sendet H oder Gamepad-Y einen Positions-Ping in der Farbe des Spielerplatzes, damit du deine Figur wiederfindest. Y öffnet nur in der Lobby die Anzeigeeinstellungen. Im Koop öffnet Start die Missionsauswahl mit der ganzen Kampagne oder einem der vier einzelnen Bereiche. Im Deathmatch öffnet Start die aktuelle Einstellung; Start im Einstellungsmenü beginnt das Match. Öffne alternativ auf der Deathmatch-Karte mit Tab, Rechtsstick-Klick oder Mausklick das Setup. Dort stellst du Spielmodus, Arena und Teilnehmerzahl jeweils direkt ein; Teammodi halten die Teilnehmerzahl gerade. Vor dem Start eines Teammodus listet der Team-Bildschirm alle Spieler und Bots vertikal. Die Teams heißen nach ihrer Farbe BLAU, ROT, GRÜN und GELB; aktuell spielen die Modi mit BLAU gegen ROT. Mit Links/Rechts oder dem Steuerkreuz weist du Spieler zu; die Karte gleitet zur gewählten Teamseite. Bei Bots stehen Name und Stärke von 1 bis 5 dabei, sodass du auch sie gezielt zuordnen kannst. Die Teamverteilung bleibt für das nächste Match erhalten. In regulären Teammodi müssen beide Seiten gleich groß sein; sonst ist „Match starten“ gesperrt und die Zähler zeigen die fehlenden Spieler. BLAU startet und respawnt links, ROT rechts. Figuren tragen die Teamfarbe; ein zusätzlicher Ring zeigt die Spielerplatzfarbe. Die Team-Punktzahl steht während der Partie oben im HUD unter den Farbenamen. Die GIESSEREI wird vollständig auf einem Bildschirm gezeigt; die Kamera zoomt dafür weiter heraus. Die Modi sind Frag-Limit (10 Abschüsse), Zeitlimit (3 Minuten), letzter Überlebender (kein Respawn), Teamkampf (20 Team-Abschüsse), Team-Deathmatch (3 Minuten), King of the Hill (Kontrollpunkt wechselt alle 36 Sekunden), Juggernaut (ein schwer gepanzerter Jäger wechselt nach einem Abschuss). Jede Arena hat drei Waffenupgrade-Pickups und je einen Pickup für vier Schilde; ein Schild-Pickup wird nur bei ausgeschaltetem Schild eingesammelt und aktiviert ihn sofort. Solange er aktiv ist, bleibt jeder Schild-Pickup liegen; abgelaufene Schilde verfallen und können nicht bevorratet werden. Permanente Pickups erscheinen nach neun Sekunden wieder. Waffen-Upgrades verbessern die aktuell ausgerüstete Waffe. Reflektor (Cyan) reflektiert frontale Treffer und hält 100 HP. Der Rotorschild (Grün) rotiert 5,2 Sekunden und erhält pro blockiertem Treffer an dieser Stelle eine mitrotierende 30°-Lücke; er hat keine Gesamt-HP. Der HP-Puffer (Gold) absorbiert bis zu 100 Schaden und bleibt bis zu acht Sekunden aktiv. Das Frontschild (Orange) bildet eine 180°-Barriere. Die übrigen Schilde haben sichtbare HP und zerbrechen bei 0 HP. Berühre einen Waffen-Pickup zum Waffenwechsel. Bleib im Koop kurz neben einer gefallenen Spielfigur stehen, um sie wiederzubeleben.

In der Lobby öffnet F2 oder Y die Einstellungen. Mit Hoch/Runter und Links/Rechts wählst du eine Auflösung und den Fenstermodus. Über „Anwenden“ übernimmst du die Auswahl. Das randlose Vollbild füllt den Monitor in seiner aktuellen Auflösung aus. Die eingestellte Auflösung bestimmt beim Wechsel zurück die Fenstergröße. Unter Spielernamen kannst du für die Plätze 1-4 bis zu zehn Zeichen speichern. Die Namen folgen dem Spielerplatz, auch wenn ein anderer Controller beitritt. F11 schaltet Vollbild direkt um. Anzeige und Namen werden unter `%LOCALAPPDATA%\VoidRelay\settings.json` gespeichert und beim nächsten Start geladen.

Wenn sich ein Gamepad während einer Partie trennt, bleibt sein Spielerplatz erhalten. Drücke **A** auf einem freien Gamepad, um den angezeigten Platz zu übernehmen. Setze das Spiel danach mit **Start** fort.

## Automatische Prüfungen

Der [Windows-Workflow](.github/workflows/windows-ci.yml) baut Release, prüft die kopierten Spieldateien und führt die xUnit-Tests aus. Er läuft bei Pushes auf `main`, bei Pull Requests nach `main` und per manuellem Start. Der Testbericht steht beim jeweiligen Lauf unter „Artifacts“.

Lokal genügen `dotnet build AlienSyndrome.csproj -c Release` und `dotnet test Tests/VoidRelay.Tests.csproj -c Release`.

## Horde

Wähle **Horde** im Hauptmenü. Die Gruppe verteidigt das **Quarantänedeck** auf einem gemeinsamen Bildschirm. Du kannst Angriffe aus allen Richtungen oder nur aus Osten wählen und freie Plätze bis zu einer Gruppe von vier Kämpfern mit Bots füllen.

Jede dritte Welle bringt einen Boss. Nach einer Welle habt ihr elf Sekunden für Nachschub in der Mitte. Farbige Upgrade-Chips tragen eure Spielplatznummer und verbessern die aktuell ausgerüstete Waffe. Mit MK IV dient der Chip zur Heilung. Gefallene können im Kampf wiederbelebt werden und kehren nach der Welle zurück, wenn jemand überlebt. Wenn alle fallen, zeigt das Spiel eure abgeschlossenen Wellen und besiegten Aliens.

Die Horde-Lobby zeigt den lokalen Rekord für eure gewählte Angriffsrichtung und die Anzahl an Menschen und Bots. Sobald ihr eine vollständig überstandene Welle mehr als bisher schafft, speichert das Spiel den neuen Rekord. Auf dem Ergebnisbildschirm wird er hervorgehoben.

## Schaltersturm

Wähle im Deathmatch-Menü **Schaltersturm** und sechs oder acht Kämpfer. Zwei blaue Verteidiger haben auf ihrer Seite Laser-Minigun-Pickups und bekommen einen Punkt pro Abschuss. Die roten Angreifer bekommen einen Punkt, wenn sie den Schalter in der blauen Basis aus der Nähe mit **E** oder **Gamepad-A** drücken. Nach einem Punkt lädt der Schalter fünf Sekunden nach. Nach drei Minuten gewinnt die Seite mit mehr Punkten.

Im Schaltersturm sind **Andockring** und **Frachtmaze** auswählbar. Ist die bisherige Arena für den gewählten Modus ungeeignet, wechselt das Menü auf die erste passende Arena.

Schüsse und ausgelöste Sprengfässer treffen in Teammodi gegnerische Spieler. Giftgas und Säure sind neutrale Gefahren. Granaten können oberhalb eines Schildes vorbeifliegen. Berühren sie einen Schild, behalten sie ihre Zündzeit beim Abprallen oder Liegenbleiben.

## Deathmatch-Arenen

| Arena | Grundriss |
| --- | --- |
| Andockring | Versetzte Panzerwände trennen die Ladegassen und lassen Durchgänge zur Mitte; kein Reaktorblitz an der mittleren Schleuse. |
| Reaktorring | Vier Energieanlagen umgeben die zentrale Reaktorkammer. Ein Rundweg verbindet die Außenflanken. |
| Frachtmaze | Versetzte Stationswände, Container und Server bilden kurze Sichtlinien und miteinander verbundene Lagergassen. |
| Gießerei | Die größte Karte bietet breite Außenrouten und Deckung zwischen Antrieben, Reaktoren und Panzerwänden. |

Die gesamte Arena bleibt auf einem Bildschirm. Jede Karte hat eigene Positionen für Waffen, Schilde, Upgrades und die wechselnden Kontrollpunkte. Die erste Kontrollposition ist zugleich der Startpunkt der Laser-Minigun in beiden Juggernaut-Varianten.

In Deathmatch-Arenen kündigen farbige Ventilmarkierungen Giftgasstöße an. Dampf ist harmlos, Giftgas verursacht Schaden im grünen Ausstoßkorridor. Über Kopf verlaufen Rohrleitungen mit Bodenaufstieg, Querstrecke und Abstieg. Reaktoren laden sichtbar auf, zappen den ersten Kämpfer im Nahbereich und entladen sich danach mit einem senkrechten Blitz. Schleusen öffnen und schließen in festen Zyklen; ein roter Rahmen kündigt den Wechsel an. Flache Lüfter können überlaufen werden, hohe Lüfter blockieren den Weg.

## Schrift

Die UI verwendet Rajdhani Medium aus Content/Fonts, eine klar lesbare, kondensierte Schrift für das Sci-Fi-Menü. Die Datei Content/Fonts/OFL.txt enthält die SIL Open Font License 1.1.

## Projekt

- `Game/` enthält Karten, Kollision, gemeinsame Kamera, Eingabedaten, KI und Kampfregeln.
- `Presentation/` enthält Grafik, Oberfläche und Sounds.
- `Presentation/BlockbenchRenderer.cs` lädt die Blockbench-Modelle direkt zur Laufzeit, rendert sie mit zentraler Perspektivprojektion und hält Bodenpositionen mit der 2D-Logik übereinstimmend.
- `tools/SplitSpriteAtlas.ps1` zerlegt Spriteatlanten mit konfigurierbarer Spalten- und Zeilenzahl in einzelne Dateien.
- `tools/RepairSpriteAlpha.ps1` entfernt fast transparente Hintergrundpixel aus den Effektatlanten und erzeugt daraus saubere Einzel-Sprites.
- `RelayGame.cs` verbindet Eingabe, Simulation und Darstellung im MonoGame-Spiel.
- [SPIELKONZEPT.md](SPIELKONZEPT.md) hält Vorgaben und Entscheidungen fest. [TODO.md](TODO.md) enthält den Arbeitsstand.

Das Projekt nutzt aktuell die DesktopGL-Laufzeit. Ein Xbox-Build braucht ein eigenes Plattformprojekt und Zugriff auf Monogames private Xbox-Integration. Laut aktueller MonoGame-Dokumentation setzt dieser Zugang eine aktive ID@Xbox-Freigabe voraus; Spiel und Backend sind daher noch nicht auf einer Xbox getestet. [MonoGame Console Access](https://docs.monogame.net/articles/console_access.html) · [Microsoft: ID@Xbox-Onboarding](https://learn.microsoft.com/en-us/gaming/game-publishing/onboarding/onboarding-join-id-at-xbox)
