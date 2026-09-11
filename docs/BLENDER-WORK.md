# Blender und ChatGPT Work

Das Projekt kann vollständig in Codex mit Blender-Python, Godot und C# weiterentwickelt werden. Eine zusätzliche Blender- oder Godot-MCP-Anbindung ist nicht erforderlich. Work eignet sich optional für eine separate Aufgabe zur Gestaltung der Modelle.

## Einrichtung

1. Blender installieren. Für die gelieferten Modelle wurde Blender 4.5.3 LTS verwendet. Godot 4.7.2 .NET ist im Projekt über `tools/Setup.ps1` verfügbar.
2. In der Desktop-App ChatGPT → Work wählen und „Work locally“ verwenden, damit die Aufgabe auf lokale Programme und Dateien zugreifen kann.
3. Falls grafische Bedienung benötigt wird: Plugins → Computer Use installieren/aktivieren; Server und Skill einschalten.
4. Unter Settings → Computer use den Zugriff auf Blender und Godot prüfen. Unter Windows die gerade bediente Anwendung sichtbar lassen.
5. Work nur die Assets bearbeiten lassen, während die Spielintegration in der bestehenden Codex-Aufgabe bleibt. Nicht gleichzeitig dieselben Dateien verändern lassen.

Quellen: [Work einrichten](https://learn.chatgpt.com/docs/get-started-with-work), [Computer Use](https://learn.chatgpt.com/docs/computer-use), [Godot und Blender/GLB](https://docs.godotengine.org/en/stable/tutorials/assets_pipeline/importing_3d_scenes/available_formats.html).

## Kopierbarer Prompt

```text
Arbeite lokal an den Original-3D-Assets von Möwenhappen – Die Küstenschublade.
Projekt: C:\Users\abcde\Downloads\CozyGame

Lies zuerst docs/SORTIERDEMO.md und tools/CreateSortingAssets.py.
Prüfe verfügbare Werkzeuge und vorhandene Blender-/Godot-Installationen.
Verwende Blender-Python und GLB-Export, falls keine spezielle Anbindung existiert.

Verbessere die bestehenden Miniaturen unter ArtSource/Sorting und Assets/Sorting:
weiches 3D-Diorama, warmer Holztisch, matte Materialien, klare Silhouetten,
Creme, Salbei, Meeresblau und Koralle, eigene Möwenmarke.
Behalte die 18 stabilen Objekt-IDs, Stellflächen und sechs Warenfamilien bei.
Die Gegenstände werden in einer Ebene sortiert und in 90-Grad-Schritten gedreht.

Beginne mit drei repräsentativen Modellen. Zeige sie unter der tatsächlichen
Godot-Kamera und Beleuchtung, bevor du die übrigen Waren verfeinerst.
Liefere bearbeitbare .blend-Dateien, GLBs und reproduzierbare Erzeugungsskripte.
Einheitliche Maße, Ursprungspunkte und gut erkennbare Formen sind wichtig.

Beschränke Änderungen auf Assets und eine separate Vorschauszene.
Verändere keine Spielregeln, Speicherstände, Updatekanäle oder Releases.
```
