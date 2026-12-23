# xneko

A reimplementation of the classic desktop cat, known on X11 as *xneko* and *oneko*. The cat
runs after your mouse pointer. When it has caught up it sits down, washes, scratches itself,
yawns and falls asleep, until the pointer moves again. At the edge of the desktop it sharpens
its claws instead of washing.

## Run

Double-click `bin\xneko.exe`, or start it with options:

    bin\xneko -tora -size 2

| Option | Meaning | Default |
|---|---|---|
| `-speed x` | how fast the cat runs, in pixels per step at 8 steps a second | 32 |
| `-idle x` | how far the pointer may move before the cat reacts | 6 |
| `-size x` | size of the cat, 1 is the original 32 pixels | 1.5 |
| `-tora` | a tabby cat | off |
| `-bg color` | colour of the fur, name or `#rrggbb` (quote the `#` form in PowerShell) | white |
| `-fg color` | colour of the lines | nearly black |
| `-delay min` | minutes to wait before it appears | 0 |
| `-exit` | stop the running xneko | |

The tray menu can pause the cat, make it a tabby, and change its size and speed.

Starting at sign-in, stopping and building work the same for all the toys and are described
in the [main README](../README.md).

## How it compares with the original

Same: the routine, the directions it runs in, the claws at the edge, and the names of most
options.

Different: it roams the whole desktop like *oneko*, where the original *xneko* kept the cat in
a window of its own; the artwork is new; it is larger and faster by default, to suit today's
screens (`-size 1 -speed 13` is like the original); it moves smoothly instead of in jumps; and
it stops next to the pointer, so it does not hide what you are pointing at.
