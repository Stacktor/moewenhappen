# Möwenhappen — Die Küstenschublade

**Neu: eigenständige 3D-Sortierdemo.** 18 Original-Blender-Miniaturen in zwei Packvarianten, ohne Uhr, mit Münzen, Cursor-Shop und eigenen Speicherplätzen. [Anleitung zur Demo](docs/SORTIERDEMO.md) · [Blender/ChatGPT Work einrichten](docs/BLENDER-WORK.md).

Das Godot-Projekt startet im Editor die Sortierdemo. `tools/Build-Demo.ps1` erzeugt das separate Windows-ZIP. GitHub-Demoreleases verwenden `demo-v…` und einen eigenen signierten Updatekanal. Die vorhandenen Alpha-Releases bleiben erhalten.

## Frühere Alpha 0.2

## Spielen

Das Windows-ZIP vollständig in einen beschreibbaren Ordner entpacken, danach **Moewenhappen.exe** starten. Die .NET-Laufzeit liegt dem Spiel bei. Alpha 0.1 muss nicht gelöscht werden; die erste Installation von 0.2 erfolgt manuell.

Wähle einen von drei Spielplätzen und gib deinem Laden einen Namen. Alle Modi teilen Münzen, Rezepte und Verbesserungen dieses Spielplatzes. Eine begonnene Serviceschicht bleibt beim Moduswechsel erhalten. Der Service führt zuerst durch drei einzelne Bestellungen.

- **Entspannter Service:** Gast anklicken, Rezept lesen, Belag auf den Grill ziehen, wenden, Zutaten in der angegebenen Reihenfolge stapeln, Sauce verteilen und den Deckel aufsetzen. Das fertige Tablett zum richtigen Gast ziehen. Später kommen Pommes, Getränke und Salate hinzu. Zutaten bezahlen sich erst mit der fertigen Bestellung.
- **Klassischer Service:** Die Gäste werden nach dem Tutorial ungeduldig. Gute Qualität und kurze Wartezeit verbessern das Trinkgeld und die Tagesbewertung. Gehen Gäste, entstehen keine Schulden.
- **Cozy-Arbeit:** Kartons öffnen, sortieren und die angegebenen Handgriffe erledigen. Die Abteilungen öffnen sich nach und nach. Es gibt kein Zeitlimit. Angefangene Aufgaben bleiben beim Wechsel erhalten.

Du kannst gedrückt ziehen oder kurz klicken, die Maus bewegen und erneut klicken. Rechtsklick oder Escape legt das gehaltene Objekt zurück. Handgriffe auf Geräten benötigen je nach Hinweis Halten, Ziehen oder Reiben. Unterbrochene Handgriffe werden gespeichert. Wenn eine Komponente misslingt, lässt sie sich neu beginnen.

**F5** speichert manuell. Pause, Katalog, Bücher und Fokusverlust pausieren das Spiel. Nach Änderungen wird automatisch gespeichert; der manuelle Speicherstand bleibt separat. Im Spielstände-Menü kannst du gezielt den manuellen Stand laden. Schließe das Spiel regulär, damit der letzte Fortschritt geschrieben wird.

## Entwicklung und Inhalte

Sechs Burgerrezepte öffnen sich auf Ladenlevel 1–6. Ab Level 2 gibt es drei Pommesgrößen, ab Level 3 alle drei Getränke und Salate. Acht Stammgäste kommen abwechselnd. Serviceschichten wachsen von sechs auf zwölf Bestellungen, höchstens drei sind gleichzeitig aktiv. Im Katalog gibt es Cursor, Farben, drei Verdienststufen, zwei Werkzeug- und Geduldsstufen, Dekoration sowie drei Ausbaustufen pro Abteilung. Tagesaufgaben stehen nach einer Cozy-Schicht bereit.

## Spielstände und Updates

Die Daten liegen unter `%APPDATA%/Godot/app_userdata/Möwenhappen/saves/`. Je Spielplatz existieren `slot-N.json` und `slot-N.auto.json` sowie `.bak`-Sicherungen. Alpha-0.1-Daten aus `save.json` werden beim ersten Start übernommen; die Originaldatei bleibt erhalten. Beschädigte Dateien werden nicht gelöscht. Eine lesbare Sicherung wird bevorzugt und das Problem angezeigt.

Der Updater nutzt den öffentlichen Alpha-Release-Kanal von Stacktor/moewenhappen. Er akzeptiert nur signierte Manifeste und passende SHA-256-Prüfsummen. Das Paket wird im Benutzerdatenordner vorbereitet. Beim nächsten Start wartet ein separater Updater auf das Ende des Spiels, sichert die ersetzten Dateien und installiert das neue Paket. Bei einem Installationsfehler werden bereits ersetzte Dateien zurückgesetzt. Updates brauchen Schreibrechte im Spielordner. Offline kannst du normal spielen. Automatische Prüfung lässt sich in den Einstellungen ausschalten.

## Mit Visual Studio und Godot bearbeiten

1. .NET SDK 8 und Visual Studio mit **.NET-Desktopentwicklung** installieren.
2. Im Projektordner `pwsh -File tools/Setup.ps1 -ExportTemplates` ausführen. Godot .NET 4.7.2 wird ausschließlich unter `.tools` eingerichtet.
3. `Moewenhappen.sln` in Visual Studio öffnen. F5 startet über das erzeugte Startprofil Godot.
4. `project.godot` im Godot-.NET-Editor öffnen, um Szenen und Ressourcen zu bearbeiten.

Die Wirtschaft und Sortierlogik liegen in `Scripts/Core/GameSession.cs`, Service und Bestellungen in `ServiceSession.cs`, die Speicherlogik in `SaveStore.cs` und `SaveSlots.cs`. Darstellung und Eingabe stehen in `Scripts/Alpha2/RestaurantGame.cs`; `FoodActor`, `GuestActor` und `WorkSurface` sind eigene Szenen. Ihre exportierten Eigenschaften sind im Inspector sichtbar. Der große Hintergrund ist `Assets/coastal-diner.png`.

`Data/Rules.tres` enthält Stationsnamen, Sortierziele und Grundwerte. `Data/service.json` beschreibt Rezepte, Freischaltlevel und Gäste. `Data/version.json` speist den Changelog und Release-Text. Die Instrumente und der vollständige originale 120-Sekunden-Track lassen sich mit `tools/ComposeMusic.py` reproduzieren (Python + NumPy). Beide WAV-Dateien sind im Godot-Import auf Endlosschleife eingestellt. Blender ist nicht erforderlich.

`pwsh -File tools/Build.ps1 -Export` baut, prüft und exportiert das Spiel. `tools/Package.ps1` erzeugt Spiel- und Quellprojekt-ZIP. GitHub Actions führt denselben Build bei Änderungen aus. Ein Tag passend zur Versionsdatei veröffentlicht ein Alpha-Release. Der private Update-Schlüssel liegt im Repository-Secret `UPDATE_SIGNING_KEY`; lokal liegt die ursprüngliche Datei ausschließlich unter `.tools/update-signing.pem`. Diesen Schlüssel sicher sichern und niemals einchecken. Der passende öffentliche Schlüssel steht in `UpdateTrust.cs`.

## Originaldateien

Die vorhandenen Alpha-0.1-ZIPs bleiben im lokalen `dist`-Ordner erhalten. Der neue Export liegt separat unter `dist/Moewenhappen-0.2`.
