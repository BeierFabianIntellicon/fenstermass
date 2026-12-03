<img src="assets/Fenstermass.png" width="72" alt="Fenstermaß-App-Symbol">

# Fenstermaß

Fenstermaß setzt ein geöffnetes Windows-Fenster auf **1920 × 1080**, **1280 × 720** oder eine frei eingegebene Größe. Auf einem großen Monitor kannst du zum Beispiel zwei Browserfenster mit derselben Website auf unterschiedliche Größen bringen.

**[Installer für Windows 11 x64 herunterladen](https://github.com/BeierFabianIntellicon/fenstermass/releases/download/v2.0.0/Fenstermass-Setup-2.0.0-x64.exe)**

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="assets/fensterauswahl-dunkel.png">
  <img src="assets/fensterauswahl.png" alt="Fenstermaß mit einer Liste von Beispielfenstern, der Vorschau im Format 16 zu 9 und den Feldern für Breite und Höhe.">
</picture>

## Verwenden

1. Installiere Fenstermaß und öffne es über das Startmenü.
2. Wähle das gewünschte Fenster. Die Suche findet sowohl App-Namen als auch Fenstertitel.
3. Wähle **1080p** oder **720p**, oder gib Breite und Höhe in Pixeln ein. Die Vorschau zeigt das Seitenverhältnis. Klicke auf **Größe anwenden**.

Fenstermaß misst die sichtbaren Außenkanten in physischen Pixeln. Bei einem Browser zählen Tabs und Adressleiste dazu. Maximierte und minimierte Fenster werden vor dem Skalieren wiederhergestellt. Wenn eine Anwendung eigene Mindestmaße vorgibt, zeigt Fenstermaß die erreichte Größe an.

**Strg + F** öffnet die Suche. **F5** aktualisiert die Fensterliste. **Esc** leert die aktive Suche oder schließt das Fenster. Die App übernimmt die helle, dunkle oder kontrastreiche Darstellung von Windows.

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
