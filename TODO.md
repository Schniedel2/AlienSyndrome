# TODO

## Sprache

- [x] Deutsch/Englisch als dauerhaft gespeicherte Sprachwahl im obersten Hauptmenüpunkt mit Flaggen-Piktogramm ergänzen; UI-Texte zentral über `GameText` übersetzen.
- [ ] Sprachwechsel in Lobby, Coop, Deathmatch, Anleitung, HUD und Ergebnisbildschirm manuell auf Vollständigkeit und Textüberläufe prüfen.

## Vorgeschlagene nächste Schritte

- [ ] Leviathan mit einem, zwei und vier Spielern spielen und festhalten, welche Angriffe, Nachschubpunkte und Wiederbelebungen die Zusammenarbeit fördern.
- [ ] Nach Entscheidung über den Koop-Fokus eine Boss-Halle für „Leviathan: Brutkammer“ mit markierter Stromschiene, Reaktorkonsole, sichtbarem Trefferfenster und Neustart am Halleneingang erproben. Solo-Variante und gemeinsame Kamera mitprüfen. Entwurf in `SPIELKONZEPT.md`.

## Erster Prototyp

- [x] Spielvorgaben und Prototyp-Entscheidungen in SPIELKONZEPT.md festhalten.
- [x] C#- und MonoGame-Desktopprojekt einrichten.
- [x] Gemeinsame Kamera mit Zoomlimit, Sichtpuffer, Abstandsgrenze und manuellem Zoom umsetzen.
- [x] Scrollendes Koop-Level mit Wellen, Schleusen, Wiederbelebung sowie Sentinel und Warden umsetzen.
- [x] Neun Spielerwaffen mit unterschiedlichen Schussmustern und Waffen-Pickups umsetzen.
- [x] Einzelbild-Arena mit bis zu acht Kämpfern, Bots, Respawns und Abschusswertung umsetzen.
- [x] Frag-Limit, Zeitlimit, letzter Überlebender und Teamkampf mit wählbarer Teilnehmerzahl ergänzen.
- [x] Menü, HUD, Sound und Leuchteffekte umsetzen.
- [x] Windows-Release bauen. Im Simulationstest Kamera, Abstandsgrenze, Wiederbelebung und Pickup prüfen, die Koop-Mission mit beiden Bossen abschließen und Deathmatch bis zum Rundensieg laufen lassen.
- [x] WAV-Dateien mit drei Varianten je Soundeffekt bereitstellen und im Spiel laden.
- [x] Kamerawinkel von 45 bis 90 Grad in den Einstellungen anbieten und dauerhaft speichern.
- [x] Boss-Schusslinien als gespeicherte Anzeigeoption ergänzen. Standard aus, Bodeneinschläge bleiben sichtbar. Menü und beide Renderzustände geprüft.
- [x] Zuletzt gewählte Spielart, Deathmatch-Modus, Arena, Teilnehmerzahl und Koop-Mission speichern; Teamzuweisungen flüchtig halten.
- [x] Editierbare WAV-Platzhalter für Dampfventil, Giftgas, Reaktorladung, Spielerblitz und Himmelsentladung ergänzen.

## Grafik auf 2,5D mit hoher Draufsicht umstellen

### 1. Perspektive festlegen und eine Testszene bauen

- [x] 3D-Modellstandard für eine geneigte zentrale Perspektivkamera, aufrechte Volumen und die flache XZ-Bewegungsebene festlegen.
- [x] Benannte Knochen und Effekt- und Ausrüstungsanker für Marine und Aliens definieren.
- [x] Spielfeld, Bildschirmrand und 3D-Ansicht getrennt halten. Die Kamera schaut aus einem festen hohen Winkel auf das Spielfeld; Bodenpositionen bleiben an der 2D-Bewegungsebene ausgerichtet.
- [x] Die 2D-Bewegung und Kollisionsregeln für eine einzige begehbare Ebene beibehalten. Figuren drehen sich auf dieser Ebene. Brücken und überlagerte Spielbereiche bleiben ausgeschlossen.
- [x] Testszene mit Boden, Marine, Alien, Waffen und Quaderhindernissen in den spielbaren Koop- und Arenalevels integrieren.
- [ ] Kameraabstand und Modellgröße so abstimmen, dass Gegner, Pickups und Schüsse auch bei maximalem Koop-Zoom klar erkennbar bleiben.
- [ ] Perspektivische Ausrichtung, Boden-Tiles, Partikel, Mausziel, Schatten und große Deathmatch-Arena visuell über verschiedene Zoomstufen prüfen.
- [x] Renderreihenfolge festlegen. Boden und Schatten zuerst zeichnen, darauf die 3D-Modelle und zuletzt Licht, Partikel, HUD und Text.

### 2. Modell- und Animationsworkflow einrichten

