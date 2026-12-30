# xneko

A reimplementation of the classic desktop cat, known on X11 as *xneko* and *oneko*. The cat
runs after your mouse pointer. When it has caught up it sits down, washes, scratches itself,
yawns and falls asleep, until the pointer moves again.

## Run

Double-click `bin\xneko.exe`, or start it with options:

    bin\xneko -tora -size 2

| Option | Meaning | Default |
|---|---|---|
| `-speed x` | how fast the cat runs, in pixels per step at 8 steps a second | 32 |
| `-idle x` | how far the pointer may move before the cat reacts | 6 |
| `-size x` | size of the cat, 1 is the original 32 pixels | 1.5 |
| `-classic` | run anywhere like the original, not just on the ground | off |
| `-tora` | a tabby cat | off |
| `-bg color` | colour of the fur, name or `#rrggbb` (quote the `#` form in PowerShell) | white |
| `-fg color` | colour of the lines | nearly black |
| `-delay min` | minutes to wait before it appears | 0 |
| `-exit` | stop the running xneko | |

The tray menu can pause the cat. "Settings..." there opens a window with its size, speed and colours, where you
can also make it a tabby and let it leave the ground. What you change is in force at once.

Starting at sign-in, stopping and building work the same for all the toys and are described
in the [main README](../README.md).

## On the ground

The cat needs something under its feet: the bottom of the screen, the taskbar, or the top of a
window or desktop icon. It walks there and jumps from one to the next to get close to the pointer.
To let it run anywhere like the original, untick "Stay on the ground" in the settings, or use
`-classic`.

- If it can reach the pointer, it goes just close enough to touch it with a paw, once, and then
  settles down.
- If not, it paws at it now and then, or leaps at it. It always falls back down.
- On top of the window that the pointer is in, it lies on the edge and paws downwards.
- It gets onto a window of any height. Its leaps at the pointer go up to ten times its own
  height, so a larger cat leaps higher.
- It rides along when you move the window it is on. When you close or cover that, it jumps to
  another window or icon close by, or falls.
- It needs room above it. The top of a maximized window is at the edge of the screen, so there
  the cat stays at the bottom, in front of the window. The same goes for icons in the top row.
- It can take 2 seconds to notice when icons are moved by something other than you.

## How it compares with the original

Same: the routine and the names of most options. With `-classic` also the directions it runs in,
and that it sharpens its claws at the edge of the desktop.

Different: it stays on the ground unless you use `-classic`; it roams the whole desktop like
*oneko*, where the original *xneko* kept the cat in a window of its own; the artwork is new; it
is larger and faster by default, to suit today's screens (`-classic -size 1 -speed 13` is like
the original); it moves smoothly instead of in jumps; and it stops next to the pointer, so it
does not hide what you are pointing at.
