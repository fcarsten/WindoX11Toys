# Store page

What to enter in Partner Center for Retro X11 Desktop Toys.

| Field | Value |
|---|---|
| Category | Entertainment |
| Price | Free |
| Privacy policy | https://github.com/fcarsten/WindoX11Toys/blob/main/PRIVACY.md |
| Website | https://github.com/fcarsten/WindoX11Toys |
| Support | https://github.com/fcarsten/WindoX11Toys/issues |
| Copyright | Copyright (c) 2026 Carsten Friedrich |
| Licence terms | xsnow: GNU GPL, version 3 or later. All others: MIT License. Source code: https://github.com/fcarsten/WindoX11Toys |
| Search terms | desktop toy, desktop pet, snow, cat, ants, retro, X11 |

## Short description

Snow on your windows, a cat that chases the mouse pointer, roaches that hide when you move a window:
five classic Unix desktop toys, rewritten for Windows 11.

## Description

In the days of Unix workstations, small programs brought the desktop to life. Here are five of the
best known, written anew for Windows 11. Each is a program of its own in the Start menu folder "Retro X11 Desktop Toys". Run one,
or all at the same time.

xsnow: It snows on your desktop. Snow settles on your windows, icons and trees. Jerk a window, and the
snow tumbles down. Now and then the wind picks up, or Santa flies past.

xneko: A cat follows the mouse pointer. It walks along the bottom of the screen, jumps onto your windows,
and falls asleep when nothing happens.

xroach: Roaches live under your windows. Move a window, and they run for the next one.

xeyes: A pair of eyes watches the mouse pointer.

xantfarm: Ants dig tunnels in the lower part of your desktop, in modern or in classic pixel art.

They stay out of your way: clicks go through to what is below, they rest while energy saver is on, and
the cat and the eyes hide from full-screen games and videos. Each has an icon in the notification
area, possibly behind the ^ arrow, with a menu for its settings and to exit.

No ads, no accounts, no internet connection. The source code is public:
https://github.com/fcarsten/WindoX11Toys

Drawing behind the desktop icons needs Windows 11 24H2 or later. On older versions, snow and ants appear
in front of them.

## Screenshots

PNG, at least 1366 x 768 pixels. One is required, one per toy is better. Use a plain wallpaper and
windows without anything private in them.

1. xsnow with snow on two or three windows and on the icons
2. xneko on top of a window
3. xantfarm, modern, after an hour of digging
4. xroach, just after closing a window
5. xeyes

## Why it needs runFullTrust

These are desktop programs (Win32 and .NET Framework) in an MSIX package. They show small transparent
windows, and a transparent layer above the desktop and below other windows, and they need the positions
of other windows, for example to let snow settle on them. This is not possible in an app container.
They run with normal user rights, never ask for administrator rights and do not use the internet.

## Notes for certification

The package contains five independent programs: xroach, xsnow, xneko, xeyes and xantfarm. Each has its own
entry in the Start menu, in the folder "Retro X11 Desktop Toys". They have no main window. Look at the desktop, and for the icon in the notification
area, possibly behind the ^ arrow. Its menu has the settings and Exit.

- xsnow and xantfarm draw on the desktop, below all windows. If all screens are covered by maximized
  windows, there is nothing to see. Snow needs some minutes to pile up.
- xroach also stays below the windows. Minimize them to see the roaches run.
- "Start when I sign in" in the menu is off at first. It uses the startup task of the package.
- To draw behind the desktop icons, xsnow and xantfarm place a child window in the desktop window, which is
  not documented. If Explorer has no separate window for the wallpaper yet, they first ask it to make one,
  with a message that is not documented either (0x052C). That window stays until Explorer restarts. Nothing
  else stays, no settings are changed, and the program checks that it works and
  otherwise draws in front of the icons. "Behind the desktop icons" in the menu switches it off. If this
  conflicts with policy 10.2.8, please tell us, and we will leave it out.
