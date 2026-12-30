# xsnow

A reimplementation of the X11 classic *xsnow* by Rick Jansen. Snow falls on your desktop and
settles on the ground, on trees, on your desktop icons and on top of your windows. Jerk a window and some of its
snow breaks off and tumbles down in front of it; close or minimize it and all of it drops. Now and then the wind picks up, or
Santa flies past, across all your screens. Move the mouse quickly and it stirs up the snow around it.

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
| `-nostir` | the mouse pointer does not stir the snow | |
| `-windtimer n` | seconds between gusts, roughly | 30 |
| `-wsnowdepth n` | greatest depth of the snow on windows, 0 for none | 30 |
| `-ssnowdepth n` | greatest depth of the snow on the ground, 0 for none | 50 |
| `-noiconsnow` | no snow on the desktop icons | |
| `-fallbehind` | snow that comes off a window falls behind the windows, not in front | |
| `-nokeepsnow` | snow does not settle anywhere | |
| `-trees n` | trees per screen | 6 |
| `-notrees` | no trees | |
| `-nosanta` | no Santa | |
| `-norudolph` | Santa without Rudolph | |
| `-infront` | draw in front of the desktop icons, not [behind them](../README.md#behind-the-desktop-icons) | |
| `-delay min` | minutes to wait before it starts to snow | 0 |
| `-log file` | log once a second which windows it sees | off |
| `-exit` | stop the running xsnow | |

The tray menu can pause the snow, change how heavily it falls, and clear the snow that has settled.
"Settings..." opens a window with the exact number of flakes, their speed, size and colour, the trees, Santa, the wind,
the snow on icons and the effect of the mouse. What you change there is in force at once. With another size or
colour the snow starts afresh.

Starting at sign-in, stopping and building work the same for all the toys and are described
in the [main README](../README.md).

## Snow on windows

The snow is slow to follow its window. Move the window gently and nearly all of it stays on, but
a sudden start leaves some of it behind, a sudden stop throws it forward, and pulling the
window down leaves it in the air. It comes off in clumps, which crumble on the way down, burst
where they land, and add to the snow on lower windows and on the ground.

Clumps fall in front of the windows. For that, xsnow puts a transparent layer above everything
while they fall. Clicks go through it. It stays away from a screen that a game, a video or a
presentation has to itself. To have no snow in front of your windows, untick "Snow falls in front
of windows" in the settings.

When you point at a preview in the taskbar, Windows hides all other windows for a moment. Their
snow then hides too, and so does that of the previewed window. xsnow recognizes this by a signal
that Microsoft does not document. If a Windows version does not send it, the snow just stays visible.

## Snow on the taskbar

The snow on the ground lies on top of the taskbar. If the taskbar hides itself, the snow goes up
and down with it.

## Snow on desktop icons

Each icon gets a small cap of snow. When you move the icon, half of the snow stays on and the rest
drops. When you delete it, or move it to another screen, all of it drops. xsnow asks Explorer every
two seconds where the icons are, and more often while you use the desktop. It does not know their shapes, so on a narrow
picture the cap can stick out at the sides. Icons in the top row have room for only a thin one.
To have none, untick "Snow on desktop icons" in the settings.

## How it compares with the original

Same: it snows behind your windows; snow settles on windows, trees and the ground; wind,
trees, Santa and Rudolph; the names of most options.

Different: the artwork is new; `-snowflakes` is the number of flakes per screen, where newer
versions of the original count flakes per second; and the extras of newer versions, such as
birds, stars, the moon and aurora, are not included. The snow on desktop icons, the
falling clumps and the effect of the mouse are additions.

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