- [x] Blockbench-Projektdateien mit gemeinsamem Maßstab, Weltachsen, Ursprung, benannten Knochenhierarchien und Blickrichtung erzeugen.
- [x] `.bbmodel`-Laufzeitimport als eigenen MonoGame-JSON-Renderer einrichten.
- [x] Einen detaillierten, organisch geformten Marine-Prototyp als 3D-Charakter erstellen. Rüstung, Helm, Arme und Beine sind klar getrennte Meshes.
- [x] Primären Waffen-Mount und Waffen-Mündungsanker aus den Modellen laden; Waffen am Hand-Mount befestigen.
- [x] Prozedurale Idle-, Lauf-, Ziel-, Rückstoß-, Treffer-, Fall- und Wiederbelebungsbewegungen anbinden. Aufrechte Figuren drehen sich zur Zielrichtung, die Waffe sitzt am Hand-Mount und das Mündungsfeuer nutzt den Mesh-Anker.
- [ ] Bewegungen mit gestalteten Blockbench-Keyframes für acht Laufrichtungen, Feuerfolgen und stärkere Trefferreaktionen verfeinern.
- [x] Ein modulares Alien-Prototypmodell mit eigenständiger Silhouette und prozeduraler Bewegung von Klauen und Schwanz erstellen.
- [x] Drone, Skitter und Spitter mit eigenen 3D-Silhouetten und gemeinsamen Effektankern darstellen.
- [x] Alienfarben und Laufrhythmen pro Spezies abstimmen, ohne den gemeinsamen Rig- und Maßstabstandard zu verlassen.
- [x] Zustandsabhängige Alien-Animationen ergänzen: Laufbewegung folgt der tatsächlichen Geschwindigkeit, Angriffe holen sichtbar aus, Panzer, Kopf und Schwanz bewegen sich im Idle; Schatten und Effektanker folgen den Knochen.
- [x] Dorsale Dampföffnungen aus beiden Vent-Ankern im Laufzeitrenderer mit animierten Rauch-Sprites und passenden Leuchthöfen darstellen.
- [x] Separate Sentinel- und Warden-Silhouetten, eigene Materialfarben, Effektanker und Größen im Renderer ergänzen.
- [x] Angriffs-Telegraphe für Sentinel-Fächer und Warden-Ringwellen sichtbar auf den Boden legen und bis zum Angriff beschleunigt pulsieren lassen.
- [x] Geometrie, Farben, Maßstab, Anker und Materialvorlagen für alle Modelle dokumentieren.
- [x] Blockbench Smooth Shading je Mesh importieren. Thruster im Spielrenderer mit Flat und Smooth verglichen. Geteilte Vertex-IDs, harte Kanten und UVs geprüft.

### 3. Waffen, Levelobjekte und Oberflächen ergänzen

- [x] Neun separate Waffenmodelle erstellen und sichtbar am Marine-Hand-Mount befestigen.
- [x] Gemeinsame Waffenrichtung und Mündungsposition über benannte Anker festlegen. Mündungsfeuer und Projektile bleiben eigene Spriteeffekte.
- [x] Niedrige Deckungen und Stationshindernisse als volumetrische Metallmodelle ergänzen. Ihre Kollisionsflächen bleiben zweidimensional.
- [x] Metallische Glanzlichter über `Content/Textures/Shared/materials.json` abstimmen. Alien-Carapace und Chitin erhalten getrennte Metallic-/Rauheitsprofile, organische Flächen bleiben matt. Cyan- und Violettteile erhalten einen dezenten Eigenleuchteffekt.
- [x] Alle Levelhindernisse als Quader mit identischem visuellen und physischem Footprint führen. Niedrige Quader blockieren Bewegung, lassen Schüsse passieren; hohe Quader blockieren beides.
- [x] Schießbare Spreng-, Säure- und Gasfässer mit 2,5D-Modellen, passender Schadenswirkung und sichtbaren Gefahrenfeldern ergänzen.
- [x] Säurepfützen mit asymmetrischer Kontur, Kontakt- und Folgeschaden für Spieler und Aliens, grünen Blasen und kurzem Giftnebel ausstatten. Schaden, Ablauf und Respawn-Schutz in der Simulation geprüft.
- [x] Säurefässer werfen sichtbare Tropfen aus. Pfützen entstehen an den Landepunkten und wachsen samt Schadensfläche von 50 auf 100 Prozent. Aufprall und Wachstum in der Simulation für Koop und Deathmatch geprüft.
- [ ] Säuretropfen und wachsende Pfützen im laufenden Spiel bei maximalem Zoom-out auf Lesbarkeit prüfen. Auch Kontur, Blasen und Giftnebel ansehen.
- [x] Editierbare Blockbench-Zylindermodelle mit Höhe, UVs, getrennten Materialteilen und Runtime-Meshimport für alle Fassarten ergänzen.
- [x] Granatpistole mit eigenem Blockbench-Modell, Mündungsanker, Pickup- und Projektilsprite in den Waffenpool aufnehmen.
- [x] Granaten in einer ballistischen Höhenkurve über hohe Deckungen fliegen lassen und unabhängig von Treffern ausschließlich nach Zündzeit detonieren.
- [x] Zehn editierbare Blockbench Stationsobjekte mit eigenen eingebetteten Texturen erstellen. Koop und alle vier Arenen mit dem MonoGame Renderer laden und den Rotor sowie die drei Schleusenzustände in der Spielvorschau prüfen.
- [x] Raumbasiswände mit drei und vier Feldern modellieren und texturieren. Beide Varianten in Koop und Arena einbauen. Modellansicht, Release-Build und die freie Schleusenöffnung nach dem Einbau prüfen.
- [x] Kampagnenhindernisse neu platzieren und die Blockbench-Prop-Proportionen erhalten. Die Kollisions-Footprints von Generatoren, Servern, Reaktoren, Lüftern und mehrfeldrigen Wänden folgen jetzt dem Modellmaßstab; lange Schleusenflügel bleiben passende modulare Quader.
- [ ] Die neuen Kampagnenabschnitte im Spiel ablaufen und Sichtlinien, freie Wege, Deckung, Pickups und Modellmaßstab bei Nah- und Fernzoom prüfen.
- [ ] Neue Stationsobjekte in längeren Partien bei maximalem Zoom auf Lesbarkeit und Bildrate prüfen.
- [ ] Automatische Koop Schleusen nach Wellenabschluss mit mehreren Spielern prüfen. Türflügel und Kollisionsöffnung sollen beim Öffnen zusammenlaufen. Einen Sektorstart hinter bereits geöffneten Schleusen prüfen.
- [x] Die feste Schleuse im ersten Raum von „Schattenprotokoll“ sichtbar geschlossen halten. Kollision und freien Weg außen herum geprüft. Beide Hubwerk-Schleusen reagieren weiterhin auf ihren Öffnungszustand.
- [ ] Koop-Konsolen ergänzen, die nach Aktivierung ein entferntes Waffenlager öffnen oder ein temporäres Schutzschild einschalten; Aktivierung und Absicherung sollen die Gruppe räumlich koordinieren.

