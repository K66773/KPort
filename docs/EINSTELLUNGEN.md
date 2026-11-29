# Einstellungen

Alles im Launcher gilt ab dem nächsten Start. Eine laufende Sitzung liest die Tastaturdatei sofort neu, die Grafikstufe erst nach einem neuen Start.

Ausgabe ist 1920×1080. DLSS Quality bleibt an. Die interne Auflösung liegt darunter. Raytracing ist aus.

## Frame Generation

| Stufe | Was sie tut |
| --- | --- |
| aus | Nur DLSS Quality |
| 2x | Ein generiertes Bild zwischen zwei gerenderten |
| 3x, 4x, 6x | Mehr generierte Bilder. Die gerenderte Rate und die angezeigte Rate bleiben zwei Werte |

Welche Stufe ohne Zusatz geht, hängt von der Karte ab.

| Karte | Ohne Zusatz | Mit MFG-Mod |
| --- | --- | --- |
| GeForce RTX 50 | 2x, 3x, 4x und 6x | nicht nötig |
| GeForce RTX 40 | 2x | 3x, 4x und 6x |
| GeForce RTX 20 und 30 | aus | 2x, 3x, 4x und 6x |

Die Voreinstellung ist 6x auf RTX 50, 2x auf RTX 40, aus auf älteren NVIDIA-Karten.

## MFG-Mod

Der Haken **MFG-Mod auf RTX 40/30/20 erlauben** lädt `optional\MFGUnlocker.dll` (MFG Unlocker 1.7.2, fremdes Projekt, MIT). NVIDIA bietet DLSS Frame Generation erst ab RTX 40 an, und mehr als 2x erst ab RTX 50. Der Mod ist der Weg, dieselben Stufen auf älterer Hardware zu versuchen. Er ist aus, bis der Haken gesetzt ist.

Dafür braucht es:

- den Haken im Launcher
- eine Stufe, die die Karte von sich aus nicht kann
- `optional\MFGUnlocker.dll` im Installationsordner
- einen NVIDIA-Treiber, den `nvidia-smi` liest
- einen Neustart der Sitzung

Ohne Haken verweigert der Start eine Stufe, die den Mod braucht. 6x auf einer RTX 4060 ist hier nicht als stabile Einstellung geprüft. Wenn das Bild stehen bleibt oder die Sitzung schließt, den Haken aus und 2x oder aus wählen.

## Weitere Schalter

- **Mod-Menü (F4).** Lädt die Mod-Datei. Cheats sind beim Start aus. F4 öffnet das Menü im Spiel.
- **PC-Steuerung.** Tastatur und Maus. Das Layout liegt in `pc-controls-v2.ini` und lässt sich im Launcher ändern.
- **Spielstände.** Der markierte Stand ist der Ordner `userdata\story`. Ein neuer Stand ist leer. Wechseln geht nur, solange das Spiel zu ist.
- **Diagnose.** `sessions` des letzten Laufs. Enthält Pfade dieses PCs. Nicht ungeprüft weitergeben.
