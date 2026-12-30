# Store page

What to enter in Partner Center for Retro X11 Desktop Toys. Desktop Birds (xbirds) has a [page of its own](listing-xbirds.md).

| Field | Value |
|---|---|
| Category | Entertainment |
| Price | Free |
| Privacy policy | https://github.com/fcarsten/WindoX11Toys/blob/main/PRIVACY.md |
| Website | https://github.com/fcarsten/WindoX11Toys |
| Support | https://github.com/fcarsten/WindoX11Toys/issues |
| Copyright and trademark info | Copyright (c) 2026 Carsten Friedrich |
| Developed by | Carsten Friedrich |
| Licence terms | xsnow: GNU GPL, version 3 or later. All others: MIT License. Source code: https://github.com/fcarsten/WindoX11Toys |
| Keywords (at most 7, with 21 words) | desktop toys, desktop pet, snow on desktop, cat follows mouse, ant farm, roaches, retro X11 |
| What's new in this version | Every toy has a settings window. xsnow and xantfarm use much less memory and processor time. |
| System requirements | not specified |
| Store logo, 1:1 | `store/logo-300.png`, made by `store/make-icons.ps1 -Out store -Logo` |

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
area, possibly behind the ^ arrow. Its menu opens a window with the settings, and has Exit.

No ads, no accounts, no internet connection. The source code is public:
https://github.com/fcarsten/WindoX11Toys

Drawing behind the desktop icons needs Windows 11 24H2 or later. On older versions, snow and ants appear
in front of them.

## Product features

- Snow that piles up on your windows and desktop icons, and tumbles down when you jerk a window
- A cat that follows the mouse pointer, climbs your windows and falls asleep
- Roaches that hide under your windows and run when you move one
- A pair of eyes that watches the mouse pointer
- An ant farm on your desktop, in modern or classic pixel art
- A settings window for each: colours, sizes, numbers and more
- Five separate programs: run one, or all at the same time
- Works with several screens and with display scaling
- Clicks go through to what is below
- Rests while energy saver is on
- Can start when you sign in, if you like
- No ads, no accounts, no data collection, and open source

## Screenshots

PNG, at least 1366 x 768 pixels. One is required, one per toy is better.

**Show only our own programs.** The first submission was rejected under policy 10.1.1.3, because the pictures had Calculator and
Paint in them. So use a plain wallpaper, no desktop icons and no taskbar, and as windows only the settings windows of the
toys. The toy has to be large and in the middle of things, and the caption has to name it.

They are in `screenshots`, in this order. The captions can have at most 200 characters.

| Picture | Caption |
|---|---|
| `xsnow.png` | xsnow: snow falls on your desktop and settles on the ground, the trees and your windows, here on its own settings window. Santa flies past now and then. |
| `xneko.png` | xneko: a cat follows the mouse pointer and climbs onto your windows to reach it, here onto its own settings window. Choose its size, speed and colours. |
| `xantfarm.png` | xantfarm: ants dig tunnels and pile up the sand in the lower part of your desktop, behind your windows. Its settings window has the number of ants, the style and more. |
| `xroach.png` | xroach: roaches live under your windows. Move one, here the settings window of xroach, and they run for cover. |
| `xeyes.png` | xeyes: a pair of eyes watches the mouse pointer wherever it goes. Choose their size and colours in the settings window. |

## Why it needs runFullTrust

These are desktop programs (Win32 and .NET Framework) in an MSIX package. They show small transparent
windows, and a transparent layer above the desktop and below other windows, and they need the positions
of other windows, for example to let snow settle on them. This is not possible in an app container.
They run with normal user rights, never ask for administrator rights and do not use the internet.

## Notes for certification

The package contains five independent programs: xroach, xsnow, xneko, xeyes and xantfarm. Each has its own
entry in the Start menu, in the folder "Retro X11 Desktop Toys". They have no main window. Look at the desktop, and for the icon in the notification
area, possibly behind the ^ arrow. Its menu has "Settings..." and Exit.

- xsnow and xantfarm draw on the desktop, below all windows. If all screens are covered by maximized
  windows, there is nothing to see. Snow needs some minutes to pile up.
- xroach also stays below the windows. Minimize them to see the roaches run.
- "Start app when I sign in" in the settings is off at first. It uses the startup task of the package.
- To draw behind the desktop icons, xsnow and xantfarm place a child window in the desktop window, which is
  not documented. If Explorer has no separate window for the wallpaper yet, they first ask it to make one,
  with a message that is not documented either (0x052C). That window stays until Explorer restarts. Nothing
  else stays, no settings are changed, and the program checks that it works and
  otherwise draws in front of the icons. "Snow stays behind desktop icons" and "Farm stays behind desktop icons" in the settings switch it off. If this
  conflicts with policy 10.2.8, please tell us, and we will leave it out.