### 4. Licht, Schatten und Effekte integrieren

- [x] Weiche volumetrische Bodenschatten aus den tatsächlichen Mesh-Silhouetten für Spieler, Waffen, Aliens und Quader ergänzen.
- [x] Additive Lichtüberlagerung für Spieler, Waffenfeuer, Explosionen und Boss-Angriffe ergänzen.
- [x] Schattenrichtung und Länge aus Objektvolumen und Lichtwinkel ableiten.
- [x] Je acht transparente Spritevarianten für Rauch, Flammen, Glitzer, Funken, Explosionen und Mündungsfeuer erstellen.
- [x] Niedrige Alphahintergründe aus den Sprites entfernen und die Einzelvarianten aus den bereinigten Atlanten neu erzeugen.
- [x] Die Partikel-Simulation zufällige Varianten, Größen, Drehungen und Lebensdauern verwenden lassen.
- [x] Aufprall-Sprites aus dem Funkenatlas für Trefferblitze verwenden.
- [ ] Alle Varianten mit maximaler Effektzahl visuell und hinsichtlich der Bildrate abstimmen.
- [ ] Metallische Flächen, Leuchttexturen und Partikelsprites bei maximaler Effektzahl zusammen testen.
- [x] Zeitgesteuerte Lüftungszyklen in Deathmatch ergänzen. Ventilmarkierungen kündigen den Ausstoß an.
- [x] Lüfterpartikel an den Auslässen erzeugen und mit dem Levelwind bewegen. Wachstum, Rotation, fließende Windwechsel, Nachlauf und Giftkontakt in der Simulation geprüft. Aufbau und Nachlauf im Andockring gerendert.
- [x] Über-Kopf-Rohrleitungen mit Bodenaufstieg, sechs Tiles Querstrecke und Abstieg als 2,5D-Deko ergänzen. Rohre und Austrittspartikel liegen über Figuren, ohne Lauf- oder Schusswege zu blockieren.
- [x] Reaktorladung und Tesla-Entladung trennen. In Koop und Deathmatch simuliert: eine Entladung pro Zyklus, Zielwahl, Respawn-Schutz, Himmelsblitz nach Wartezeit und erneutes Laden.
- [x] Spielerblitz mit unregelmäßigem Hauptkanal, auslaufenden Seitenästen und kurzem Einschlaglicht darstellen. Vorher und nachher im Reaktorring bei 45 und 90 Grad gerendert und verglichen.
- [ ] Reaktorladung, lokale Lichtbögen und beide Tesla-Entladungen im laufenden Spiel bei flachem und senkrechtem Kamerawinkel ansehen und anhören.
- [x] Reaktor-Pulse an die Reaktor-Props hängen und Laufzeitposition aus dem Prop-Footprint ableiten; Reaktorbauteile für einen späteren Editor nicht separat platzieren.
- [ ] Eine besser lesbare Lösung für rote Alarmleuchten entwerfen. Rotierende Alarmleuchten bleiben bis dahin entfernt.
- [x] Zeitgesteuerte Deathmatch-Schleusen als öffnende und schließende Durchgänge einbauen. Türanimation, Warnanzeige und Bewegungskollision verwenden denselben Öffnungszustand.
- [x] Die Arena Hubwerk mit drei versetzt fahrenden Bodenschotts und einer zerstörbaren Wand ergänzen. Bewegung, Schüsse und Durchbruch geprüft. Eingefahrene, ansteigende und ausgefahrene Module im Spielrenderer verglichen.
- [x] Die Koop-Mission „Störfall im Hubwerk“ mit Schottpassage, Stromfeldern und Titan umsetzen. Ablauf für einen, zwei und vier Spieler simuliert. Stromraum und Finale im Spielrenderer geprüft.
- [ ] Hubwerk mit mehreren Spielern am Gerät spielen und Schwierigkeitsgrad und Tempo des Titan abstimmen.
- [x] Drei Suno-Hubwerk-WAVs als aktuelle Musik in `Content/Music` einsetzen und je eine zweite Variante dort erhalten. Der Release-Build kopiert alle sechs Dateien.
- [ ] Hubwerk-Überblendungen, Loop-Punkte und Lautstärke der importierten Suno-WAVs im Spiel abhören und abstimmen.
- [x] „Ruf aus der Dunkelzone“ mit drei Relais, Angriffswellen, Boss und drei Suno-WAVs als eigenen Koop-Einstieg ergänzen. Wege, Schleusen, Musikzustände und Siegsequenz für einen, zwei und vier Spieler simuliert. Koop-Auswahl und Relais im Spielrenderer geprüft. MonoGame spielt alle drei WAVs ab.
- [ ] „Ruf aus der Dunkelzone“ am Gerät mit mehreren Spielern durchspielen und die Gegnerwellen, den Wächter sowie Lautstärke und Loop-Punkte der Synthesizer-Musik abstimmen.
- [x] Alle Koop-Einsätze mit phasenabhängiger Musik versehen und nach einem Sieg automatisch zum nächsten Einsatz wechseln. Musikauswahl und Reihenfolge geprüft. Siegesfenster mit Countdown gerendert.
- [x] Doppelkern mit Bastion und Prisma sowie zeitgesteuertem Waffenlager ergänzen. Bossabfolge, Sieg, Türschalter, Schließschutz und Innenöffner für einen, zwei und vier Spieler simuliert. Bosswarnungen und HUD im Spielrenderer geprüft.
- [x] Bastion hat ein eigenes Blockbench-Modell mit animierter Panzerung, sechs Beinen und Ventilankern. Geometrie, Release und Doppelkern-Renderings bei 45°, 60° und 90° geprüft.
- [ ] Doppelkern und die automatische Abfolge mit echten Gamepads am Gerät spielen. Schwierigkeit, Türzeit und Musiklautstärke im Gefecht abstimmen.
- [x] Leviathan mit drei Bosswellen, Nachschub und Koloss umsetzen. Wellen, Schotts, Nachschub, Panzerung, Angriffe und Siegverzögerung mit einem, zwei und vier Spielerplätzen simuliert. Release und Kameraansichten geprüft.
- [ ] Leviathan in echten Solo- und Koop-Partien spielen und Gesundheitswerte, Angriffstakt und Nachschub nach Spielgefühl abstimmen.
- [x] Lüfteröffnungen in flache, überlaufbare Bodengitter und deutlich höhere blockierende Einheiten aufteilen. Die hohen Lüfter blockieren Bewegung, lassen Projektile gemäß ihrer konfigurierten niedrigen Höhe durch.
- [x] Der Laser-Minigun ein eigenes transparentes rotes Pickup-Icon geben und als Icon in Welt-Pickup und Waffenhilfe verwenden. Projektile ebenfalls rot tönen und leicht streuen.
- [ ] Umgebungszyklen in allen vier Arenen visuell und spielerisch prüfen: Giftgas-Treffer, Reaktor-Telegraph und Blitztreffer, Schleusenpassage im offenen und geschlossenen Zustand sowie Lesbarkeit bei acht Kämpfern.

