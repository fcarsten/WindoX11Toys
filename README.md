# xroach for Windows 11

A reimplementation of the 1991 X11 toy *xroach* by J.T. Anderson. Roaches live on
your desktop and hide under your windows. Move, minimise or close a window and the
ones underneath scatter until they find cover again.

## Run

Double-click `xroach.exe`, or start it with options:

    xroach -roaches 25 -speed 15 -squish

| Option | Meaning | Default |
|---|---|---|
| `-roaches n` | number of roaches | 10 |
| `-speed x` | speed | 20 |
| `-rc color` | roach colour, name or `#rrggbb` (quote the `#` form in PowerShell) | dark brown |
| `-squish` | clicking a roach squishes it | off |
| `-rgc color` | colour of the guts | yellow-green |
| `-classic` | move as in the original xroach, see below | off |
| `-size x` | scale factor | 1.0 |
| `-log file` | log once a second which windows count as cover | off |
| `-exit` | stop the running xroach | |

The roach icon in the notification area has a menu to pause, turn squishing on or
off, switch classic movement on or off, release more roaches, clean up remains and exit.

## Movement

By default, roaches move somewhat like real ones: they bolt when exposed, run in
bursts with short pauses, vary their speed, wander in curves, follow screen edges
for a while and drift towards nearby windows. `-speed` sets the typical speed; 64
is roughly the sprint of a real American cockroach.

With `-classic` they move as in the original: constant speed, straight lines, and
random turns in 15 degree steps, also at screen edges and when they meet.

## Build

    powershell -ExecutionPolicy Bypass -File build.ps1

This uses the C# compiler that ships with Windows, so no SDK is needed.

## How it compares with the original

Same: a roach runs until it is completely covered, then sits still until exposed;
squished roaches stay dead, and their remains last until a window covers them.
With `-classic`, the movement is the same too.

Different: movement is more lifelike by default; roaches only appear underneath application windows, and wait if there is
none to hide them (the original drops them anywhere); the artwork is new,
with moving legs; the default colour is dark brown instead of black; roaches stay
off the taskbar; there is a tray menu; and only one copy runs at a time.

## Known limits

- A full-screen overlay that is invisible but does not declare itself click-through
  counts as a window, so roaches will hide under it. Use `-log` to find it.
- With squishing on, a roach takes the click if it is on top of a desktop icon.
