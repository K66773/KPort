KPort 0.3 portable

Windows 10 oder 11, 64-bit. NVIDIA-Treiber mit nvidia-smi. .NET Framework 4.8.
Keine Python-, Rust- oder Visual-Studio-Installation.

1. ZIP in einen beschreibbaren Ordner entpacken.
2. KPort.exe starten.
3. Die eigene game_scarlett_master.exe (Build 1.0.2.1, Zeitstempel 1794606036) auswählen, falls die Suche sie nicht findet.
   Daneben müssen shaders.rpf, common.rpf, script.rpf, levels.rpf und textures.rpf liegen.
4. Einrichten. Das Paket kopiert sich nach %LOCALAPPDATA%\Programs\KPort, legt auf Wunsch eine Desktop-Verknüpfung an und übersetzt die Shader auf dieser GPU.
5. Danach startet das Spiel. Spätere Starts über die Verknüpfung oder KPort.exe im Installationsordner.

Spieldateien, Spielstände und Shader-Caches sind nicht im Paket.
Spielstände: userdata\story im Installationsordner. Weitere Stände: userdata\slots.
Deinstallation: Installationsordner und die Desktop-Verknüpfung entfernen. Der Spielordner bleibt unverändert, bis auf shvi\ für die optionale Mod-Datei. Vorherige Kopien liegen unter backups\.

Einstellungen und der experimentelle MFG-Mod: docs\EINSTELLUNGEN.md
Ausführliche Einrichtung: docs\INSTALL.md
Lizenz: GNU GPL-3.0-or-later. Text: LICENSE. Hinweis: licenses\KPORT.txt.
Fremde Komponenten behalten ihre eigene Lizenz: licenses\KOMPONENTEN.txt.