### 5. Bestehendes Spiel anbinden und prüfen

- [x] Die 2D-Positions- und Kollisionsdaten der Spielfiguren und Aliens mit Modellpositionen, Knochenbewegung und Mündungsankern verbinden.
- [x] Spieler- und Alienmodelle vergrößern und Bodenschatten proportional zum Modellmaßstab anpassen.
- [x] Vorhandene Marine- und Alien-PNGs als separate 2D-Referenzbögen behalten; Spielfiguren und Waffen rendert jetzt der 3D-Modellpfad.
- [x] Partikelsprites, Mündungsfeuer und Waffenmodelle mit den Zeichenschichten verbinden. Die alten Waffen-PNGs bleiben als austauschbare Referenzen liegen.
- [ ] Koop-Kamera, Zoomgrenzen, Teamabstand und Deathmatch mit den vergrößerten 3D-Modellen erneut auf Lesbarkeit prüfen.
- [ ] Licht und Schatten mit vier Spielern, mehreren Aliens, Boss und gleichzeitigen Explosionen am Ziel-PC messen.
- [ ] Materialien, Modellkomplexität, Render Targets und Schattenqualität auf spätere Plattformziele abstimmen.
- [ ] Vier Gamepads am Fernseher testen. Kamera, Modelllesbarkeit, Schatten und Bildrate während eines kompletten Koop-Durchlaufs prüfen.
- [ ] Xbox-Entwicklerzugang beantragen bzw. prüfen. MonoGame dokumentiert den Zugriff auf die private Xbox-Integration erst nach einer aktiven ID@Xbox-Freigabe; anschließend Plattformprojekt, Content-Export und Rendering auf Zielhardware anpassen.

## Danach

- [x] Nach Boss-Treffern eine sichtbare mehrphasige Explosionssequenz abspielen und den Missionsabschluss bis zum Ende der rund viersekündigen Feierpause zurückhalten. Release-Build ohne Warnungen geprüft.
- [x] Neue eigenständige Koop-Kampagne „Schattenprotokoll“ mit vier neu belegten Abschnitten, Quarantänepassagen, Umweltgefahren, Zwischenboss und Titan-Finale anlegen. Koop-Auswahl auf Kampagnen-Startpunkte umstellen. Release-Build ohne Warnungen geprüft.
- [ ] Bosszerstörung und Ergebnisübergang am Gerät ansehen; Schattenprotokoll mit mehreren Spielern ablaufen und Wege, Schottübergänge und Bossabfolge prüfen.

