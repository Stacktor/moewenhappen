# Möwenhappen — Die Küstenschublade

Konzeptdemo 0.1.0 · Windows x64 · Godot .NET / C#

## Starten

Das vollständige Windows-ZIP in einen **eigenen Ordner** entpacken. `Moewenhappen.exe` starten. Godot, Blender und .NET müssen zum Spielen nicht installiert werden. Die frühere Alpha kann daneben bleiben.

Im Hauptmenü „Neue Schublade“ wählen, einen der drei Spielplätze benennen und eine Regel auswählen. Fortsetzen und Spielstände laden vorhandene Lieferungen. Es gibt keine Uhr und keinen Kundendienst.

## Einräumen

18 Waren liegen gemischt auf der salbeifarbenen Matte. Die sechs Fächer gehören zu Getränken, Konserven, Saucen, Vorräten, Verpackungen und Werkzeugen. Die Waren passen in einer Ebene vollständig hinein; gelegentlich musst du drehen oder bereits platzierte Dinge verschieben.

- **Fächer packen:** Jede Warengruppe gehört in ihr Fach. Jede überlappungsfreie Anordnung innerhalb des Fachs ist erlaubt.
- **Feste Plätze:** Position und Vierteldrehung müssen dem vorgesehenen Muster entsprechen. „Hinweis“ zeigt kurz eine passende Stelle.
- Maus gedrückt halten und ziehen, oder kurz klicken und erneut klicken zum Ablegen.
- `Q/E` oder Mausrad drehen; die Pfeiltasten oben links funktionieren ebenfalls.
- Rechtsklick oder Escape bricht das Aufheben ab.
- `Strg+Z` oder der Rückgängig-Knopf nimmt die letzte Ablage zurück.
- Auf der Matte ablegen schickt die Ware auf ihren ursprünglichen Ablageplatz zurück.
- „Neu ordnen“ legt alle Waren zurück auf die Matte. Geld bleibt erhalten; diese Lieferung bezahlt keine Ware zweimal.
- `F5` speichert manuell. Escape öffnet die Pause. Nach jeder Platzierung wird automatisch gespeichert.

Jede erstmals passende Ware bringt fünf Münzen. Verdienst I/II/III erhöhen das auf sechs/sieben/acht ab der nächsten Lieferung. Alle Waren bleiben sichtbar und beweglich. Nach 18 passenden Waren erscheint „Neue Lieferung“. Im Katalog erhältst du Cursor, Farben, Einrasthilfe und Verdienststufen.

## Spielstände und Einstellungen

Die Demo verwendet `sorting-demo/saves` im Godot-Benutzerdatenverzeichnis von Möwenhappen. Unter Windows liegt dieses normalerweise unter `%APPDATA%/Godot/app_userdata/Möwenhappen/`. Dort liegen drei manuelle Stände, drei Autosaves, Sicherungen und Einstellungen. Die bestehenden Alpha-Stände in `saves` werden nicht überschrieben oder automatisch importiert.

Ein beim Speichern gehaltenes Objekt erscheint beim Laden an seiner letzten bestätigten Position. Rückgängig und Regelwechsel bezahlen keine Ware doppelt. Fehler beim Speichern werden eingeblendet. Musik, Meer und Handgriffe lassen sich getrennt regeln. Vollbild, Auflösung, VSync und weniger Bewegung stehen in den Einstellungen.

## Demo-Updates

Der Demo-Updater berücksichtigt ausschließlich GitHub-Prereleases mit `demo-v…`-Tags und `demo-update.json`. Die normale Alpha nutzt andere Tags, eine andere Installationskennung und getrennte Updateordner. Signatur, Produktkennung, Kanal, Dateigröße und SHA-256 werden vor einer Installation geprüft.

Bei aktivierten Auto-Updates wird im Hintergrund geprüft und heruntergeladen. Beim nächsten Start installiert ein separater Updater das geprüfte Paket. Bei einem Austauschfehler stellt er die vorherigen Dateien wieder her. Die Spielstände liegen außerhalb des Installationsordners. Offline bleibt die Demo spielbar. Unter „Demo-Updates“ kannst du erneut prüfen oder einen Download abbrechen.

## In Visual Studio und Godot bearbeiten

`Moewenhappen.sln` in Visual Studio öffnen. Benötigt werden .NET 8 und Godot 4.7.2 .NET; `tools/Setup.ps1` richtet die portable Engine und Exportvorlagen ein. Die Einstiegsszene startet im Editor und mit dem Exportmerkmal `sorting_demo` die Szene `Scenes/SortingDemo.tscn`. Der normale Windows-Export startet weiterhin die ursprüngliche Restaurant-Szene.

`Data/SortingRules.tres` im Godot-Inspektor enthält Modell, Name, Warengruppe, Rastergröße, Zielposition und Zielrotation je Ware. Maße und Fächer müssen gemeinsam angepasst werden. Die tatsächliche Belegung, Geldvergabe und Speicherung liegen in der unabhängigen C#-Klasse `SortingSession`.

`Scripts/Sorting/SortingBoard.cs` enthält Kamera, Aufnahme, Trefferflächen, Vorschau und Animationen. `SortingIntegration.cs` bindet Menüs, Speicherplätze und Shop an. Shoppreise stehen in `GameConfig.Prices`. Versionsnummer, Updatekanal und Changelog stehen gemeinsam in `Data/demo-version.json`.

## Originalgrafiken

Alle Modelle wurden eigens mit Blender erstellt. `ArtSource/Sorting` enthält bearbeitbare `.blend`-Dateien; `Assets/Sorting` enthält die exportierten `.glb`-Modelle. Ein Tischmodell und 18 Warenmodelle gehören zusammen. Die Godot-Objekte haben eigene Trefferflächen, unabhängig von der Darstellung.

Zum reproduzierbaren Neubauen der Grafiken Blender 4.5.3 LTS starten mit:

```powershell
blender --background --python tools/CreateSortingAssets.py
```

Das Skript erzeugt die Modelle **und überschreibt** `Data/SortingRules.tres` sowie die Prüfdaten. Eigene Ressourcenänderungen zuvor sichern oder direkt die Daten im Skript ändern. Blender ist für den normalen Spielbuild nicht erforderlich. Die Musik und kurzen Materialklänge sind ebenfalls selbst erzeugt.

## Windows-Build

```powershell
./tools/Build-Demo.ps1
```

Ergebnis: `dist/Moewenhappen-Sortierdemo` und zwei ZIPs für Spiel und Quellprojekt. Die GitHub-Action baut bei Demo-Tags dieselben Pakete und signiert das Update-Manifest mit dem vorhandenen Repository-Secret. Private Schlüssel, lokale Werkzeuge, Spielstände und Build-Caches werden nicht veröffentlicht.

## Stand der Prüfung

Die automatisierten Prüfungen decken beide Packregeln, Überlappungen, Drehungen, einmalige Belohnungen, Rückgängig, Speichern/Laden und Kanaltrennung ab. Ein kurzer Godot-Durchlauf prüft alle 18 Waren mit Klick- und Ziehbedienung. Die Demo ist bewusst ein kleiner Ausschnitt, an dem du Grafik, Handgefühl, Schwierigkeit und Klang beurteilen kannst.
