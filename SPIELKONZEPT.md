# Void Relay

Void Relay ist ein eigenständiger C#-Shooter in MonoGame. Als Orientierung für Tempo, Perspektive und Zusammenspiel dienen Alien Syndrome aus der Heimcomputer-/Amiga-Ära und die Idee eines Doom-artigen Gefechts aus der Draufsicht. Schauplatz, Figuren, Level und Waffen bekommen eine eigene Gestaltung.

## Verbindliche Spielvorgaben

- Lokaler Couch-Koop in einer festen hohen Draufsicht. Spielfiguren, Aliens, Waffen und Deckung sind echte 3D-Modelle. Eine zentrale Perspektivkamera zeigt deren Volumen. 2D-Weltgrafik, 3D-Modelle, Schatten und Zielumrechnung teilen dieselbe Projektion.
- Alle menschlichen Spieler teilen sich ein Bild. Die Kamera zoomt bei wachsendem Abstand automatisch heraus. Spieler können den Zoom auch per Controller ändern. Um jede Spielfigur bleibt am maximalen Zoomabstand Platz für die Umgebung und mögliche Angreifer.
- Die Zoomstufe hat ein Limit. Steht jemand am linken Bildrand, kann der Rest der Gruppe nur bis zur maximalen Distanz nach rechts laufen. Sobald die zurückgebliebene Person aufschließt, geht es weiter. Das Prinzip gilt in beide Achsen.
- Die Spiellogik und alle Bewegungen bleiben auf einer einzigen flachen 2D-Ebene. Modelle verleihen der Darstellung sichtbare Höhe und Volumen. Die aktuellen Levels verwenden als Hindernisse nur Quader mit eindeutigem Footprint; niedrige Quader blockieren Figuren, lassen Projektile aber passieren. Rampen, Brücken und sich überlagernde begehbare Ebenen sind vorerst ausgeschlossen.
- Viele verschiedene Waffen mit einsammelbaren Pickups. Leuchtende Schüsse, Mündungsfeuer, Explosionen, Partikel, Feuer und andere helle Gefechtseffekte sind ein zentraler Teil des Spielgefühls.
- Flammenwaffen verteilen ihre Geschosse zufällig über den Feuerradius. Flammenpartikel verwenden annähernd runde, transparente Sprites ohne feste Bildrichtung; die Bewegung entsteht durch ihre Verteilung, Drehung und ihr Ausblenden.
- Der Boden muss als eigener, kontrastreicher Stahlbelag mit sichtbarem Raster auch unter dunkler Beleuchtung erkennbar bleiben.
- Szenenboden, Sektorübergänge und Waffen-Pickups bleiben beim Rendern der volumetrischen Schatten erhalten; Pickups liegen zeichnerisch über der Deckung.
- Leucht-Halos müssen premultipliziertes Alpha verwenden, damit sie weich auslaufen und keine rechteckigen Texturflächen zeigen.
- Alternativmodus: Deathmatch mit bis zu acht Kämpfern in einer Arena. Die komplette Arena bleibt für alle auf einem Bildschirm sichtbar; die Kamera scrollt oder zoomt nicht. Bots füllen die einstellbare Teilnehmerzahl auf. Regeln: Frag-Limit (10 Abschüsse), Zeitlimit (3 Minuten), letzter Überlebender (ohne Respawn), Teamkampf (zwei Teams, mindestens vier Kämpfer, 20 Team-Abschüsse) und Team-Deathmatch (zwei Teams, mindestens vier Kämpfer, drei Minuten; das Team mit den meisten Abschüssen gewinnt).
- Der Prototyp läuft zunächst am PC. Xbox ist das spätere Plattformziel.
- Stilrichtung: 2,5D mit echtem Volumen für Figuren, Aliens und niedrige Deckung. Leuchtende Schüsse, Explosionen, Rauch und Partikel bleiben als 2D-Sprites besonders gut lesbar. Die zentrale Perspektivprojektion gleicht ihre Bodenkoordinaten an die unveränderte 2D-Spiel- und Kollisionsfläche an.

## Vorschlag für den nächsten Ausbau

