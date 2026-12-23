# xeyes

A reimplementation of the X11 demo *xeyes*: a pair of eyes that follows the mouse pointer.

## Run

Double-click `bin\xeyes.exe`, or start it with options:

    bin\xeyes -geometry 300x200-20-60 -center lightyellow

Drag the eyes to move them, and turn the mouse wheel over them to resize them.

| Option | Meaning | Default |
|---|---|---|
| `-geometry WxH+X+Y` | size and position on the main screen, see below | `150x100-40+40` |
| `-fg color` | colour of the pupils, name or `#rrggbb` (quote the `#` form in PowerShell) | black |
| `-outline color` | colour of the outline | black |
| `-center color` | colour of the whites | white |
| `-notop` | other windows can cover the eyes | off |
| `-clickthrough` | clicks go through the eyes; they cannot be dragged then | off |
| `-delay min` | minutes to wait before it appears | 0 |
| `-exit` | stop the running xeyes | |

`-geometry` works as in X11. Either the size or the position can be left out. `+X+Y` counts
from the left and top of the main screen, `-X-Y` from the right and bottom. The size is for
100% display scaling.

The tray menu can pause the eyes, resize them, and switch staying on top and clicking through
on or off. If you tick "Start when I sign in", they come back at the size and place they had
when you ticked it.

Starting at sign-in, stopping and building work the same for all the toys and are described
in the [main README](../README.md).

## How it compares with the original

Same: the look, following the pointer everywhere, and the `-geometry`, `-fg`, `-outline` and
`-center` options.

Different: the eyes have no window frame, stay on top by default, and hide while an application
uses the full screen. `-notop` and `-clickthrough` are new.
