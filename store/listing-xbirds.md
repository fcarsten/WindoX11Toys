# Store page for Desktop Birds

What to enter in Partner Center for Desktop Birds, which is the name of xbirds in the Store. The Store ID is
9N41VZJD72HV. The remakes of X11 programs have a [page of their own](listing.md).

| Field | Value |
|---|---|
| Category | Entertainment |
| Price | Free |
| Privacy policy | https://github.com/fcarsten/WindoX11Toys/blob/main/PRIVACY.md |
| Website | https://github.com/fcarsten/WindoX11Toys/tree/main/xbirds |
| Support | https://github.com/fcarsten/WindoX11Toys/issues |
| Copyright and trademark info | Copyright (c) 2026 Carsten Friedrich |
| Developed by | Carsten Friedrich |
| Licence terms | MIT License. Source code: https://github.com/fcarsten/WindoX11Toys |
| Keywords (at most 7, with 21 words) | birds, desktop birds, desktop pet, desktop toy, Australian birds, starling murmuration, bird animation |
| What's new in this version | empty for the first submission |
| System requirements | not specified |
| Store logo, 1:1 | `store/logo-300-xbirds.png`, made by `store/make-icons.ps1 -Out store -Logo` |

## Short description

Birds live on your desktop. They peck about, sit on your windows and icons, gather in a flock, and fly off
when the mouse pointer comes too close.

## Description

Birds live on your desktop. They peck about on the ground, sit on your windows and icons like on a wire,
preen, doze and look at the mouse pointer. Come too close, and they fly off. After a while they are back.

Sparrows hop about in small groups, a robin runs and pecks, and pigeons do not let much disturb them. Blackbirds
and blue tits come too. A woodpecker climbs up the sides of your windows. A partridge walks past with her chicks in a line behind.

Now and then starlings gather in a large flock, which wheels through the sky. A buzzard circles above. At times
it swoops at the flock, which always gets away, or at a mouse pointer that lies still, to pick up a toy. No
bird is ever caught.

Or choose the Australian birds: emus, magpies, kookaburras, cockatoos, galahs, lorikeets, fairy-wrens and
more, with a flock of parrots and a wedge-tailed eagle.

All birds are drawn as modern pixel art, with crisp edges, flat shades and a dark outline. They stay
sharp at every size.

You decide how many birds come, which kinds, and how large they are. You can also draw birds of your own and
load them from a folder.

Desktop Birds stays out of your way. The birds are on the desktop, below your windows, and clicks go through them.
Only a swooping bird comes in front of your windows for some seconds, and only when neither mouse nor keyboard
has been used for a while and no program has the screen to itself. It never touches the real pointer, and you
can switch it off. The birds rest while energy saver is on.

There is no main window. The icon, a robin, is in the notification area, possibly behind the ^ arrow, with a menu
for the settings and to exit. There the program goes by its short name, xbirds.

No ads, no accounts, no internet connection. The source code is public:
https://github.com/fcarsten/WindoX11Toys

Drawing behind the desktop icons needs Windows 11 24H2 or later. On older versions, the birds appear in front
of them.

## Product features

- Birds that sit on your windows and desktop icons, and flee from the mouse pointer
- A large flock that wheels through the sky
- A buzzard that circles, and swoops at a mouse pointer that lies still
- Australian birds: cockatoos, kookaburras, emus and more
- Modern pixel art that stays sharp at every size and display scaling
- Your own birds, from a folder with pictures
- You choose the kinds, the number and the size
- Works with several screens and with display scaling
- Clicks go through to what is below
- Rests while energy saver is on
- Can start when you sign in, if you like
- No ads, no accounts, no data collection, and open source

## Screenshots

PNG, at least 1366 x 768 pixels. One is required.

**Show only our own programs**, never windows of others such as Calculator or Paint: the Store has rejected pictures of
the other product for that, under policy 10.1.1.3. Use a plain wallpaper, no desktop icons and no taskbar, and the settings
window of xbirds for the birds to sit on.

They are in `screenshots/xbirds`, in this order. The captions can have at most 200 characters.

| Picture | Caption |
|---|---|
| `flock.png` | Starlings gather in a large flock. Pigeons and blue tits sit on a window, here the settings window of Desktop Birds, with blackbirds, sparrows and more pigeons below. |
| `australia.png` | The Australian birds: an emu with three chicks, fairy-wrens and lorikeets on the ground, and galahs and more lorikeets on the settings window. |
| `swoop.png` | Leave the mouse alone for a while, and a buzzard may swoop down to the pointer to pick up a toy. The other birds take off. |
| `everyday.png` | Robins, a pigeon, blue tits and sparrows sit on the settings window like on a wire, and a woodpecker clings to its side. Below are more sparrows and a partridge with her chicks. |

For new pictures of the flock, start `bin\xbirds -debug` and choose "Start a murmuration" in the tray menu.

## Why it needs runFullTrust

This is a desktop program (Win32 and .NET Framework) in an MSIX package. It shows a transparent layer above
the desktop and below other windows, and it needs the positions of other windows, so that birds can sit on
them. This is not possible in an app container. It runs with normal user rights, never asks for administrator
rights and does not use the internet.

## Notes for certification

Desktop Birds has no main window. Look at the desktop, and for the icon in the notification area, a robin, possibly
behind the ^ arrow. Its menu has "Settings..." and Exit. There and in messages the program goes by its short name, xbirds.

- The birds are on the desktop, below all windows. If all screens are covered by maximized windows, there is
  nothing to see.
- The exception is a bird that swoops at the mouse pointer now and then, when there was no input for 20 seconds
  and no program is in full screen. To see it, leave mouse and keyboard alone. It can take several minutes.
  It is only a picture: clicks go through it, and it does not move the pointer.
- "Start app when I sign in" in the settings is off at first. It uses the startup task of the package.
- To draw behind the desktop icons, the program places a child window in the desktop window, which is not documented.
  If Explorer has no separate window for the wallpaper yet, it first asks it to make one, with a message that is
  not documented either (0x052C). That window stays until Explorer restarts. Nothing else stays, no settings are
  changed, and the program checks that it works and otherwise draws in front of the icons. "Birds stay behind
  desktop icons" in the settings switches it off. If this conflicts with policy 10.2.8, please tell us, and we will leave it
  out.
