<a href="https://vrgamingworld.de/?utm_source=github&utm_medium=referral&utm_content=how-they-built-the-pyramids-vr-mod">
  <img src="assets/banner.jpg" alt="How They Built the Pyramids VR Mod by VRgamingworld, mit dem Maskottchen T3nT4ra" width="100%">
</a>

# How They Built the Pyramids VR Mod by VRgamingworld

Spiele [How They Built the Pyramids](https://store.steampowered.com/app/5458210/) komplett in VR. Kostenlose, inoffizielle Fan-Mod.

**Von Marcus Jegszent, [VRgamingworld](https://vrgamingworld.de/?utm_source=github&utm_medium=referral&utm_content=how-they-built-the-pyramids-vr-mod)**, meinem Blog für VR-Mods, Anleitungen und Tests.

**[Ausführliche Anleitung mit Bildern im Blog](https://vrgamingworld.de/how-they-built-the-pyramids-vr-mod/?utm_source=github&utm_medium=referral&utm_content=how-they-built-the-pyramids-vr-mod)** · **[Video auf YouTube](https://youtu.be/phyS_ypzbGg)**

*English version below.*

![Hauptmenü von How They Built the Pyramids in VR mit T3nT4ra, dem Maskottchen von VRgamingworld](assets/menu-vr.jpg)

## Was die Mod kann

- Echtes 3D-Bild mit Kopfbewegung
- Zielen, Greifen und Bauen mit der rechten Hand
- Hände folgen den Controllern, Schale und Ziegel hängen an der Hand
- Menüs per Laserpointer
- T3nT4ra, das Maskottchen von VRgamingworld, begrüßt dich im Hauptmenü (abschaltbar: `Mascot = false`)
- Laufen mit dem Stick, Drehen in Schritten oder weich

## Neu in Version 0.2.4

- Klicks im Bauplanmenü und in anderen Menüs kommen zuverlässiger an, auch wenn die Hand beim Drücken etwas wackelt
- Im Bauplanmenü ist die ganze Karte anklickbar, nicht nur der gelbe Knopf
- B mit dem Hammer: kurz drücken legt den gewählten Bauplan weg, gedrückt halten reißt das anvisierte Bauteil ab
- Ein Hinweis an der Hand zeigt, was B gerade bewirkt, oder warum ein Bauteil nicht weg kann
- Die Hammerleiste zeigt jetzt überall Controller-Symbole statt der Tastaturtasten Q, R und E

Danke an silentbob6668 für das Feedback auf YouTube.

## Was du brauchst

- Das Spiel auf Steam (getestet mit Version 0.44.0) und einen Windows-PC
- Ein PC-VR-Headset mit OpenXR. Getestet: Meta Quest 3 mit Virtual Desktop (VDXR). Andere Headsets und SteamVR sind noch nicht getestet.

## Installation

1. ZIP unter **Releases** herunterladen und entpacken
2. Spiel beenden
3. `Installieren.cmd` doppelklicken. Der Installer findet das Spiel, lädt Unitys OpenXR-Dateien (rund 40 MB) direkt bei Unity und richtet alles ein.
4. Headset mit dem PC verbinden, erst danach das Spiel über Steam starten

Windows kann vor der Datei warnen, weil sie nicht signiert ist. Entfernen: `Deinstallieren.cmd`.

## Steuerung

| Taste | Funktion |
|---|---|
| Linker Stick | Laufen |
| Rechter Stick links/rechts | Drehen |
| Rechter Stick eindrücken | Nächstes Werkzeug (Hände, Schale, Hammer) |
| Rechter Trigger oder Griff | Greifen, schöpfen, gießen, setzen |
| Linker Trigger | Pusten (mit dem Kopf zielen), mit Hammer: Baupläne |
| A / B | Springen / Ablegen, im Menü zurück |
| B gedrückt halten | Bauteil abreißen, auf das du aus der Nähe zeigst. Die Startformen gibt das Spiel erst ab 1.000 Ziegeln frei. |
| B kurz (mit Hammer) | Bauplan weglegen, danach den Hammer |
| X / Y | Benutzen, mit Hammer gehalten: versetzen / Hammer |
| Rechter Griff mit Hammer | Bauteil drehen |
| Linker Griff | Werfen |
| Menütaste links | Pause |
| F7 / F8 / F9 | Zielen Hand oder Kopf / Blick ausrichten / Farbeffekte |

Einstellungen: `BepInEx/config/de.vrgamingworld.pyramidvr.cfg` im Spielordner.

## Gut zu wissen

- **Koop ist noch nicht getestet.** Sichere vorher deine Spielstände: `%USERPROFILE%\AppData\LocalLow\PattezGames\How They Built the Pyramids\Saves`
- Nach einem Spiel-Update kann die Mod streiken, bis es eine neue Version gibt.
- „Einzelspieler“ startet die Welt, die im Hauptmenü angezeigt wird.
- Hohe Ziegelstapel verdecken noch etwas die Sicht.
- Fehler melden: Issue öffnen und `BepInEx/LogOutput.log` anhängen.

## English

[Illustrated guide (German)](https://vrgamingworld.de/how-they-built-the-pyramids-vr-mod/?utm_source=github&utm_medium=referral&utm_content=how-they-built-the-pyramids-vr-mod) · [Video (German, English subtitles)](https://youtu.be/phyS_ypzbGg)

Play How They Built the Pyramids fully in VR: head tracking, hand aiming, hands on your controllers, laser pointer menus. Free, unofficial fan mod by Marcus Jegszent, VRgamingworld.

1. Download and unzip the release, close the game
2. Run `Installieren.cmd` (install). It finds the game and downloads Unity's OpenXR files (about 40 MB) straight from Unity.
3. Connect your headset first, then start the game from Steam

Tested only with Meta Quest 3 via Virtual Desktop (VDXR) and game version 0.44.0. Co-op is untested, so back up your saves. Uninstall with `Deinstallieren.cmd`. The code is MIT licensed. The VRgamingworld name and logo and the mascot T3nT4ra are not, all rights reserved.

New in 0.2.4: menu clicks register more reliably, even if your hand shakes a little, the whole blueprint card is clickable, a short press of B puts the blueprint away, holding B demolishes the part you point at from close up, and the hammer bar shows controller icons instead of Q, R and E.

Controls: left stick move, right stick turn, right stick click next tool, right trigger or grip grab/scoop/pour/place, left trigger blow, A jump, B drop, X use, Y hammer. With the hammer: left trigger blueprints, right grip rotate, hold B demolish, tap B put the blueprint away. Also: left menu button pause.

## Mehr von VRgamingworld

Anleitungen, wie du flache PC-Spiele in VR spielst:

- [GTA 5 in VR](https://github.com/marcusjegszent/gta-5-vr-anleitung)
- [Titanfall 2 in VR](https://github.com/marcusjegszent/titanfall-2-vr-anleitung)
- [Portal 2 in VR](https://github.com/marcusjegszent/portal-2-vr-anleitung)
- [Diablo 2 Resurrected in VR](https://github.com/marcusjegszent/diablo-2-resurrected-vr-anleitung)
- [Cyberpunk 2077 in VR](https://github.com/marcusjegszent/cyberpunk-2077-vr-anleitung)

Alles Weitere auf [vrgamingworld.de](https://vrgamingworld.de/?utm_source=github&utm_medium=referral&utm_content=how-they-built-the-pyramids-vr-mod).

## Credits und Lizenzen

Eine Mod von Marcus Jegszent (VRgamingworld). Der Code entstand gemeinsam mit Claude (Anthropic), getestet hat Marcus im Headset. Eigener Code: MIT-Lizenz. Name und Logo von VRgamingworld und das Maskottchen T3nT4ra gehören nicht dazu, alle Rechte daran bleiben bei Marcus Jegszent. Der OpenXR-Start folgt dem Vorgehen von [gwyf-vr](https://github.com/DrDraxi/gwyf-vr) und [PeakXR](https://github.com/ThePhaseless/PeakXR) (beide MIT). Enthält [BepInEx](https://github.com/BepInEx/BepInEx) und aus Unitys Quellcode gebaute XR-Bibliotheken (Unity Companion License). Die Lizenztexte liegen im Paket.

Nicht verbunden mit Pattez Games oder Unity. Es sind keine Spieldateien enthalten.
