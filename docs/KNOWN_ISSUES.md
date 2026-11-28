# Known issues

This preview makes the tested runtime available for experimentation. It is not a finished PC port.

- **Frame delivery:** walking can cause long stalls. Stable 30 FPS has not been verified; averages apply to their stated scene, resolution and interval.
- **Faces and skin:** some opening scenes and camera angles show patchy shading or multicoloured pixels.
- **Hair and lighting:** orange/yellow highlights, square artifacts and incorrect interaction with glass remain visible.
- **Water:** later scenes can show pale or white water and incorrect lighting.
- **Indirect light:** the profile replaces part of the original lighting. Render resolution does not establish correct native lighting.
- **Crashes:** some attempts have ended before measurement. A successful short route does not establish story-wide stability.
- **Resources:** runtime and caches can consume substantial memory and disk space. Tests on 32 GB RAM showed paging pressure. The launcher imposes no process RAM cap.
- **Coverage:** later rooms, cinematics and the boat sequence have loaded; completing every mission has not been verified.

The download uses the tested KPort renderer. The Neptune compiler experiment is separate. Changes are promoted after checks and game comparisons are reviewed.

Report repeatable problems through [Issues](https://github.com/K66773/KPort/issues), with the release, scene, hardware and a short relevant log excerpt. Keep game assets, full dumps, saves and extracted shaders private.