- Der Andockring bleibt der Einstieg. Auf Leviathan kann eine einzeln wählbare Expertenmission folgen. Deathmatch bleibt der Modus für kurze Runden mit der Gruppe. Dort haben die offenen Bot- und Arena-Themen Vorrang vor weiteren Regeln.
- **Arbeitstitel „Leviathan: Brutkammer“**. Ein Spieler lockt den Riesenboss über eine markierte Stromschiene. Ein anderer löst von einer Konsole aus einen Reaktorpuls aus, der für wenige Sekunden den Kern freilegt. Andere Spieler halten den Weg zur Konsole frei oder nutzen das Angriffsfenster. Solo bleibt die Konsole nach der Aktivierung länger scharf und löst den Puls aus, sobald der Boss die Schiene kreuzt.
- Ein kurzer Vorraum zeigt die Schiene und den Puls in einer überschaubaren Begegnung. Im Finale versperrt der Boss zeitweise einzelne Wege und versetzt die Gruppe unter Druck, die nächste Öffnung vorzubereiten. Die Schiene und die Verwundbarkeit sind über Modell, Bodenanzeige und Ton erkennbar. Schiene, Konsole und Ausweichweg passen in den gemeinsamen Kamerabereich.
- Zuerst eine Halle mit vorhandenem Bossmodell und zwei Phasen erproben. Bei einem Fehlschlag startet die Gruppe am Eingang der Halle mit der Ausrüstung vom Beginn des Versuchs. In Solo und mit zwei bis vier Spielern prüfen, ob Deckung, Locken und Wiederbeleben funktionieren, wie viel Zeit zum Reagieren bleibt und wann sich ein weiterer Angriff lohnt. Danach über ein eigenes Bossmodell und weitere Räume entscheiden.
- Horde bietet eine eigene Arena, in der sich Gegnerkombinationen und Bossangriffe unter kontrollierten Bedingungen erproben lassen.

## Asymmetrische Arenamodi

- **Schaltersturm.** Zwei blaue Verteidiger starten links mit zwei exklusiven Laser-Minigun-Pickups in ihrer Basis. Vier oder sechs rote Angreifer starten rechts. Blau bekommt je einen Punkt für einen Abschuss. Rot bekommt je einen Punkt für das Drücken des Schalters in der blauen Basis. Der Schalter lädt fünf Sekunden nach. E oder Gamepad-A bedient ihn aus der Nähe. Nach drei Minuten gewinnt das Team mit den meisten Punkten.
- Für Schaltersturm stehen Andockring und Frachtmaze zur Wahl. Die Schalterposition ist je Arena festgelegt. Die Arenaauswahl übernimmt beim Moduswechsel eine kompatible Karte oder wechselt auf die erste passende. Weitere Arenen für asymmetrische Modi erst aufnehmen, wenn Wege, Deckung, Ziele und Respawns für beide Seiten geprüft sind.

Weitere Ideen:

- **Kernraub (Favorit, 2 gegen 4).** Zwei Eindringlinge stehlen einen Reaktorkern und bringen ihn zu einer von zwei Schleusen auf ihrer Seite. Ein begrenzter Konsolenzugriff schließt für einige Sekunden eine ausgewählte Querverbindung. Vier Wachleute können den Kern nach einem Abschuss zurückbringen oder ihn bis zum Rundenende sichern. Der Träger ist für alle sichtbar markiert und kann seine Waffe weiter benutzen. Zwei Zugänge zum Kern und zwei Fluchtwege erlauben Täuschung und Abfangen. Für einen ersten Versuch die Frachtmaze und vorhandene Schottmechanik verwenden. 2 gegen 6 erst nach Runden mit 2 gegen 4 abstimmen.
- **Schleusenwache (2 gegen 4).** Zwei Verteidiger bedienen manuell gerichtete Geschütze und entscheiden, wann sie ihren Posten verlassen, um ein Schott zu steuern. Vier Angreifer öffnen nacheinander zwei Relais. Die Geschütze müssen abkühlen, ihre Sichtfelder sind begrenzt und ihre Bedienplätze haben Flankenwege.
- **Schwarmwechsel.** Zwei Spieler starten als schnelle Nahkampf-Aliens, die übrigen als bewaffnete Marines. Ein besiegter Marine wechselt beim Wiedereinstieg zum Schwarm. Die Marines gewinnen, wenn beim Ablauf der Zeit noch jemand steht. Der Schwarm gewinnt, sobald alle Marines gewechselt haben.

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

## Horde

