# KPort einrichten

KPort ist eine portable Windows-Laufzeit für eine eigene Xbox-Series-Fassung des Spiels, Build 1.0.2.1. Das Paket enthält die Laufzeit, den Launcher und die Lizenzen. Es enthält keine Spieldateien, keine Spielstände und keinen Shader-Cache.

## Voraussetzung

- Windows 10 oder 11, 64-bit
- NVIDIA-Grafikkarte und ein Treiber, den `nvidia-smi` ausgibt
- .NET Framework 4.8, auf Windows 10/11 vorhanden
- Eigene Spieldateien, Build 1.0.2.1. Die EXE heißt `game_scarlett_master.exe` und trägt den Zeitstempel 1794606036
- Neben der EXE: `shaders.rpf`, `common.rpf`, `script.rpf`, `levels.rpf`, `textures.rpf`
- Schreibrecht auf den Zielordner. Kein Administrator nötig

## Ablauf

1. Das ZIP vollständig entpacken. Nicht aus dem ZIP-Fenster starten.
2. `KPort.exe` starten.
3. Die Einrichtung sucht die Spiel-EXE unter Downloads, Desktop, Dokumente, `Games` und den festen Laufwerken. Dauert das zu lange oder findet sie nichts, die EXE selbst wählen.
4. Zielordner prüfen. Voreinstellung ist `%LOCALAPPDATA%\Programs\KPort`. Ein anderer beschreibbarer Ordner geht auch. Der Zielordner darf nicht im Paketordner liegen und ihn nicht enthalten.
5. **Einrichten und spielen.** Danach prüft KPort jede Paketdatei, kopiert sie, merkt sich den Spielordner und startet die Shader-Übersetzung.
6. Die Übersetzung läuft allein. Shader, die diese Fassung nicht übersetzen kann, werden gezählt und ausgelassen. Sie brechen die Einrichtung nicht ab. Weitere Pipelines entstehen beim Spielen.
7. Ist die Übersetzung durch, öffnet sich der Launcher und das Spiel startet.

Ein späterer Start überspringt die Einrichtung, solange `install.json` und `shader-ready.json` zum Spiel, zur GPU und zum Treiber passen.

## Was lokal entsteht

| Ort | Inhalt |
| --- | --- |
| Installationsordner | Launcher, Laufzeit, Lizenzen |
| `userdata\story` | Aktiver Spielstand |
| `userdata\slots` | Abgelegte Spielstände |
| `cache` | Shader und Pipelines dieser GPU |
| `sessions`, `diagnostics`, `last-error.log` | Diagnose der letzten Läufe |
| `shvi` im Spielordner | Optionale Mod-Datei. Originalarchive werden nicht ersetzt |

## Shader erneut übersetzen

Im Launcher **Shader neu übersetzen**. Das löscht nur den Cache dieses Installationsordners und übersetzt neu. Die Spieldateien und die Spielstände bleiben.

## Lizenz

KPort steht unter der GNU GPL Version 3 oder jeder späteren Version. Der Text liegt als `LICENSE` bei. Launcher und Supervisor sind `Copyright (C) 2026 66773`. Der passende Quelltext der Grafiklaufzeit liegt unter `source\`. NVIDIA Streamline, der MFG Unlocker und die Microsoft-Laufzeiten behalten die Lizenzen aus `licenses\KOMPONENTEN.txt`.

## Entfernen

Installationsordner löschen, Desktop-Verknüpfung `KPort.lnk` löschen. Spielordner und `shvi` nur anfassen, wenn die Mod-Datei mit weg soll. Vorherige `shvi`-Dateien liegen unter `backups` im Installationsordner.
