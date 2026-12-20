# AdvActionMenu und MenuCSSLoader

Plan, wie AdvActionMenu Themes aus kafeijaos [MenuCSSLoader](https://github.com/kafeijao/Kafe_CVR_Mods/tree/master/MenuCSSLoader) übernehmen kann. Stand: 10.12.2026. Schritte 1 und 2 sind in 0.3.1-beta.3 umgesetzt (Ordner `ActionMenu`, F5, Schalter „MenuCSSLoader theme“, Segmentfarben über Klassen und `--cvr-*`-Variablen). Abweichung vom Plan: Kein Cache-Zusatz `?t=` an den Pfaden, F5 schickt die Liste erst, wenn das Menü offen ist

## Wie MenuCSSLoader arbeitet

- Themes liegen in `ChilloutVR\UserData\MenuCSSLoader\<Theme>\`, darin je ein Ordner `MainMenu`, `QuickMenu` und `Keyboard` mit beliebig vielen `.css`-Dateien
- Das aktive Theme steht in den MelonPreferences: Kategorie `MenuCSSLoader`, Eintrag `CurrentTheme` (Standard `Default`). Ausgewählt wird es im UILib-Misc-Menü
- Die Mod patcht nur drei Views: `ViewManager` (Hauptmenü), `CVR_MenuManager` (Quickmenü) und `KeyboardManager`. In jede spielt sie per `ExecuteScript` ein kleines Skript ein, das auf zwei Events hört:
  - `MenuCSSLoaderLoadCSSFile(pfad)` hängt ein `<link rel="stylesheet" href="pfad">` an den `<head>`
  - `MenuCSSLoaderLoadCSSText(text)` hängt ein `<style>` mit dem Text an
- Die Dateipfade sind absolute Windows-Pfade. Dadurch beziehen sich `url(...)` in der CSS-Datei auf den Theme-Ordner, Bilder im Theme funktionieren also
- `F5` lädt die Menüs neu, `Shift + F5` liest die Dateiliste neu ein (nur nötig, wenn Dateien dazukommen oder wegfallen oder das Theme wechselt)
- Eine Schnittstelle für andere Mods oder andere Views gibt es nicht. Unsere View (`coui://UIResources/AdvActionMenu`) erreicht die Mod also nicht von selbst

## Ziel

- Ein Theme kann einen eigenen Ordner `ActionMenu` mitbringen: `UserData\MenuCSSLoader\<Theme>\ActionMenu\*.css`
- AdvActionMenu lädt diese Dateien in seine View, wenn MenuCSSLoader installiert ist
- Ohne MenuCSSLoader läuft AdvActionMenu genauso wie jetzt. Keine harte Abhängigkeit, keine Referenz auf die DLL

## Umsetzung in AdvActionMenu

### 1. MenuCSSLoader erkennen, ohne ihn zu referenzieren

- Über `MelonPreferences.GetEntry<string>("MenuCSSLoader", "CurrentTheme")`. Gibt es den Eintrag nicht, ist die Mod nicht installiert und wir machen nichts
- Erst prüfen, wenn unsere View `ActionMenuReady` meldet, nicht schon in `OnInitializeMelon`. Je nach Ladereihenfolge gibt es die Kategorie dort noch nicht
- Auf `OnEntryValueChanged` des Eintrags hören. Wechselt jemand das Theme, laden wir neu

### 2. Dateien finden

- Ordner: `UserData\MenuCSSLoader\<CurrentTheme>\ActionMenu\`
- Den Ordner **nicht** selbst anlegen. Der gehört MenuCSSLoader bzw. dem Theme, wir lesen nur
- Alle `*.css` alphabetisch sortiert, damit die Reihenfolge immer gleich ist

### 3. In unsere View einspielen

- In `index.js` ein eigenes Event, z. B. `ThemeCss(liste)`, mit einer JSON-Liste der Pfade
- Das Skript entfernt erst alle vorher eingefügten Theme-Links (z. B. erkennbar an `data-theme="1"`) und hängt dann für jeden Pfad ein `<link>` ans Ende von `<head>`
- Ans Pfadende ein `?t=<Zeitstempel>` hängen, sonst nimmt Cohtml beim Neuladen eventuell die alte Datei aus dem Cache
- Reihenfolge im `<head>` danach: `index.css`, `custom.css` (dakys alter Platzhalter, wird nicht mitgeliefert), dann die Theme-Dateien. Das Theme gewinnt damit bei gleicher Spezifität
- Nach jedem Neuaufbau der View (SoftReload, `ActionMenuReady`) erneut schicken

### 4. Neu laden

- Wie bei MenuCSSLoader: `F5` schickt die Liste neu, `Shift + F5` liest den Ordner neu ein. So müssen Theme-Ersteller nichts Neues lernen
- Optional zusätzlich ein FileSystemWatcher auf den Ordner, dann reicht Speichern

### 5. Einstellung

- Neuer Schalter in unseren Einstellungen: „Use MenuCSSLoader theme“ (Standard an). Damit kann man ein Theme abschalten, das das Rad unbrauchbar macht

## Was wir vorher im Menü ändern sollten

Damit Themes wirklich etwas ändern können:

- **Segmentfarben kommen per JavaScript.** `paint_segment` und die Ziffernblock-Logik setzen `style.backgroundColor` direkt aus `base_rgb` und `accent_rgb`. Inline-Styles schlagen jedes Theme, außer es nutzt `!important`. Besser: Zustände als Klassen setzen (z. B. `.seg`, `.seg.hover`, `.seg.active`) und die Farben in `index.css` über `var(--hex-base)`, `var(--hex-hover)` und `var(--accent)` vergeben
- **Die CVR-Farben überschreiben Variablen inline.** `set_ui_colors` setzt `--accent`, `--hex-base` und `--hex-hover` per `style.setProperty` auf `<html>`. Damit verliert ein `:root { --accent: ... }` im Theme. Lösung: die CVR-Farben in eigene Variablen schreiben (`--cvr-accent`, `--cvr-base`) und in `index.css` `--accent: var(--cvr-accent)` usw. setzen. Ein Theme überschreibt dann einfach `--accent`
- **Stabile Namen festlegen.** Alles, was Themes ansprechen dürfen, in der README auflisten und danach nicht mehr umbenennen. Kandidaten aus `index.css`: `#actionmenu`, `#stage`, `#hud-info`, `#widget-numpad`, `#widget-radial`, `#widget-j2d`, `.item`, `.icon`, `.label`, `.inside`, `.joystick`, sowie die Variablen `--accent`, `--accent-soft`, `--hex-base`, `--hex-hover`, `--hex-center`
- **Animationen.** Die Klassen `seg-pop`, `seg-fade`, `label-pop` usw. werden per JS gesetzt. Themes können die Keyframes überschreiben, sollten aber die Klassennamen nicht brauchen, um das Menü zu bedienen

## Grenzen

- Cohtml/Gameface kann nur einen Teil von CSS. Was im Haupt- oder Quickmenü nicht geht, geht bei uns auch nicht
- Ein Theme kann das Rad unbedienbar machen (z. B. `display: none` auf `.item`). Dafür ist der Schalter aus Punkt 5 da
- Ist MenuCSSLoader nicht installiert, sieht man von alldem nichts. Wer ohne MenuCSSLoader stylen will, bräuchte einen eigenen Ordner (siehe Alternative)

## Alternativen

- **Pull Request bei kafeijao:** MenuCSSLoader bekommt eine kleine API, mit der andere Mods ihre View anmelden (z. B. `RegisterView("ActionMenu", cohtmlView)`). Dann bräuchten wir nur eine Zeile, und andere Mods mit eigener View hätten auch etwas davon. Hängt aber davon ab, ob kafeijao das annimmt
- **Eigener Ordner zusätzlich:** `UserData\AdvActionMenu\Theme\*.css`, der auch ohne MenuCSSLoader geladen wird. Gleicher Code, nur ein zweiter Pfad

## Doku für Theme-Ersteller (kommt später auf Englisch in die README)

- Ordner `ActionMenu` neben `MainMenu`, `QuickMenu` und `Keyboard` im Theme anlegen
- Farben über die Variablen ändern, Formen und Schrift über die gelisteten Klassen
- Zum Testen Datei speichern und `F5` drücken
- Mit `Debug mode` in AdvActionMenu sieht man die Bereiche des Rads

## Reihenfolge

1. Menü vorbereiten: Segmentfarben auf Klassen umstellen, CVR-Farben in eigene Variablen (sieht danach genauso aus wie vorher)
2. MenuCSSLoader-Anbindung mit `ActionMenu`-Ordner, `F5`/`Shift + F5` und Schalter
3. README-Abschnitt auf Englisch mit den stabilen Klassen und Variablen und einem Beispiel-Theme
4. Optional: PR bei kafeijao oder eigener Theme-Ordner
