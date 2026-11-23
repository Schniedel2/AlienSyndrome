# Void Relay

Void Relay ist ein eigenständiger C#-Shooter in MonoGame. Als Orientierung für Tempo, Perspektive und Zusammenspiel dienen Alien Syndrome aus der Heimcomputer-/Amiga-Ära und die Idee eines Doom-artigen Gefechts aus der Draufsicht. Schauplatz, Figuren, Level und Waffen bekommen eine eigene Gestaltung.

## Verbindliche Spielvorgaben

- Lokaler Couch-Koop in einer festen hohen Draufsicht. Spielfiguren, Aliens, Waffen und Deckung sind echte 3D-Modelle. Eine leichte, orthografische Kameraneigung zeigt deren Volumen; sie folgt nicht der Perspektive einzelner Figuren.
- Alle menschlichen Spieler teilen sich ein Bild. Die Kamera zoomt bei wachsendem Abstand automatisch heraus. Spieler können den Zoom auch per Controller ändern. Um jede Spielfigur bleibt am maximalen Zoomabstand Platz für die Umgebung und mögliche Angreifer.
- Die Zoomstufe hat ein Limit. Steht jemand am linken Bildrand, kann der Rest der Gruppe nur bis zur maximalen Distanz nach rechts laufen. Sobald die zurückgebliebene Person aufschließt, geht es weiter. Das Prinzip gilt in beide Achsen.
- Die Spiellogik und alle Bewegungen bleiben auf einer einzigen flachen 2D-Ebene. Modelle verleihen der Darstellung sichtbare Höhe und Volumen. Die aktuellen Levels verwenden als Hindernisse nur Quader mit eindeutigem Footprint; niedrige Quader blockieren Figuren, lassen Projektile aber passieren. Rampen, Brücken und sich überlagernde begehbare Ebenen sind vorerst ausgeschlossen.
- Viele verschiedene Waffen mit einsammelbaren Pickups. Leuchtende Schüsse, Mündungsfeuer, Explosionen, Partikel, Feuer und andere helle Gefechtseffekte sind ein zentraler Teil des Spielgefühls.
- Flammenwaffen verteilen ihre Geschosse zufällig über den Feuerradius. Flammenpartikel verwenden annähernd runde, transparente Sprites ohne feste Bildrichtung; die Bewegung entsteht durch ihre Verteilung, Drehung und ihr Ausblenden.
- Der Boden muss als eigener, kontrastreicher Stahlbelag mit sichtbarem Raster auch unter dunkler Beleuchtung erkennbar bleiben.
- Szenenboden, Sektorübergänge und Waffen-Pickups bleiben beim Rendern der volumetrischen Schatten erhalten; Pickups liegen zeichnerisch über der Deckung.
- Leucht-Halos müssen premultipliziertes Alpha verwenden, damit sie weich auslaufen und keine rechteckigen Texturflächen zeigen.
- Alternativmodus: Deathmatch mit bis zu acht Kämpfern in einer Arena. Die komplette Arena bleibt für alle auf einem Bildschirm sichtbar; die Kamera scrollt oder zoomt nicht. Bots füllen die einstellbare Teilnehmerzahl auf. Regeln: Frag-Limit (10 Abschüsse), Zeitlimit (3 Minuten), letzter Überlebender (ohne Respawn) und Teamkampf (zwei Teams, mindestens vier Kämpfer, 20 Team-Abschüsse).
- Der Prototyp läuft zunächst am PC. Xbox ist das spätere Plattformziel.
- Stilrichtung: 2,5D mit echtem Volumen für Figuren, Aliens und niedrige Deckung. Leuchtende Schüsse, Explosionen, Rauch und Partikel bleiben als 2D-Sprites besonders gut lesbar. Die 3D-Projektion gleicht ihre Bodenkoordinaten an die unveränderte 2D-Spiel- und Kollisionsfläche an.

## Geplante Koop-Jump'n'Run-Mission

Als zusätzlicher Koop-Modus ist ein eigenständiger 2,5D-Side-Scroller vorgesehen. Die bestehende Draufsicht-Mission und ihre flache Bewegungsebene bleiben davon unberührt; im Jump'n'Run teilen sich alle Spieler weiterhin einen Bildschirm.

