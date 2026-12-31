# Fragen und Antworten

### Windows warnt beim ersten Start. Ist das normal?

Ja. Die Datei ist nicht signiert, deshalb kennt Windows sie nicht. Lade sie nur von der [Projektseite](https://github.com/Delido/leistenhelden/releases/latest). Neben jeder Datei zeigt GitHub dort ihre SHA-256-Prüfsumme zum Vergleichen. Wer mag, baut das Spiel aus dem Quelltext selbst.

### Wie funktionieren Updates?

Beim Start und alle zwölf Stunden fragt das Spiel bei GitHub nach einer neuen Version. Gibt es eine, steht das auf der Leiste und unter **Optionen**. Erst ein Klick auf **Installieren** lädt sie. Vor dem Tausch prüft das Spiel die Prüfsumme, startet die neue Version zur Probe und sichert den Spielstand. In den Optionen lässt sich die Suche abschalten.

### Meine Gruppe hat mit vollem Leben verloren. Warum?

Die Zeit war um. Ein Kampf darf 75 Sekunden dauern, mit Boss 90. Mehr Angriff hilft: bessere Waffen, Training, Skillpunkte. In Dungeons hilft auch eine niedrigere Stufe.

### Wo liegt mein Spielstand?

In `%APPDATA%\Leistenhelden`. `save.json` ist der Spielstand, `save.json.bak` die letzte Kopie. Dateien mit `vor-update-` und `vor-neuanfang-` sind Sicherungen.

### Wie nehme ich den Spielstand auf einen anderen PC mit?

Spiel auf beiden PCs beenden, dann `save.json` in denselben Ordner auf dem neuen PC kopieren.

### Ich will von vorn anfangen.

**Optionen → Neu anfangen.** Der alte Stand wird gesichert, und du kannst ihn an derselben Stelle zurückholen.

### Das Spiel ist verschwunden!

Bei Vollbildprogrammen blendet es sich aus und läuft weiter. Sonst: Rechtsklick auf das Symbol im Infobereich und **Spiel anzeigen** anhaken.

### Welche Daten verlassen meinen PC?

Nur die Updatesuche geht ins Internet, und zwar zu GitHub. Übertragen wird die Versionsnummer, und wie bei jedem Aufruf sieht GitHub deine IP-Adresse. Auslastung und Abwesenheit für den System-Puls liest das Spiel nur auf deinem PC.

### Wie werde ich es wieder los?

**Optionen → Mit Windows starten → Aus**, Spiel beenden, dann die exe und den Ordner `%APPDATA%\Leistenhelden` löschen.
