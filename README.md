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
| `-gradual [min]` | start with 3 roaches and grow to the full number, see below | off, 15 minutes |
| `-delay min` | minutes to wait before the first roaches spawn | 0 |
| `-speed x` | speed | 20 |
| `-rc color` | roach colour, name or `#rrggbb` (quote the `#` form in PowerShell) | dark brown |
| `-squish` | clicking a roach squishes it | off |
| `-rgc color` | colour of the guts | yellow-green |
| `-classic` | move as in the original xroach, see below | off |
| `-size x` | scale factor | 1.0 |
| `-log file` | log once a second which windows count as cover | off |
| `-exit` | stop the running xroach | |

The roach icon in the notification area has a menu to pause, turn squishing on or
off, switch classic movement on or off, release more roaches, clean up remains,
start xroach when you sign in, and exit.

## Movement

By default, roaches move somewhat like real ones: they bolt when exposed, run in
bursts with short pauses, vary their speed, wander in curves, follow screen edges
for a while and drift towards nearby windows. `-speed` sets the typical speed; 64
is roughly the sprint of a real American cockroach.

With `-classic` they move as in the original: constant speed, straight lines, and
random turns in 15 degree steps, also at screen edges and when they meet.

## Gradual spawning

With `-gradual`, xroach starts with 3 roaches and adds the rest one at a time, evenly
spread over 15 minutes, until there are as many as `-roaches` says. Give a number to
change the time, for example `-gradual 5`.

Squished roaches do not count, so they are replaced at the same pace. With the default
10 roaches that is one about every 2 minutes. Roaches that are due while there is no
window to hide them appear as soon as there is one. Pausing also pauses the growth.

## Starting at sign-in

Tick "Start when I sign in" in the tray menu. xroach then starts with Windows for your
user account, and the first roaches spawn about 5 minutes later. No administrator
rights are needed, and the entry also appears in Task Manager under Startup apps.

The entry keeps the options that are active when you tick it, except `-log`. To change
them, start xroach the way you want it, then untick and tick the item again. Do the same
if you move `xroach.exe`. Untick it before deleting xroach.

## Build

    powershell -ExecutionPolicy Bypass -File build.ps1

This uses the C# compiler that ships with Windows, so no SDK is needed.

## How it compares with the original

Same: a roach runs until it is completely covered, then sits still until exposed;
squished roaches stay dead (unless you use `-gradual`), and their remains last until a window covers them.
With `-classic`, the movement is the same too.

Different: movement is more lifelike by default; roaches only appear underneath application windows, and wait if there is
none to hide them (the original drops them anywhere); the artwork is new,
with moving legs; the default colour is dark brown instead of black; roaches stay
off the taskbar; there is a tray menu; and only one copy runs at a time.

## Staying out of the way

- xroach runs as an ordinary program after sign-in, at below-normal priority and without
  administrator rights. Sign-in does not wait for it, and works without it.
- If it hits an unexpected error it closes, and leaves the details in
  `%TEMP%\xroach-error.txt`.
- To stop it: use Exit in the tray menu, start `xroach.exe` a second time and answer Yes,
  run `xroach -exit`, or end it in Task Manager. Nothing is left running.

## Known limits

- A full-screen overlay that is invisible but does not declare itself click-through
  counts as a window, so roaches will hide under it. Use `-log` to find it.
- With squishing on, a roach takes the click if it is on top of a desktop icon.
  This includes roaches that are standing still because xroach is paused.
- Roaches show up in screen sharing and screenshots. Exit xroach first if that matters.