- Horde hat einen eigenen Hauptmenüpunkt, eigene Optionen und eine Ergebnisanzeige für besiegte Aliens und abgeschlossene Wellen. Auf dem Quarantänedeck kämpfen bis zu vier Menschen und Bots auf einer festen gemeinsamen Ansicht. Die Mitte dient als Versorgungsplatz.
- Angriffe kommen auf Wunsch nur aus Osten oder aus vier Richtungen. Gegnerzahl, Tempo und Lebenspunkte steigen in den ersten Wellen in begrenztem Umfang. Jede dritte Welle setzt einen Boss ein, abwechselnd Sentinel, Riftweber, Nebelrochen und Bastion.
- Nach einer kurzen Vorbereitung beginnt die erste Welle. Zwischen späteren Wellen bleiben elf Sekunden für wechselnde Waffen, Medikits, gelegentliche Schilde und ein farbig markiertes Upgrade pro Spielerplatz. Das Upgrade stärkt die aktuell ausgerüstete Waffe oder heilt, wenn sie bereits MK IV erreicht hat.
- Spieler und Bots können sich im Gefecht durch Nähe wiederbeleben. Überlebt jemand eine Welle, kehren noch Gefallene zur Versorgung zurück. Sind alle gleichzeitig gefallen, endet der Durchlauf.
- Die Horde-Lobby und der Ergebnisbildschirm zeigen den lokalen Rekord für die jeweilige Angriffsrichtung und die Anzahl an Menschen und Bots. Nur vollständig überstandene Wellen zählen. Das Spiel speichert einen höheren Bestwert sofort zusammen mit den lokalen Einstellungen.

### Ideenpool (optional, noch nicht festgelegt)

- Levelabschnitte können in einem klaren Rhythmus zwischen freiem Traversieren, kurzem Alienkampf, sicherem Versorgungsbereich und Verfolgungssequenz wechseln.
- Unterschiedliche Aliens können die Bewegung gezielt beeinflussen: ein Jäger bleibt dicht hinter der Gruppe, ein Spucker sperrt angekündigt einen Teil der Plattform und ein Kletterer greift von Wänden oder Decken an.
- Abzweigungen können einen sicheren längeren Weg und eine riskante Abkürzung anbieten. Zusätzliche Schalter oder Teamaktionen öffnen Vorteile, sollen aber den Weg nicht mit langen Wartezeiten blockieren.
- Der Granatwerfer kann brüchige Barrieren öffnen oder entfernte Schalter aktivieren. Med-Stationen könnten zugleich Jetpack-Energie auffüllen, damit Ressourcenmanagement den Spielfluss nicht stoppt.
- Ein Boss kann auf einer beweglichen Plattform oder über mehreren verbundenen Plattformen bekämpft werden. Seine klar angekündigten Angriffe verändern zeitweise sichere Standflächen und Sprungwege.
- Ein Sturz kann eine kurze Rettungsmöglichkeit für Teammitglieder auslösen; Checkpoints halten den Rückweg nach einem gescheiterten Versuch kurz.

## Entscheidungen für den ersten Prototyp

