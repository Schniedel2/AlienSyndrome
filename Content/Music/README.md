# Störfall im Hubwerk – Musik

Für alle drei Suno-Prompts **Instrumental** wählen. Die Stücke sollen zusammengehören. Wenn möglich, den ersten gelungenen Track als musikalische Referenz für die beiden anderen verwenden. Das gemeinsame Ziel sind 112 BPM, D-Moll und ein kurzes absteigendes Motiv aus drei Tönen.

## Erkundung

**Datei** `Hubwerk-Exploration.wav`

> Instrumental sci-fi facility exploration music for a top-down co-op game, 112 BPM, D minor. Introduce a short descending three-note motif on a muted analog synth. Use soft machine hum, distant metallic resonances, an occasional dry mechanical tick and a sparse sub pulse. Quiet concentration and curiosity inside a working machine hall. Keep the upper mids open for alarms, footsteps and weapon sounds. Maintain an even atmosphere with gentle variations and no big build-up. End with a short return to the opening texture so the track can loop. No vocals, no dialogue, no recognizable samples.

## Gefecht an den Stromfeldern

**Datei** `Hubwerk-Combat.wav`

> Instrumental industrial sci-fi combat cue for a top-down co-op game, 112 BPM, D minor. Reprise a short descending three-note analog synth motif under dry syncopated drums, a tight bass pulse and uneven brushed-metal percussion. Two players are taking positions in a machine hall under pressure. Keep the groove urgent and controlled, with space around each hit and an uncluttered upper midrange for weapon and alarm cues. Start promptly in the groove, vary it in short phrases and return to the opening rhythm at the end for looping. No vocals, no trailer risers, no recognizable samples.

## Titan

**Datei** `Hubwerk-Boss.wav`

> Instrumental industrial sci-fi boss music for a top-down co-op game, 112 BPM, D minor. Give the same short descending three-note motif to a low, slightly distorted synth. Add heavy, widely spaced hydraulic drum hits and syncopated percussion around a steady pulse. The factory guardian takes control of moving steel barriers. Use brief rhythmic gaps, where the game can clearly signal a volley, and a second phrase with denser percussion. Keep the melody sparse, let the beat settle back into the opening pattern for looping, and avoid a final crescendo or ending hit. No vocals, no dialogue, no recognizable samples.

## Suno-Varianten und Laufzeitdateien

Alle sechs generierten Varianten liegen hier. Die unnummerierte Datei je Kategorie ist als aktuelle Spielmusik eingebunden. Die `-02`-Dateien bleiben als Alternativen erhalten.

| Rolle | Aktuell im Spiel | Alternative | Suno-Varianten |
| --- | --- | --- | --- |
| Erkundung | `Hubwerk-Exploration.wav` | `Hubwerk-Exploration-02.wav` | [1](https://suno.com/song/19f0e12f-7bd3-4a35-96ad-b6d66f813ef4), [2](https://suno.com/song/0038d334-3ea6-423f-b41e-c6a88bb752b7) |
| Gefecht | `Hubwerk-Combat.wav` | `Hubwerk-Combat-02.wav` | [1](https://suno.com/song/e08aaef2-8082-4190-ba7f-962e6291f61e), [2](https://suno.com/song/b0cc156b-a61a-4b81-b4f1-950df4b9efc6) |
| Boss | `Hubwerk-Boss.wav` | `Hubwerk-Boss-02.wav` | [1](https://suno.com/song/a02dd20e-f97d-45ad-ac6b-c1a712d062e3), [2](https://suno.com/song/2362aab0-b7cd-4192-b323-8ab84d942b23) |

Die WAVs sind Stereo-PCM mit 16 Bit bei 48 kHz und jeweils rund einer Minute Länge. `MissionScore` spielt Exploration, Combat und Boss in Schleife und blendet zwischen den Zuständen über.

## Ruf aus der Dunkelzone

Die drei Instrumentalstücke gehen von analoger Sci-Fi-Elektronik der Achtziger aus. Die Vorgaben für die Generierung waren 116 BPM, A-Moll und ein kurzes Funksignal aus A, C, E und D. Von jedem Stück ist die erste Variante als WAV eingebunden.

| Einsatz | Spielmusik | Zweite Suno-Variante |
| --- | --- | --- |
| Erkundung | [Dunkelzone-Exploration.wav auf Suno](https://suno.com/song/ee5af0aa-eb22-4d75-85a3-63afeadf869a) | [Anhören](https://suno.com/song/d970ee63-1e03-4914-8bc1-607b149fd38f) |
| Angriff auf ein Relais | [Dunkelzone-Combat.wav auf Suno](https://suno.com/song/fd322da0-d447-496d-8f54-501a702fa57a) | [Anhören](https://suno.com/song/378d0a16-59df-42a1-a496-687dcf9a1f70) |
| Relaiswächter | [Dunkelzone-Boss.wav auf Suno](https://suno.com/song/03c65fe4-f4d5-4263-b075-b525324cf20c) | [Anhören](https://suno.com/song/bd1ef78c-4bb1-4aca-ac13-62eb00030476) |

Deathmatch wählt beim Start zufällig einen Track aus den vorhandenen Combat- und Boss-WAVs und läuft in Schleife. Schattenprotokoll und Doppelkern nutzen die Dunkelzone-Stücke.

## Suno-Prompt für das Titelmenü

**Instrumental** wählen und etwa 60 bis 90 Sekunden anpeilen.

> Original instrumental main-menu theme for Void Relay, a sci-fi co-op game. Relaxed late-1970s and early-1980s analog space electronica at around 84 BPM. Warm overlapping synth pads, a soft rounded bass pulse, sparse chimes and a gentle sequencer pattern that slowly changes filter and stereo position. Write a new, understated melody with space between phrases. Evoke the quiet approach to a space station after a long flight. Keep the dynamics calm and the arrangement open for menu sounds. Begin with the main texture already present and return to it for a smooth loop. Instrumental throughout, with soft percussion, no big build or final hit.

## Titelmusik

`AlienSyndrome-Intro.wav` ist die geloopte Musik im Startmenü. Sie wird beim Verlassen des Menüs ausgeblendet; während einer Partie übernimmt wieder der Soundtrack der jeweiligen Koop-Mission. Die Titelmusik nutzt denselben Musikpegel wie die Missionsmusik.

