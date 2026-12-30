# xantfarm

A reimplementation of the X11 classic *xantfarm* by Jef Poskanzer. The lower part of your
desktop turns into an ant farm, seen from the side. Ants dig tunnels and chambers, carry the
dirt outside and pile it up as sand around the entrances. Poke them with the mouse pointer
and they panic.

A farm grows slowly. The first tunnel shows within a minute, and a large screen takes about
two hours of digging. The ants go on working while your windows hide them, but not while the PC
is locked.

## Run

Double-click `bin\xantfarm.exe`, or start it with options:

    bin\xantfarm -num 50 -soil 60

| Option | Meaning | Default |
|---|---|---|
| `-num n` | ants per screen, up to 500 | 20 |
| `-c n` | speed in cycles (steps of an ant) per second, 1 to 120 | 15 |
| `-size x` | scale of everything | 1.0 |
| `-soil n` | height of the soil in percent of the screen, 10 to 90 | 35 |
| `-style name` | `modern` or `classic`, see [below](#two-styles) | `modern` |
| `-dirt color` | colour of the soil, name or `#rrggbb` (quote the `#` form in PowerShell) | depends on the style |
| `-air color` | colour of the tunnels | depends on the style, see-through in the classic one |
| `-sand color` | colour of the sand | depends on the style |
| `-ant color` | colour of the ants | depends on the style |
| `-checkpoint file` | keep the farm in this file, and go on with it next time | |
| `-infront` | draw in front of the desktop icons, not [behind them](../README.md#behind-the-desktop-icons) | |
| `-delay min` | minutes to wait before the ants arrive | 0 |
| `-log file` | log once a second which windows it sees | off |
| `-exit` | stop the running xantfarm | |

The tray menu can pause the farm and start a new one. "Settings..." there opens a window with the number of
ants, their speed, the height of the soil, the size and the style. What you change is in force at once.

Starting at sign-in, stopping and building work the same for all the toys and are described
in the [main README](../README.md).

## Two styles

- **Modern** is in the manner of today's pixel art games. Grass and flowers grow on the surface
  until sand buries them. Below are dirt, gravel and roots, and a few things to find. The ants
  dig their way around the boulders. Tunnels show the same ground as a dark wall at the back.
- **Classic** is plain and blocky, in the spirit of the original: a line of grass on brown soil,
  chequered yellow sand and black ants. The desktop background shows through the tunnels. If
  the soil or the ants would be hard to see against it, they get another shade of brown, also
  when the background changes. A colour that you have chosen yourself stays as it is.

You can change between them at any time, and the farm stays as it is.

## Keeping the farm

Normally every start begins with untouched soil. Tick "Keep the farm for next time" in the
settings to go on with the same farm, also after a restart of the PC. It is saved every five
minutes and on exit, in `%LOCALAPPDATA%\WindoX11Toys\xantfarm.txt`. Unticking it deletes
that file.

`-checkpoint` does the same with a file of your choice. The file is plain text and can be
edited while xantfarm is not running: `#` is dirt, `o` is sand, `.` is a tunnel, `@` is rock and
a space is open air. If xantfarm cannot make sense of it, it starts a new farm and leaves a copy that
ends in `.bad`.

Each screen has its own farm, which belongs to the size of that screen. After a change of
resolution, scaling, `-size` or soil depth you get a new one, and the old one is back when you
return to the old setting.

## How it compares with the original

Same: a world of air, dirt and sand; ants that wander, carry and panic when poked; 15 cycles
per second; the checkpoint file; the names of most options.

Different: the ants dig proper tunnels and chambers and build hills around the entrances;
the soil covers only the lower part of the screen; there are 20 ants instead of 10, on each
screen; the artwork is new; and checkpoint files of the original cannot be read.

## Known limits

- Before Windows 11 24H2 or with `-infront`, the soil covers desktop icons in the lower part of
  the screen. The icons still work, and `-soil` changes how far up it goes.
- It also covers part of what xroach and xsnow draw there, or they cover part of the farm,
  depending on which was started last.
- When about a fifth of the soil has been dug out, the ants stop digging and only wander about
  and tidy the hills. "Start a new farm" in the tray menu gives them fresh soil.