- [x] 3D-Schildhüllen vertikal um die Hüfthöhe zentrieren, statt am Boden zu sitzen.
- [x] Hauptmenü zu klaren Punkten für Koop, Deathmatch, Einstellungen, Anleitung und Beenden umbauen und ein eigenes leuchtendes Titelscreen-Hintergrundbild integrieren.
- [x] Pixelige UI-Schrift durch die eingebundene, geglättete Rajdhani-Schrift ersetzen und die Spielerübersicht im Startmenü einheitlich als lokale Spieler plus Bots anzeigen.
- [x] In der Waffen-/Schildanleitung die Waffen-Sprites und schildspezifischen Pickup-Symbole anzeigen.
- [ ] Titelscreen bei Zielauflösung visuell prüfen; Menütextkontrast, Bildausschnitt und Gamepadnavigation vom Sofa aus kontrollieren.
- [x] Die Startmenü-Anleitung um dynamische Kurztexte für jeden Waffen- und Schildtyp erweitern; Beschreibungen direkt mit den Combat-Daten verbinden.
- [ ] Anleitung mit allen neun Waffen und vier Schilden auf der Zielauflösung visuell auf Textüberläufe und Vollständigkeit prüfen.
- [x] Eine direkt im Startmenü erreichbare Kurzanleitung für HUD und Steuerung einbauen und den Gamepad-Y-Spieler-Ping samt Zweck als Positionshilfe erklären.
- [ ] Anleitung und HUD-Erklärungen bei 16:9-Auflösung sowie Gamepad- und Tastaturbedienung visuell prüfen.
- [x] Den Gamepad-X-Tonumschalter entfernen, Gamepad-Start in den Menü-Unterseiten kontextgerecht zum Starten nutzen und im Koop eine Auswahl für Kampagne oder Einzelmissionen ergänzen.
- [ ] Menüabläufe mit Gamepad manuell prüfen: X verändert keine Audioeinstellung; Start beginnt gültige Modi, Team-Matches warten auf gültige Zuteilung, Koop startet Kampagne oder gewählten Einzelbereich.
- [x] Deathmatch-Schilde als sammelbare Pickups ergänzen: Reflektor, Rotorschild, 100-HP-Puffer und gerichtetes 180°-Frontschild; transparente 3D-Schildhüllen und Treffer-Aufblitzen anbinden.
- [x] Schild-Pickups sofort aktivieren und nur aufnehmen lassen, wenn kein Schild aktiv ist; abgelaufene Schilde verfallen lassen, keine Ladungen bevorraten und die HUD-Anzeige auf aktive Schilde umstellen.
- [x] Reflektor, HP-Puffer und Frontschild mit Trefferpunkten betreiben; der Rotorschild verliert stattdessen pro blockiertem Projektil eine mitrotierende 30°-Sektion und läuft über seine Dauer ab.
- [x] Abstoßfeld entfernen, HP-Puffer auf 100 Absorptions-HP erhöhen und die Vier-Schild-Auswahl in Pickups, HUD, Anleitung und Dokumentation angleichen.
- [x] Bei jedem fünften Alien-Kill in Koop einen Upgrade-Pickup mit 35 % Chance durch ein zufälliges Schild ersetzen. Boss-Sonderdrops entfernen; liegt bereits ein Schild-Pickup, stattdessen den regulären Upgrade-Pickup erzeugen. Aktive Schilde, Alien-Projektiltreffer und Schildvisuals im Koop nutzen. Release-Build ohne Warnungen.
- [x] Pro Deathmatch eine zufällige vorhandene Kampf-/Boss-WAV auswählen und loopen; gespeicherte Musiklautstärke, Pause, Stummschaltung und Fokuswechsel berücksichtigen. Release-Build ohne Warnungen.
- [ ] Schildfrequenz und Typenverteilung in längeren Koop-Runden prüfen. Zufällige Deathmatch-Musik, Lautstärke und Übergänge am Gerät abhören.
- [ ] Rotorschildlücken, schildspezifische HP und Ablaufzeiten in Mehrspielerpartien manuell prüfen.
- [ ] Schildverhalten in lokalen Mehrspielerpartien manuell prüfen: Reflexion, Rotorring-Lücke, Frontschild für Verbündete, Schadenspuffer, Respawn und acht Spieler.

- [ ] Koop mit vier echten Gamepads am Fernseher testen. Kamerarand, Controller-Wechsel und Wiederbelebungen im Gefecht prüfen.
- [ ] Spawnpunkte, Waffenschaden und Boss-Phasen nach echten Koop-Runden ausbalancieren.
- [x] Riftweber als Leviathan-Boss integrieren: Blockbench-Modell, Runtime-Import, Gelenkanimation, Boss-HP und telegraphierte Angriffe anbinden.
- [x] Nebelrochen als Leviathan-Boss integrieren: Blockbench-Modell, Runtime-Import, Flügelanimation, Boss-HP und telegraphierte Angriffe anbinden.
- [x] Oculith als kleinen Cannon-Fodder-Angreifer sowie Riftweber und Nebelrochen als skalierte Bosse mit eigenen telegraphierten Angriffsmustern in Leviathan einbinden. Import, Atlanten, Gelenke, Spawn-/Boss-Einstufung und Projektilangriffe im Renderer-/Simulationstest geprüft; Release-Build ohne Warnungen.
- [ ] Die neuen Alien-Größen, Animationen und Bosswellen in einer echten Koop-Runde bei mehreren Spielerzahlen spielen und Schwierigkeit sowie Lesbarkeit abstimmen.
- [x] Drone, Skitter, Dorsalspitter, Sentinel und Warden mit neuen Meshes, Texturen und Gelenken ausgestattet. Geometrie, beide Bossvarianten, bewegliche Beine, Ventilanker und Schatten im Spielrenderer geprüft.
- [ ] Weitere Level, Alien-Arten, Boss-Gegner und Waffen gestalten.
- [ ] Einstellbare Effektintensität, Controller-Belegung und Zielhilfe im Spieltest bewerten.
- [x] Spritebögen aus direkter Draufsicht für Marine, Waffen und Alien-Bauteile erstellen. Einzelne transparente PNGs liegen unter Content/Sprites/Marine und Content/Sprites/Alien.

### Koop-Jump'n'Run als separaten Modus prüfen

- [ ] Kurzen 2,5D-Side-Scroller-Prototyp mit gemeinsamer Kamera und gut steuerbarem Springen planen.
- [ ] Einen Testabschnitt mit Aufzügen und beweglichen Plattformen entwerfen; Seile als optionale Hilfe einsetzen.
- [ ] Jumppads mit einstellbarem Startvektor, sichtbarem Richtungspfeil sowie gut lesbarer Flugbahn und Landefläche prototypisieren.
- [ ] Horizontale Hangelseile als kurze Wege über Abgründe und Gefahrenzonen prototypisieren.
- [ ] Hängebrücke mit gekoppelten Planken und nachgiebigen Tragseilen simulieren; die begehbare Fläche soll sichtbar auf Läufer und Landungen reagieren.
- [ ] Jetpack mit kurzen Schubstößen, begrenztem Treibstoff und klaren Auflade- oder Abkühlphasen testen.
- [ ] Med-Stationen als Versorgungs- und Checkpoint-Punkte sowie Medikits als Heil-Pickups gestalten.
- [ ] Das Balancing so abstimmen, dass Jetpack und Hängebrücke normale Sprünge und Plattformen sinnvoll ergänzen.
- [ ] Aliens einbauen, die Spieler verfolgen, unter Druck setzen und Sprungpassagen stören.
- [ ] Eine Autoscroll-Fluchtsequenz durch eine einstürzende Höhle prototypisieren.
- [ ] Für einen kurzen Levelabschnitt den Wechsel aus Traversieren, Alienkampf, Versorgung und Verfolgung testen.
- [ ] Optionale Abzweigungen, angekündigte Flächenangriffe und Rettungsmöglichkeiten im Koop testen.
- [ ] Prüfen, ob Granatwerfer-Schalter und Jetpack-Aufladung an Med-Stationen neue Wege eröffnen.
- [ ] Einen Bosskampf auf beweglichen Plattformen als spätere Erweiterung skizzieren.

