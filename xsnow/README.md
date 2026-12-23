# xsnow

A reimplementation of the X11 classic *xsnow* by Rick Jansen. Snow falls on your desktop and
settles on the ground, on trees and on top of your windows. Move a window and some of its
snow falls off; close or minimize it and all of it drops. Now and then the wind picks up, or
Santa flies past.

## Run

Double-click `bin\xsnow.exe`, or start it with options:

    bin\xsnow -snowflakes 400 -windtimer 60

| Option | Meaning | Default |
|---|---|---|
| `-snowflakes n` | flakes in the air per screen | 150 |
| `-snowspeedfactor n` | speed of the snow in percent | 100 |
| `-sc color` | snow colour, name or `#rrggbb` (quote the `#` form in PowerShell) | `#fffafa` |
| `-size x` | scale of everything | 1.0 |
| `-nowind` | no gusts of wind | |
| `-windtimer n` | seconds between gusts, roughly | 30 |
| `-wsnowdepth n` | greatest depth of the snow on windows, 0 for none | 30 |
| `-ssnowdepth n` | greatest depth of the snow on the ground, 0 for none | 50 |
| `-nokeepsnow` | snow does not settle anywhere | |
| `-trees n` | trees per screen | 6 |
| `-notrees` | no trees | |
| `-nosanta` | no Santa | |
| `-norudolph` | Santa without Rudolph | |
| `-infront` | draw in front of the desktop icons, not [behind them](../README.md#behind-the-desktop-icons) | |
| `-delay min` | minutes to wait before it starts to snow | 0 |
| `-log file` | log once a second which windows it sees | off |
| `-exit` | stop the running xsnow | |

The tray menu can pause the snow, change how heavily it falls, switch wind, trees and Santa
on or off, and clear the snow that has settled.

Starting at sign-in, stopping and building work the same for all the toys and are described
in the [main README](../README.md).

## How it compares with the original

Same: it snows behind your windows; snow settles on windows, trees and the ground; wind,
trees, Santa and Rudolph; the names of most options.

Different: the artwork is new; `-snowflakes` is the number of flakes per screen, where newer
versions of the original count flakes per second; and the extras of newer versions, such as
birds, stars, the moon and aurora, are not included.

## Known limits

- With a maximized window on every screen there is nothing to see. xsnow then stops drawing.
- Snow on a window shows only where there is desktop behind it, not in front of another window.
- Before Windows 11 24H2 or with `-infront`, trees and lying snow can cover desktop icons. The
  icons still work, and `-notrees` and `-ssnowdepth 0` leave them uncovered.
- White snow is hard to see on a light wallpaper. `-sc` changes its colour.

## Licence

Copyright (c) 2026 Carsten Friedrich. Unlike the other toys, xsnow is under the
[GNU General Public License](LICENSE), version 3 or later, like today's original. The shared
code in `common` that it uses is under the MIT License.
