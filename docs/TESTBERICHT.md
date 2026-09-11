# Alpha 0.1 · Prüfbericht

Abschließendes Ergebnis: **121 Regelprüfungen bestanden**, **22 Prüfungen im Godot-Grafikdurchlauf bestanden**, **21 Prüfungen der exportierten Windows-EXE im Headless-Modus bestanden**. Der Build mit .NET SDK 8.0.424 meldete keine Warnungen und keine Fehler. Verwendete Engine: Godot 4.7.2 .NET.

## Automatisierte Spiellogik

Der ausführbare Test `Tests/Moewenhappen.Tests.csproj` prüft ohne zusätzliche Testpakete:

- Geschlossene Kartons, falsche Zielzuordnung und einmalige Auszahlung.
- Zusatzaktionen, Teilfortschritt und ein gleichzeitig eingesetztes Objekt je Ziel.
- Start, Pause und Ablauf der Bonus-Uhr; Auszahlung nach Ablauf ohne Bonus.
- Stationsfreischaltung und alle sechs Erfolge.
- Kaufvoraussetzungen, fehlendes Guthaben, wiederholte Käufe und maximale Ausbauten.
- Übernahme von Verbesserungen erst in der nächsten Schicht.
- Cursorbesitz, Ausrüstung und freie Farbe.
- Speicherung, Wiederherstellung einer Teilaktion und Wiederherstellung aus einer Sicherung.

## Godot mit Grafikfenster

Ein automatisierter Eingabedurchlauf prüft einen echten Godot-Mausevent für das Öffnen eines Kartons, beide Aufnahmevarianten, ungültige Ablagen, Escape, Fokusverlust, Shop-Pause, Auffächern, den gehaltenen Füllhebel, Fortschritt und Farbwahl. Er durchläuft alle drei Abteilungen und erzeugt Ansichten der Stationen, des Abschlussfensters, der drei Shopseiten, der Farbauswahl, der Erfolge und der Pause.

Die Ansichten wurden bei 1920 × 1080 und für die ausgebaute Lageransicht zusätzlich bei 1280 × 720 visuell geprüft. Dies ist eine automatisierte Eingabeprüfung mit anschließender Sichtprüfung der Screenshots; kein umfangreicher menschlicher Langzeit-Spieltest.

Die exportierte EXE wurde separat aus ihrem eigenen Ausgabeordner gestartet und absolvierte denselben Durchlauf ohne Editor. Grafik und physisches Gedrückthalten wurden im Grafikdurchlauf geprüft; im Headless-Exporttest wird der Füllfortschritt direkt simuliert.

## Reproduzieren

Die Befehle stehen in der README. Der Integrationstest verwendet `qa/save.json` und lässt einen vorhandenen normalen Spielstand unberührt. Ausgaben mit `PASS` beziehungsweise `INTEGRATION PASS` sowie Exitcode 0 zeigen Erfolg an. Eine fehlgeschlagene Behauptung führt zu Exitcode 1.