- Bis zu vier lokale Eingabegeräte. Gamepads können sämtliche Menü- und Spielfunktionen bedienen. Deathmatch lässt die Gesamtzahl zwischen zwei und acht Kämpfern wählen und füllt freie Plätze mit Bots; Teamkampf und Team-Deathmatch nutzen vier bis acht Kämpfer in Zweierschritten.
- Team-Modi behalten die letzte Teamzuordnung als Vorauswahl. Vor dem Match zeigt eine vertikale Liste alle lokalen Spieler und Bots; Links/Rechts ordnet die markierte Karte Team 1 oder Team 2 zu. Jeder Bot zeigt eine Stärkestufe von 1 bis 5. Reguläre Team-Modi starten nur mit gleich großen Teams; eine ungültige Verteilung sperrt den Start. Team 1 startet und respawnt links, Team 2 rechts. Figuren tragen die Teamfarbe am Modell und behalten ihre individuelle Spielerplatzfarbe als Bodenring; der HUD-Kopf zeigt den Teamstand. Der frühere Angriff/Verteidigung-Prototyp wurde aus dem Spiel entfernt und muss vor einer späteren Rückkehr neu entworfen werden.
- Eine Forschungsstation mit Andockring, Kühllabor, Reaktorring und Brutkern. Wellen öffnen die Schleusen zum nächsten Sektor. Der Sentinel im Reaktorring verfolgt die Gruppe und kündigt seine gezielten Fächersalven an. Der Warden im Brutkern wechselt zwischen Ring- und Fächersalven und ruft in seiner zweiten Phase schnelle Aliens.
- Generatoren, Konsolen, Ventilatoren, Antriebe, Reaktoren, Reaktorkerne, Server und Wärmetauscher geben den Sektoren und Arenen unterscheidbare Silhouetten. Niedrige und hohe Deckung behalten ihre 2D Kollisionsregeln. Die Sektorübergänge führen durch eine mittige Schleuse mit zwei automatisch zurückfahrenden Flügeln.
- Die eigenständige Koop-Mission „Störfall im Hubwerk“ führt von einer ruhigen Zufahrt mit drei versetzt fahrenden Schotts in die Stromverteilung. Dort muss das Team einen Hinterhalt überstehen und zwei Felder gleichzeitig halten. Ein einzelner lebender Spieler kann die Felder nacheinander sichern. Hinter der zweiten Schleuse kündigt der Titan abwechselnd zwei Schottreihen an, hebt sie an und feuert dann seine Salve. Die seitlichen Wege bleiben als Ausweichrouten frei. Die angehobenen Wände fangen auch die Schüsse des Titan ab.
- Die Kampagnenauswahl startet ausschließlich am Anfang einer vollständigen Koop-Kampagne. Neben dem Andockring und der eigenständigen Hubwerk-Mission gibt es „Schattenprotokoll“: vier neu belegte Abschnitte mit Quarantänepassagen, wechselnden Dampf- und Giftgasventilen, Reaktorraum und einem Titan-Finale. Boss-Siege zeigen erst eine mehrsekündige Zerstörungssequenz mit Folgeexplosionen; danach erscheint der Missionsabschluss.
- „Ruf aus der Dunkelzone“ ist eine eigenständige Koop-Mission. Das erste Relais öffnet die Station in Ruhe. Zwei weitere Relais ziehen nacheinander Angriffe aus entgegengesetzten Gängen an. Nach der letzten Welle öffnet der Sendekern mit einem Versorgungspunkt. Der Relaiswächter kündigt Fächersalven und Ringwellen mit einer offenen Seite an. Drei instrumentale Synthesizer-Stücke begleiten Erkundung, Gefechte und Finale.
- Nach dem Koop-Sieg zeigt das Spiel den nächsten Einsatz mit einem Countdown. Ein neuer Einsatz startet mit derselben Gruppe und eigener Ausrüstung. Nach dem letzten Einsatz bleibt der Ergebnisbildschirm stehen. Alle Koop-Einsätze verwenden phasenabhängige Musik aus den vorhandenen Hubwerk- und Dunkelzone-Stücken.
- „Doppelkern“ ist eine große Halle für einen gleichzeitigen Kampf gegen Bastion und Prisma. Bastion setzt die Gruppe mit Ring- und Fächersalven unter Druck. Prisma markiert die Positionen aller lebenden Spieler für zeitversetzte Einschläge. Fällt ein Boss, wird der andere aggressiver. Ein Bodenfeld hält das optionale Waffenlager offen. Nach dem Loslassen bleibt die Tür sechs Sekunden offen. Der Innenöffner verhindert eine Sackgasse.
- „Leviathan“ folgt auf Doppelkern und ist auch einzeln im Koop-Menü wählbar. Auf einen Ausrüstungsraum folgen drei Kampfdecks mit zwei, drei und drei Bossen pro Welle. Jedes Deck startet, sobald alle lebenden Spieler die Schwelle passiert haben. Zwischen den Decks stehen Medipacks und Waffen-Upgrades bereit. Auf dem letzten Deck setzen zwei Begleiter das Team zusätzlich unter Druck, während der Koloss mit Ringsalven, Fächern und markierten Einschlägen angreift. Der Koloss verwendet das vergrößerte Bastion-Modell. Kurz vor und nach jeder Attacke liegt sein Kern frei und er nimmt vollen Schaden.
- Reaktoren laden sichtbar auf. Kleine Lichtbögen am Kern zeigen volle Ladung an. Pro Ladung schlägt genau ein Blitz in den nächsten verwundbaren Spieler in Reichweite ein oder fährt nach einigen Sekunden ohne Ziel senkrecht nach oben.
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
