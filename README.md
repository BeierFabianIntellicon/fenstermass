<img src="assets/Fenstermass.png" width="72" alt="Fenstermaß-App-Symbol">

# Fenstermaß

Fenstermaß setzt ein geöffnetes Windows-Fenster auf **1920 × 1080**, **1280 × 720** oder eine frei eingegebene Größe. Auf einem großen Monitor kannst du zum Beispiel zwei Browserfenster mit derselben Website auf unterschiedliche Größen bringen.

**[Installer für Windows 11 x64 herunterladen](https://github.com/BeierFabianIntellicon/fenstermass/releases/download/v2.1.0/Fenstermass-Setup-2.1.0-x64.exe)**

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="assets/fensterauswahl-dunkel.png">
  <img src="assets/fensterauswahl.png" alt="Fenstermaß mit einer Liste von Beispielfenstern, der Vorschau im Format 16 zu 9 und den Feldern für Breite und Höhe.">
</picture>

## Verwenden

1. Starte Fenstermaß und öffne zum Beispiel ein Chrome-Fenster. Klicke mit der rechten Maustaste auf das Chrome-Symbol in der Taskleiste.
2. Unter **Fenstergröße** wählst du **1080p**, **720p** oder **Eigene Größe …**. Bei einem einzelnen Fenster wirkt eine Vorgabe sofort. Bei einer Gruppe öffnet sich die Auswahl für die zugehörigen Fenster. Für eine eigene Größe gib Breite und Höhe ein und klicke auf **Größe anwenden**.
3. Das **X** blendet die Fensterauswahl aus. Fenstermaß läuft im Infobereich neben der Uhr weiter, gegebenenfalls hinter dem Pfeil **∧**. Ein Klick auf das Symbol öffnet die vollständige Fensterauswahl. Über **Rechtsklick → Beenden** entfernst du die aktiven Menüeinträge und schließt die App.

Fenstermaß misst die sichtbaren Außenkanten in physischen Pixeln. Bei einem Browser zählen Tabs und Adressleiste dazu. Maximierte und minimierte Fenster werden vor dem Skalieren wiederhergestellt. Wenn eine Anwendung eigene Mindestmaße vorgibt, zeigt Fenstermaß die erreichte Größe an.

**Strg + F** öffnet die Suche. **F5** aktualisiert die Fensterliste. **Esc** leert die aktive Suche oder blendet das Fenster aus. Die App übernimmt die helle, dunkle oder kontrastreiche Darstellung von Windows.

## Taskleistenmenü

Fenstermaß ergänzt für laufende Apps mit skalierbaren Fenstern eine Kategorie in der Windows-Sprungliste. Es erkennt neue Fenster sowie von Apps neu geschriebene Listen im Abstand von zwei Sekunden. Ein bereits geöffnetes Menü zeigt den neuen Stand beim nächsten Rechtsklick. Bei Chrome bleiben etwa „Neues Fenster“ und „Neues Inkognitofenster“ verfügbar.

Die Integration verwendet das [Windows-Sprunglistenformat](https://github.com/libyal/dtformats/blob/main/documentation/Jump%20lists%20format.asciidoc) und benötigt einen lokalen Profilordner mit Unterstützung für transaktionale NTFS-Dateizugriffe. Unbekannte Dateiformate werden übersprungen. Die Fensterauswahl im Infobereich funktioniert auch dann.

## Installation

Das Setup installiert die eigenständige App für das aktuelle Benutzerkonto und legt einen Eintrag im Startmenü an. Zum Entfernen öffne in den Windows-Einstellungen **Apps → Installierte Apps → Fenstermaß → Deinstallieren**.

## Selbst bauen

Das Buildskript verwendet PowerShell und den .NET-Framework-Compiler von Windows 11 x64.

```powershell
.\Build.ps1
```

Die Anwendung liegt anschließend unter `dist\Fenstermass.exe`. Für den Installer verwende [Inno Setup 6](https://jrsoftware.org/isinfo.php).

```powershell
.\Build.ps1 -Installer
```

Die WPF-Oberfläche und die Fenstersteuerung liegen in `src`. Die Icon-Quelle liegt in `assets\Icon.xaml`, das Setup in `installer\Fenstermass.iss`.