### Horde

- [x] Eigenständigen Modus mit Lobby und festem Quarantänedeck für bis zu vier Kämpfer ergänzen. Bot-Versorgung, Wiederbelebung, alle Spawnwege und feste Kamera bei 45°, 60° und 90° geprüft. Lobby und Gefecht im Spielrenderer angesehen. Release-Build ohne Warnungen.
- [x] Angriffe aus Osten oder vier Richtungen, zunehmende Wellen und einen Boss in jeder dritten Welle ergänzen. Je zwölf Wellen mit einem, zwei und vier Kämpfern pro Angriffsart simuliert.
- [x] Versorgungsphasen mit Waffen, Heilung, gelegentlichen Schilden und reservierten Upgrades ergänzen. Persönliches Upgrade und Ende beim kompletten Ausfall der Gruppe in der Simulation geprüft.
- [x] Lokalen Rekord für vollständig überstandene Wellen nach Angriffsrichtung und Besetzung aufteilen und in Lobby und Ergebnis zeigen. Höheren Wert, Gleichstand, getrennte Gruppen und Neuladen der Rekorddaten geprüft.
- [ ] Horde mit Menschen und Bots am Gerät spielen. Vor allem Solo-Schwierigkeit, die ersten Bosswellen, Bot-Verhalten im Gefecht und die Dauer der Versorgungspause abstimmen.

## Boden, Shared-Materialien und Sprite-Pickups

- [x] Eine nahtlose, detailreiche Sci-Fi-Decktextur als echten Bodenbelag einbinden; nicht nahtlose Shared-Texturen nicht kacheln.
- [x] Shared-Texturen samt stabilen Varianten und Material-Manifest in `Content/Textures/Shared` übernehmen. Texturen je Fläche nur einmal abbilden, ohne Wrapping.
- [x] Quaderoberflächen mit stabil gewählten Stahl-, Metall-, Eisen-, Rost- und Betonvarianten texturieren.
- [x] Metallic- und Roughness-Werte aus `materials.json` für metallische Glanzlichter der Quader verwenden.
- [x] Waffen-Pickups als separate Waffen-Sprites darstellen und den weißen Vorlagenhintergrund zur Laufzeit sauber freistellen.
- [x] Für alle neun Spielerwaffen separate Projektil-Sprite-PNGs einbinden.
- [x] Projektile an der projizierten Position des `muzzle_weapon`-Modellankers erzeugen.
- [x] Spieler-Kürzel über den Figuren entfernen; Positions-Ping mit H (Tastatur) und Y (Controller) ergänzen.
- [x] 2D- und 3D-Kamerafokus auf denselben Bildmittelpunkt ausrichten, damit 3D-Mündungsanker und 2D-Projektile deckungsgleich liegen.
- [x] Waffenpose und Projektilstart dieselbe Animation, Rückstoßbewegung und denselben Mündungsanker verwenden lassen.
- [x] Flammenprojektile und Glutpartikel auf richtungslose, langsam rotierende und deutlich transparentere Sprites umstellen; Trails drosseln.
- [x] Stahlboden-Grundfarbe und Raster deutlich sichtbar rendern.
- [x] Haupt-Rendertextur beim Wechsel zur Schatten-Rendertextur erhalten, damit Boden, Sektorgrenzen und Szenen-Pickups nicht verworfen werden.
- [x] Pickup-Sprites über 3D-Deckung zeichnen und Sektorübergänge mit einer sichtbaren vertikalen Markierung kennzeichnen.
- [x] Partikelfarben mit vormultipliziertem Alpha für korrektes Alpha-Blending ausgeben.
- [x] Halo-Textur und Halo-Farben vormultiplizieren; damit keine quadratischen Glow-Flächen um Pickups und Effekte erscheinen.
- [x] Pro Waffe vier Upgrade-Stufen mit eigenen Effekten und persistenter Spieler-Waffenstufe implementieren.
- [x] Wiederholte Waffen-Pickups und Upgrade-Chips als Upgradequelle nutzen; Stufe im HUD und Aufstiegsbanner anzeigen.
- [x] Raketenexplosion mit getrennten Glut-, Funken- und Rauchschichten, zwei Druckringen und weich auslaufendem Kern gestalten.
- [x] Plasma-Kugel-Waffe in einen kontinuierlich feuenden Flammenwerfer mit kurzem Flammenkegel und Partikeltrail umarbeiten.
- [x] Tote Koop-Spieler aus Kamerafokus, Zoom-Fit und Gruppenabstandsbegrenzung ausnehmen.
- [x] Drei eigenständige Flammenwerfer-WAVs generieren und im Laufzeit-Audiomixer verwenden.
- [x] Mündungsblitz mit einem Sprite-Pivot am sichtbaren Ausgang auf den `muzzle_weapon`-Anker setzen.
- [x] Flammenwerfer-Projektile zufällig über den gesamten Kegel streuen, statt drei feste Winkel zu verwenden.
- [x] Neue transparente, annähernd runde und richtungslose Flammenpuffs mit dichterem Trail, zufälligen Größen und individueller Deckkraft zeichnen.
- [x] Flammenwerfer-Mündungsblitz entfernen; Flammenpuffs klein beginnen und im Ausblenden anwachsen lassen.
- [x] Bodenkontrast sichtbar erhöhen; im Spiel bleibt ein visueller Check mit mehreren Waffen und Zoomstufen vorgesehen.