- Der Schwerpunkt liegt auf präzisem, gut lesbarem Laufen und Springen, abwechslungsreichen Levelabschnitten und gemeinsamem Kampf gegen Aliens.
- Aufzüge und bewegliche Plattformen wechseln sich mit normalen Sprungpassagen ab. Neben frei nutzbaren Seilen kann es horizontal gespannte Hangelseile geben, an denen Spieler über Abgründe oder Gefahrenzonen hangeln. Seile sind eine hilfreiche Traversal-Möglichkeit, aber nicht die zentrale Spielmechanik.
- Jumppads schleudern Spieler in eine festgelegte Richtung. Ein gut sichtbarer Pfeil zeigt vor dem Absprung den Vektor an, zum Beispiel schräg nach oben rechts; Flugbahn und Landebereich müssen lesbar sein.
- Hängebrücken können aus verbundenen Planken und nachgiebigen Tragseilen bestehen. Läufer, Sprünge und Landungen bringen die Brücke sichtbar zum Schwingen; ihre begehbare Fläche folgt der Bewegung.
- Ein Jetpack kann kurze, steuerbare Schubstöße mit begrenztem Treibstoff geben. Es dient zur Luftkorrektur und zum Überwinden einzelner Lücken, nicht zum dauerhaften freien Flug. Aufladestellen oder kurze Abkühlphasen geben den Einsatzrhythmus vor.
- Med-Stationen dienen als sichere Versorgungs- und Checkpoint-Punkte. Medikits sind kleinere, aufhebbare Heil-Pickups für unterwegs.
- Manche Aliens verfolgen die Gruppe oder versperren Wege, sodass Bewegung und Kampf ineinandergreifen.
- Gelegentliche Autoscroll-Sequenzen erhöhen den Druck, zum Beispiel eine einstürzende Höhle, die sich hinter den Spielern schließt.
- Die Kamera hält die Gruppe gemeinsam im Bild. Checkpoints und ein faires Aufholen verhindern, dass ein einzelner Fehltritt den Koop-Fluss lange unterbricht.
- Der erste Prototyp soll mit einem kurzen Abschnitt die Sprungsteuerung, Plattformen, Aliens und eine Autoscroll-Sequenz auf Spielspaß prüfen. Hängebrücke und Jetpack werden als Traversal-Experimente ergänzt und auf gute Steuerbarkeit sowie Koop-Nutzen getestet.

## Geplanter Koop-Horde-Modus

Ein eigenständiger Top-down-Koop-Modus konzentriert sich auf gemeinsames Verteidigen und stetig stärker werdende Alienwellen. Er ergänzt die scrollende Koop-Mission und den Deathmatch-Modus und nutzt dieselbe flache Bewegungsebene. Springen, Jetpack, Seile und Hängebrücken gehören ausschließlich zum geplanten Jump'n'Run-Side-Scroller.

- Die Gruppe hält einen Verteidigungspunkt in einer kompakten Arena und bleibt gemeinsam auf einem Bildschirm. KI-Kämpfer können fehlende Teamplätze unterstützen.
- Vor dem Start wird gewählt, ob Aliens aus allen Richtungen oder vorwiegend von einer Seite angreifen. Spawnzahl, Gegnermix, Tempo und Widerstand steigen mit jeder Welle.
- Nach jeder überstandenen Welle gibt es eine kurze sichere Versorgungsphase für Medikits und Waffen-Pickups.
- Jede Welle soll eine garantierte, pro Spieler nutzbare Upgrade-Gelegenheit geben, die die aktuell ausgerüstete Waffe verbessert. So bleibt die Belohnung im Koop fair und verlässlich. Nach der höchsten Waffenstufe kann die Belohnung in Heilung oder eine alternative Ausrüstung übergehen.
- Seltene Elitegegner und Bosswellen setzen Höhepunkte, ohne den Stellungskampf durchgehend zu unterbrechen.

### Ideenpool (optional, noch nicht festgelegt)

- Levelabschnitte können in einem klaren Rhythmus zwischen freiem Traversieren, kurzem Alienkampf, sicherem Versorgungsbereich und Verfolgungssequenz wechseln.
- Unterschiedliche Aliens können die Bewegung gezielt beeinflussen: ein Jäger bleibt dicht hinter der Gruppe, ein Spucker sperrt angekündigt einen Teil der Plattform und ein Kletterer greift von Wänden oder Decken an.
- Abzweigungen können einen sicheren längeren Weg und eine riskante Abkürzung anbieten. Zusätzliche Schalter oder Teamaktionen öffnen Vorteile, sollen aber den Weg nicht mit langen Wartezeiten blockieren.
- Der Granatwerfer kann brüchige Barrieren öffnen oder entfernte Schalter aktivieren. Med-Stationen könnten zugleich Jetpack-Energie auffüllen, damit Ressourcenmanagement den Spielfluss nicht stoppt.
- Ein Boss kann auf einer beweglichen Plattform oder über mehreren verbundenen Plattformen bekämpft werden. Seine klar angekündigten Angriffe verändern zeitweise sichere Standflächen und Sprungwege.
- Ein Sturz kann eine kurze Rettungsmöglichkeit für Teammitglieder auslösen; Checkpoints halten den Rückweg nach einem gescheiterten Versuch kurz.

