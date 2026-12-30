# xeyes

A reimplementation of the X11 demo *xeyes*: a pair of eyes that follows the mouse pointer.

## Run

Double-click `bin\xeyes.exe`, or start it with options:

    bin\xeyes -geometry 300x200-20-60 -center lightyellow

Hold **Shift** and drag the eyes to move them, or turn the mouse wheel over them to resize
them. Without that key, clicks go through to whatever is behind the eyes.

| Option | Meaning | Default |
|---|---|---|
| `-geometry WxH+X+Y` | size and position on the main screen, see below | `150x100-40+40` |
| `-fg color` | colour of the pupils, name or `#rrggbb` (quote the `#` form in PowerShell) | black |
| `-outline color` | colour of the outline | black |
| `-center color` | colour of the whites | white |
| `-notop` | other windows can cover the eyes | off |
| `-delay min` | minutes to wait before it appears | 0 |
| `-exit` | stop the running xeyes | |

`-geometry` works as in X11. Either the size or the position can be left out. `+X+Y` counts
from the left and top of the main screen, `-X-Y` from the right and bottom. The size is for
100% display scaling.

The tray menu can pause the eyes, and make them bigger or smaller. "Settings..." there opens a window with
their exact size, their colours, and whether they stay on top. They come back at the size and place they had last.

Starting at sign-in, stopping and building work the same for all the toys and are described
in the [main README](../README.md).

## How it compares with the original

Same: the look, following the pointer everywhere, and the `-geometry`, `-fg`, `-outline` and
`-center` options.

Different: the eyes have no window frame, stay on top by default, and hide while an application
uses the full screen. They are moved with Shift held down.
`-notop` is new.
