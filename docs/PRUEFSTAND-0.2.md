# Prüfstand der Alpha 0.2

Die Engine und das C#-Projekt lassen sich kompilieren. Vor dem abschließenden Export bestanden 834 automatisierte Logikprüfungen für die acht Cozy-Bereiche, Servicebestellungen, Auszahlungen, Speicherstände, Migration sowie signierte Updatepakete und Rollback.

Der grafische Durchlauf wurde auf Wunsch des Auftraggebers vor der Veröffentlichung beendet. Ein kompletter End-to-End-Spieltest, das Hörprüfen der Musikschleife und ein vollständiger Update-Durchlauf zwischen zwei veröffentlichten Spielversionen sind damit **nicht abgenommen**. Der Auftraggeber prüft die exportierte Alpha selbst. Die Zahl der Logikprüfungen ist keine Zusage, dass sämtliche sichtbaren Interaktionen fehlerfrei sind.

Für spätere eigene Durchläufe: `dotnet run --project Tests/Moewenhappen.Tests.csproj`. Der optionale Godot-Parameter `-- --verify02` startet einen separaten grafischen Testlauf mit einem eigenen QA-Spielstand. Er ist kein Bestandteil des normalen Spielstarts.