## Entscheidungen für den ersten Prototyp

- Bis zu vier lokale Eingabegeräte. Gamepads können sämtliche Menü- und Spielfunktionen bedienen. Deathmatch lässt die Gesamtzahl zwischen zwei und acht Kämpfern wählen und füllt freie Plätze mit Bots; Teamkampf nutzt vier bis acht Kämpfer in Zweierschritten.
- Eine Forschungsstation mit Andockring, Kühllabor, Reaktorring und Brutkern. Wellen öffnen die Schleusen zum nächsten Sektor. Der Sentinel im Reaktorring verfolgt die Gruppe und kündigt seine gezielten Fächersalven an. Der Warden im Brutkern wechselt zwischen Ring- und Fächersalven und ruft in seiner zweiten Phase schnelle Aliens.
- Die Koop-Kamera arbeitet zwischen 75 und 128 Prozent Zoom. Der Sichtpuffer liegt innerhalb der Spielfläche zwischen HUD und Fußzeile.
- Koop-Spieler können Gefallene durch Nähe wiederbeleben. In der Arena gibt es Respawns; zehn Abschüsse beenden die Runde.
- Startwaffe Pulse. Aufsammelbar sind Burst SMG, Scatter, Rail Lance, Flammenwerfer, Arc Coil, Starbreaker und Spore Launcher. Pickups tauschen die aktuelle Waffe aus. Alle Waffen haben unbegrenzte Munition für kurze, ununterbrochene Prototyp-Runden.
- Jede Waffe hat vier Stufen (MK I bis MK IV), die pro Spieler und Waffe gespeichert werden. Waffen-Pickups desselben Typs erhöhen die Stufe; regelmäßig fallengelassene Upgrade-Chips verbessern die gerade ausgerüstete Waffe.
- Die Upgrades sind waffenspezifisch: Pulse feuert schneller, Burst verursacht mehr Schaden und streut weniger, Scatter erhält zusätzliche Projektile, Rail durchdringt mehr Gegner, Flame hat mehr Reichweite und einen größeren Trefferbereich, Arc springt zu mehr Zielen, Rocket vergrößert die Explosion und Spore fliegt schneller und länger.
- Der Koop-Kamerafokus und die Teamabstandsgrenze berücksichtigen nur lebende Spieler. Flammenwerfer-Sound und Flammenpartikel besitzen eigene WAV-Varianten beziehungsweise Sprite-Varianten; der Mündungsblitz wird an seinem sichtbaren Sprite-Ausgang auf den Waffen-Mündungsanker gesetzt.
- Eisblau für Spieler- und Stationssignale, Signalpink für den Boss und feindliche Projektile, eigene Waffenfarben, sichtbare Ringe und Dreiecksmarkierungen. Grafik und Arcade-Sounds entstehen im Projekt.

## Boden, Materialien und Spieler-Ping

- Der Boden ist eine selbst erzeugte nahtlose Bodentextur. Shared-Texturen werden mit stabiler Variantenauswahl jeweils einmal pro Quaderfläche abgebildet und nicht gekachelt. Materialparameter liegen in `Content/Textures/Shared/materials.json`; metallische Quader nutzen höhere metallische Spiegellichter, Beton und Rost bleiben rau und matt.
- Waffen-Pickups und alle Spielerprojektile werden als separate PNG-Sprites gezeichnet. Die Waffen-Pickups verwenden die Waffenreferenzen als freigestellte Icons.
- Der 3D-Kamerafokus wird aus demselben Vollbildmittelpunkt wie die 2D-Projektion abgeleitet, damit Modelle, Waffenmündungen, Schüsse und Bodenkoordinaten auf dieselben Bildpunkte fallen.
- Projektile starten exakt am projizierten `muzzle_weapon`-Anker des getragenen Waffenmodells. Der Ping ersetzt die Spielernummer über der Figur: H auf der Tastatur und Y auf dem Controller zeigen die eigene Position kurz mit einem Leucht- und Ringsprite an.
