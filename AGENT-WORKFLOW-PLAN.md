# Agentgestützter Entwicklungsworkflow: Integrationsplan

## Ziel und Ist-Stand

Void Relay ist ein lokales MonoGame-Spiel auf .NET 10 (`MonoGame.Framework.DesktopGL` 3.8.5.1). `RelayGame` ist der MonoGame-Host und verbindet Eingabe, `Session`-Simulation und Darstellung. Die Spielregeln und Level liegen in `Game/`; `Presentation/` zeichnet und spielt Audio ab. `Content/` enthält Assets, die zur Laufzeit aus dem Ausgabeverzeichnis geladen werden.

Es gibt derzeit kein Testprojekt, keine Solution-Datei und keine CI-Workflowdatei. `TODO.md` ist die bestehende zentrale Aufgabenliste. Der dokumentierte Release-Build lautet `dotnet build AlienSyndrome.csproj -c Release`; `game.cmd` baut und startet die Windows-Anwendung. `Program.cs` protokolliert unbehandelte Ausnahmen nach `crash.txt`. Die Simulation akzeptiert bereits `Controls` und einen variablen Zeitschritt, aber `Session` und die Modelltypen sind `internal`, Zufall wird an mehreren Stellen neu erzeugt und die Eingabe-/Spielzustände des Hosts sind privat. Dadurch sind reine Simulationstests möglich, aber deterministische Tests und Agentensteuerung brauchen schmale Test- und Debug-Schnittstellen.

## Leitplanken

- Die bestehende Architektur beibehalten: Simulation in `Game/`, MonoGame-Ein-/Ausgabe in `RelayGame` und `Presentation/`.
- Keine Gameplay-Änderung als Teil der Infrastrukturarbeit. Bestehende Koop-, Deathmatch-, Waffen-, Gegner-, Kollisions- und Kamerafunktionen zuerst durch Regressionstests absichern.
- Test- und Debugcode darf im normalen Spielbetrieb weder Eingaben noch Zufall, Timing, Rendering oder Audio verändern. Entwicklungsfunktionen nur explizit aktiviert bereitstellen.
- `TODO.md` bleibt die Aufgabenquelle. Aufgaben in kleine, abgrenzbare Schritte mit Akzeptanzkriterien teilen; unabhängige Schritte können separat bearbeitet werden.

## Plan für automatisierte Tests

### Phase 1: Testprojekt und schmale Zugriffsgrenze

1. Ein `Tests/AlienSyndrome.Tests.csproj` für .NET 10 anlegen und auf die bestehende Anwendung referenzieren. Zunächst kein Aufteilen der Anwendung in zusätzliche Runtime-Projekte.
2. Internals gezielt für die Testassembly freigeben, zum Beispiel über `InternalsVisibleTo`; keine Spiellogik für Tests öffentlich machen.
3. Ein etabliertes .NET-Testframework auswählen und die Paketversionen festschreiben. Restore, Build und Test sollen lokal mit `dotnet test Tests/AlienSyndrome.Tests.csproj` ausführbar sein.
4. Einen `Random`-Seed optional in die Simulation beziehungsweise ihre Zufallsquellen injizieren. Der Standardkonstruktor bleibt unseeded und behält damit das aktuelle Spielverhalten.

### Phase 2: Testabdeckung nach Risiko

1. **Deterministische Regeln:** `DeathmatchRules`-Grenzwerte, Teamspieler-Normalisierung, Rundenziele, Waffenwerte und Upgrade-Obergrenzen.
2. **Kollision und Navigation:** Levelgrenzen, Bewegung gegen Quader/Fässer/Tore, niedrige Deckung für Projektile, Sichtlinien und Pfad-Neuberechnung nach `Level.Version`.
3. **Simulationsabläufe:** reproduzierbare `Session.Update`-Schritte mit kontrolliertem `dt` und Eingaben; Koop-Wiederbelebung/Wellen/Schleusen sowie Deathmatch-Abschuss, Respawn, Eliminierung und Rundenergebnis.
4. **Regressionen für vorhandene Systeme:** Granatenflug/Zünder, Pickups und Upgrade-Persistenz, Barrel-Zustände, Spielerzahl und lebende Spieler im Kamerafokus.
5. **Assets:** automatisierte Prüfung, dass referenzierte Sprites/WAVs/Modelle existieren und `.bbmodel`-JSON, Locator und Mesh-/UV-Struktur lesbar sind. Die Prüfung soll keine Grafikkarte oder `Game`-Initialisierung benötigen.