## Agentenworkflow und Qualitätssicherung

### Befunde aus der Architekturprüfung

- [x] Den Basisstand mit Quellcode, Manifest und Laufzeitassets in `3aa089a` versionieren und den Windows-Release aus einem frischen lokalen Checkout bauen.
- [x] Eingabegeräte von Spielerplätzen trennen. Bei einer Trennung den Slot erhalten und ein Ersatzpad in der Pause mit A übernehmen lassen. Slot-Tausch im Test geprüft. Neustart und Kampagnenübergang behalten die bereits aufgelöste Besetzung.
- [x] Granatenhöhe beim Schildkontakt berücksichtigen und Zünder beim Abprallen oder Liegenbleiben weiterlaufen lassen. Versuche über, am und vom Schild weg sowie Trefferzuordnung bei einem Sprengfass und neutralem Gas getestet.
- [x] Bei 0 % Musik keine Missionsspur laden oder starten. Unveränderten Ausblendpfad für laufende Spuren verwenden. Der Test prüft, dass 0 % selbst die Spursuche überspringt.
- [x] GPU-unabhängige Regressionstests für Horde-Rekorde, Wiederbelebung, Schaltersturm und Moduswechsel übernehmen. Arena-Startparameter vor dem Start über denselben Weg wie in der Lobby validieren.
- [ ] Controllerwechsel und Lautstärkewechsel in einer laufenden Partie mit echten Gamepads und aktiver Audioausgabe prüfen.

- [ ] Integrationsplan für Testautomatisierung und lokale Debug-Schnittstelle aus `AGENT-WORKFLOW-PLAN.md` umsetzen.
- [x] GPU-unabhängiges Testprojekt für Regeln und Session-Abläufe hinzufügen. Die vorgesehenen Phasen stehen im Integrationsplan.
- [ ] Kontrollierbare Zufalls-Seeds für reproduzierbare Simulationstests ergänzen, ohne den Standard-Spielstart zu verändern.
- [ ] Prüfer für referenzierte Assets und Blockbench-JSON-Modelle ergänzen.
- [x] GitHub-Actions-Workflow auf Windows für .NET 10, Release-Build, Kopierprüfung der in Git erfassten Spielassets und xUnit-Testbericht einrichten. Dieselben Schritte lokal mit 12 Tests und 251 Spieldateien geprüft.
- [ ] Lokales F3-Debug-Overlay und explizit aktivierbare Agent-Pipe mit Status-Snapshots, Pause/Schritt und Szenariosteuerung implementieren.
- [ ] Koop, Deathmatch, Steuerung, Kamera, Pickups, Waffen und Bossabläufe als Regression-Smoke-Checks erhalten und nach Infrastrukturintegration manuell starten.

## Deathmatch-Spieleridentität und Respawn-Schutz

- [x] Spielerfarben auf die Marine-Materialien übertragen und Deathmatch-Figuren am Boden farblich markieren.
- [x] Deathmatch-Respawns eine Sekunde lang vor Treffern schützen und Schießen unterdrücken, während Bewegung möglich bleibt.
- [x] Während der Respawn-Schutzphase Figur und Bodenschatten blinken lassen.
- [ ] Im Deathmatch visuell prüfen, dass acht Slotfarben unterscheidbar bleiben und Respawn-Blinken/Schutz genau eine Sekunde anhält.

## Teamseiten, Teamwahl und Arena-Hindernisse

- [x] Team-Modi mit expliziter Spielerplatz-Zuordnung vor dem Start ausstatten; Team 1 startet/respawnt links, Team 2 rechts.
- [x] Teamfarben auf Spielfiguren legen und mit individuellen Spielerplatzringen kombinieren.
- [x] Teamnamen nach den Farben BLAU, ROT, GRUEN und GELB ausrichten; Teamwahlkarten beim Seitenwechsel weich verschieben.
- [ ] Teamwahl-Animation und Lesbarkeit der neuen Schrift bei Zielauflösung manuell vom Sofa-Abstand prüfen.
- [x] Teamwahl als vertikale Liste lokaler Spieler und Bots mit Links/Rechts-Seitenwechsel und angezeigter Botstärke darstellen.
- [x] Teamwahl zwischen Matches als Vorauswahl erhalten und ungültige, unausgeglichene reguläre Teams am Start hindern.
- [x] Team-Punktstände für die Teammodi prominent oben im HUD anzeigen.
- [x] Mehrere Arena-Hindernisformen mit unterschiedlichen Materialien und sichtbaren Strukturdetails ergänzen.
- [ ] Teamzuordnung, Spawnseiten und Hinderniskollisionen in allen Arenen mit lokalen Spielern und Bots visuell prüfen.

## Team-Deathmatch

- [x] Zeitbasierten Team-Deathmatch-Modus mit Teamwertung, Respawns und gerader Teilnehmerzahl von vier bis acht ergänzen.
- [x] Team-Deathmatch in Lobby, HUD, Rundenergebnis und Spielanleitung aufnehmen.
- [ ] Team-Deathmatch im Spiel auf Teamscore, Zeitablauf, Gleichstand und Bot-Verhalten prüfen.

## Deathmatch-Arenen

