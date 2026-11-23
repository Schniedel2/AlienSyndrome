# TODO

## Erster Prototyp

- [x] Spielvorgaben und Prototyp-Entscheidungen in SPIELKONZEPT.md festhalten.
- [x] C#- und MonoGame-Desktopprojekt einrichten.
- [x] Gemeinsame Kamera mit Zoomlimit, Sichtpuffer, Abstandsgrenze und manuellem Zoom umsetzen.
- [x] Scrollendes Koop-Level mit Wellen, Schleusen, Wiederbelebung sowie Sentinel und Warden umsetzen.
- [x] Acht Spielerwaffen mit unterschiedlichen Schussmustern und Waffen-Pickups umsetzen.
- [x] Einzelbild-Arena mit bis zu acht Kämpfern, Bots, Respawns und Abschusswertung umsetzen.
- [x] Frag-Limit, Zeitlimit, letzter Überlebender und Teamkampf mit wählbarer Teilnehmerzahl ergänzen.
- [x] Menü, HUD, Sound und Leuchteffekte umsetzen.
- [x] Windows-Release bauen. Im Simulationstest Kamera, Abstandsgrenze, Wiederbelebung und Pickup prüfen, die Koop-Mission mit beiden Bossen abschließen und Deathmatch bis zum Rundensieg laufen lassen.
- [x] WAV-Dateien mit drei Varianten je Soundeffekt bereitstellen und im Spiel laden.

## Grafik auf 2,5D mit hoher Draufsicht umstellen

### 1. Perspektive festlegen und eine Testszene bauen

- [x] 3D-Modellstandard für eine geneigte orthografische Kamera, aufrechte Volumen und die flache XZ-Bewegungsebene festlegen.
- [x] Benannte Knochen und Effekt- und Ausrüstungsanker für Marine und Aliens definieren.
- [x] Spielfeld, Bildschirmrand und 3D-Ansicht getrennt halten. Die Kamera schaut aus einem festen hohen Winkel auf das Spielfeld; Bodenpositionen bleiben an der 2D-Bewegungsebene ausgerichtet.
- [x] Die 2D-Bewegung und Kollisionsregeln für eine einzige begehbare Ebene beibehalten. Figuren drehen sich auf dieser Ebene. Brücken und überlagerte Spielbereiche bleiben ausgeschlossen.
- [x] Testszene mit Boden, Marine, Alien, Waffen und Quaderhindernissen in den spielbaren Koop- und Arenalevels integrieren.
- [ ] Kameraabstand und Modellgröße so abstimmen, dass Gegner, Pickups und Schüsse auch bei maximalem Koop-Zoom klar erkennbar bleiben.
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

### 3. Waffen, Levelobjekte und Oberflächen ergänzen

- [x] Acht separate Waffenmodelle erstellen und sichtbar am Marine-Hand-Mount befestigen.
- [x] Gemeinsame Waffenrichtung und Mündungsposition über benannte Anker festlegen. Mündungsfeuer und Projektile bleiben eigene Spriteeffekte.
- [x] Niedrige Deckungen und Stationshindernisse als volumetrische Metallmodelle ergänzen. Ihre Kollisionsflächen bleiben zweidimensional.
- [x] Metallische Glanzlichter für ausgewählte Rüstung und Stationsobjekte abstimmen. Cyan- und Violettteile erhalten einen dezenten Eigenleuchteffekt.
- [x] Alle Levelhindernisse als Quader mit identischem visuellen und physischem Footprint führen. Niedrige Quader blockieren Bewegung, lassen Schüsse passieren; hohe Quader blockieren beides.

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

- [ ] Koop mit vier echten Gamepads am Fernseher testen. Kamerarand, Controller-Wechsel und Wiederbelebungen im Gefecht prüfen.
- [ ] Spawnpunkte, Waffenschaden und Boss-Phasen nach echten Koop-Runden ausbalancieren.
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

### Koop-Horde-Modus planen

- [ ] Top-down-Verteidigungsarena auf der bestehenden flachen Bewegungsebene mit gemeinsamer Einbildkamera und optionalen KI-Teamkameraden konzipieren.
- [ ] Wellenvarianten mit Alien-Spawns aus allen Richtungen oder von einer Front planen.
- [ ] Anzahl, Gegnermix, Tempo und Widerstand über die Wellen schrittweise steigern und Elite- sowie Bosswellen setzen.
- [ ] Kurze sichere Versorgungsphasen mit Medikits und Waffen-Pickups nach jeder Welle gestalten.
- [ ] Garantierte, pro Spieler nutzbare Upgrade-Gelegenheiten nach jeder Welle vorsehen; nach MK IV passende Ersatzbelohnungen definieren.
- [ ] Intermission-Länge und Schwierigkeitskurve in Koop-Runden testen.
- [ ] Checkpoints und Aufholregeln so testen, dass ein einzelner Sturz den Koop-Fluss nicht lange unterbricht.
- [ ] Mit einer kurzen Koop-Runde prüfen, ob Laufen, Springen und Kämpfen zusammen Spaß machen.

## Boden, Shared-Materialien und Sprite-Pickups

- [x] Eine nahtlose, detailreiche Sci-Fi-Decktextur als echten Bodenbelag einbinden; nicht nahtlose Shared-Texturen nicht kacheln.
- [x] Shared-Texturen samt stabilen Varianten und Material-Manifest in `Content/Textures/Shared` übernehmen. Texturen je Fläche nur einmal abbilden, ohne Wrapping.
- [x] Quaderoberflächen mit stabil gewählten Stahl-, Metall-, Eisen-, Rost- und Betonvarianten texturieren.
- [x] Metallic- und Roughness-Werte aus `materials.json` für metallische Glanzlichter der Quader verwenden.
- [x] Waffen-Pickups als separate Waffen-Sprites darstellen und den weißen Vorlagenhintergrund zur Laufzeit sauber freistellen.
- [x] Für alle acht Spielerwaffen separate Projektil-Sprite-PNGs einbinden.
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