Tests sollen Zustände und Regeln prüfen, nicht konkrete GPU-Pixel. Screenshot-/Rendervergleiche sind ein späterer optionaler Schritt, da sie Treiber- und Plattformunterschiede mitbringen.

### Phase 3: CI

Eine GitHub-Actions-Pipeline für Pull Requests und Änderungen am Hauptbranch ergänzen. Sie richtet .NET 10 ein, stellt Pakete wieder her, baut `AlienSyndrome.csproj` in Release und führt das Testprojekt aus. Asset-Validierung läuft ohne MonoGame-Fenster. Der grafische Windows-Start bleibt zunächst ein manueller Smoke-Test; CI soll kein interaktives Fenster oder Gamepad benötigen.

## Plan für die lokale Debug-Schnittstelle

### Oberfläche und Transport

1. Ein kompaktes In-Game-Debug-Overlay per `F3` schalten. Standardmäßig aus. Es zeigt mindestens FPS/Updatezeit, Modus, Seed, Sektor/Welle, Kamera-Zentrum/Zoom sowie Anzahl und ausgewählte Zustände von Spielern, Aliens, Schüssen und Pickups.
2. Eine lokale Agentenschnittstelle über eine benannte Pipe mit JSON-Lines-Protokoll bereitstellen. Keine Netzwerkbindung und keine zusätzliche Serverabhängigkeit. Der Server startet nur bei explizitem `--debug`-Startparameter oder einer gleichwertigen Entwicklungsoption.
3. Pipe-Eingaben werden in eine threadsichere Warteschlange gelegt und ausschließlich im MonoGame-Update-Thread ausgeführt. Antworten liefern unveränderliche Zustands-Snapshots; Render- und Simulationsobjekte werden nicht direkt aus dem Pipe-Thread verändert.
4. Eine kleine Client-Hilfe unter `tools/` soll Status lesen, lokale Spieleraktionen einspeisen und eine benannte Testsituation anfordern können. Die Befehlsschnittstelle versionieren und dokumentieren.

### Befehlsumfang und Schutz

- Erste Stufe: `snapshot`, `pause`, `resume`, `step` (ein fester Simulationsschritt), kontrollierte Spieleraktionen und Auswahl eines reproduzierbaren Test-Seeds.
- Zweite Stufe: ausdrücklich benannte Szenarien für Arena, Koop-Welle, Boss, Pickup/Upgrade, Kollision und Granatenflug; optional Screenshot-Aufnahme nach `artifacts/debug/`.
- Mutierende Befehle nur im Debugmodus annehmen. Im normalen Start bleiben Overlay, Pipe und Debugkommandos deaktiviert. Alle Antworten enthalten Protokollversion und eindeutige Fehler statt stillschweigend ungültige Befehle auszuführen.
- Debug-Szenarien erzeugen nur Laufzeitzustand und verändern keine gespeicherten Assets oder Spieldateien.

## Reihenfolge und Abnahmekriterien

1. Baseline und Testzugriff ergänzen; bestehende Anwendung unverändert baubar und startbar halten.
2. Deterministische Regeln und Levelkollisionen testen, danach Session-Abläufe und Asset-Validierung ergänzen.
3. CI erst aktivieren, wenn lokaler Restore, Release-Build und Tests reproduzierbar laufen.
4. Debug-Overlay und Pipe unabhängig ergänzen; zuerst lesende Snapshots, anschließend kontrollierte Eingabe und Szenarien.
5. `AGENTS.md` und `README.md` mit finalen Befehlen/Startoptionen aktualisieren. TODO-Punkte erst nach bestandenen automatischen Checks und dem jeweils vorgesehenen manuellen Smoke-Test abschließen.

Abgenommen ist die Integration, wenn ein sauberer Checkout Build und Tests ausführen kann, CI dieselben Prüfungen ausführt, der Debugkanal nur explizit aktiviert startet, Agenten reproduzierbare Zustände lesen/steuern können und die existierenden Spielmodi weiterhin ohne Debugoption normal starten.

## Noch offene Entscheidungen

- Testframework und konkreter CI-Runner sind noch nicht ausgewählt.
- Namen und Schema der Pipe-Kommandos sowie die genaue Liste der Startoptionen sind vor Implementierung festzulegen.
- Ob Debug-Screenshots in CI benötigt werden, bleibt offen; zuerst sollte die GPU-unabhängige Regel- und Assetprüfung genügen.