- [x] Vier auswählbare Arenen mit eigenen Hindernissen, Spawnpunkten, Fässern und Waffen-Pickups anlegen.
- [x] Alle vier Arenen mit neuen Routen und Stationseinrichtung neu aufbauen. Startplätze, Waffen, Schild- und Upgrade-Pickups, Kontrollpunkte und den Juggernaut-Startpunkt auf freie, zusammenhängende Wege prüfen. Die gesamte Arena muss oberhalb der Fußzeile sichtbar bleiben.
- [x] Eine größere Arena ergänzen und den statischen Deathmatch-Kamerazoom so berechnen, dass die ganze Spielfläche im Bild bleibt.
- [ ] Arena-Auswahl, Spawn-Sicherheit, Kollisionen und Lesbarkeit bei acht Kämpfern visuell prüfen.

## Weitere Deathmatch-Modi

- [x] King of the Hill mit wanderndem Kontrollpunkt, Teamwertung und Zeitlimit ergänzen.
- [x] Juggernaut mit verstärktem Spieler, sichtbarer Markierung, Abschusswechsel und Rundentimer ergänzen.
- [x] Juggernaut durch zentrale Laser-Minigun-Pickups bestimmen; beim Wechsel einen kurzen Puffer-Schildschutz geben und andere Waffen-Pickups ignorieren.
- [x] Zweiten Juggernaut-Modus ergänzen, in dem der besiegte Juggernaut die Minigun fallen lässt.
- [x] Rotorschild-Drehgeschwindigkeit auf das 2,5-Fache erhöhen.
- [ ] Juggernaut-Startpickup, Minigun-Reichweite/Feuerrate, Waffenabwurf/Neuaufnahme und Übergangsschild mit mehreren Spielern sowie Bots visuell und spielerisch prüfen.
- [x] Vorläufigen Angriff/Verteidigung-Prototyp samt Sonderregeln, Reaktor-Ziel und Geschützen aus dem Spiel entfernen; eine spätere Neuentwicklung offen lassen.
- [x] Schaltersturm für zwei blaue Verteidiger und vier oder sechs rote Angreifer ergänzen. Andockring und Frachtmaze mit je einem Schalter bestücken und die Arenaauswahl filtern. Punkte, Seiten, Minigun, Juggernaut-Aufnahme, Moduswechsel und Ergebnis in der Simulation geprüft. Release-Build ohne Warnungen.
- [ ] Schaltersturm auf beiden Arenen mit Gamepads und Bots spielen. Zielanzeige, Nachladezeit, Deckung auf den Anlaufwegen und Punkteverhältnis bei beiden Teamgrößen prüfen.
- [ ] Beim gemeinsamen Spieltest Horde und Schaltersturm spielen, einen Controller während der Partie an einem freien Pad mit A übernehmen und die Pausenlänge sowie Rots Weg zum Schalter mit Menschen bewerten.
- [ ] Kernraub als Kandidaten für 2 gegen 4 prüfen. Kernraum, zwei Fluchtwege und Bot-Aufgaben für Tragen, Begleiten und Abfangen skizzieren. Vorschlag in `SPIELKONZEPT.md`.
- [x] King of the Hill nur bei besetztem, eingenommenem Kontrollpunkt werten und Eroberungsfortschritt am Punkt anzeigen.
- [ ] Kontrollpunkt-Eroberung, Unterbrechung, Punktwechsel und Wertung im King of the Hill manuell prüfen.
- [ ] Alle neuen Regeln mit echten Controller- und Bot-Runden auf Zielabschluss, Teamzuweisung, Respawns und Balance prüfen.

## Deathmatch-Setup-Menü

- [x] Eigenes Deathmatch-Untermenü mit direkter Auswahl von Modus, Arena und Kämpferzahl sowie Starten/Zurück ergänzen.
- [x] Teamgrößen validieren und die feste 2-gegen-6-Regel im Setup sichtbar machen.
- [ ] Setup-Menü mit Maus und Controller visuell sowie auf alle Modi/Teilnehmergrenzen prüfen.

## Multiplayer-Waffenupgrades

- [x] In allen Deathmatch-Modi drei einsammelbare Waffenupgrade-Pickups mit neun Sekunden Respawnzeit bereitstellen.
- [ ] Upgrade-Pickups in Deathmatch mit acht Kämpfern visuell auf Lesbarkeit, Konkurrenz und sinnvolle Spawnpositionen prüfen.

## Anzeigeeinstellungen

- [x] Auflösung und Fenster-/Vollbildmodus in der Lobby änderbar machen und über Neustarts speichern.
- [x] Gespeicherte Anzeigeeinstellungen beim Start laden und gegen verfügbare Monitorauflösungen absichern.
- [x] Windows-Vollbild in tatsächlichen Monitorpixeln ausgeben. Bei 150 % Skalierung mit MonoGame die Bild- und Puffergröße nach 4K → 1440p → 4K sowie nach einem Wechsel in den Fenstermodus geprüft.
- [ ] Auflösungswechsel über „Anwenden“, Mausposition und Wiederherstellung nach Neustart visuell prüfen.

## Feste Spielernamen

- [x] Dauerhafte Namen für die vier lokalen Spielerplätze einstellbar machen.
- [ ] Tastatur- und Controllerbearbeitung sowie HUD- und Ergebnisanzeige mit Namen prüfen.
- [x] Benannte Bot-Charaktere mit unterscheidbaren Verhaltensprofilen für Deathmatch ergänzen.
- [x] Bot-Navigation aktivieren, wenn die direkte Bewegungsrichtung durch eine Wand oder niedrige Deckung blockiert wird.
- [ ] Bot-Umwege an Wänden, niedriger Deckung und zerstörten Fässern in mehreren Arenen visuell prüfen.
- [ ] Bot-Profile in mehreren Deathmatch-Modi auf Verhalten und Balance prüfen.
- [ ] Getrennte Schwierigkeitseinstellung für Bot-Reaktion und Zielgenauigkeit konzipieren.
