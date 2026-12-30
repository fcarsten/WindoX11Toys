# WindoX11Toys

Classic X11 desktop toys, rewritten for Windows 11.

| Program | What it does |
|---|---|
| [xroach](xroach/README.md) | Roaches live on your desktop, hide under your windows and scatter when exposed. |
| [xsnow](xsnow/README.md) | It snows on your desktop. Snow settles on your windows, and Santa flies by. |
| [xneko](xneko/README.md) | A cat follows the mouse pointer over your windows, and falls asleep when it has nothing to chase. |
| [xeyes](xeyes/README.md) | A pair of eyes follows the mouse pointer. |
| [xantfarm](xantfarm/README.md) | Ants dig tunnels in the lower part of your desktop and pile up the sand. |
| [xbirds](xbirds/README.md) | Birds live on your desktop and your windows, flock, and flee when you come too close. |

These are new programs that recreate the behaviour of the originals, except for xbirds, which has no
original. They contain no original code or artwork. See [the originals](#the-originals) for credits.

## Run

Download the ZIP file of the [latest release](https://github.com/fcarsten/WindoX11Toys/releases/latest)
and extract it. Double-click a program in `bin`. Nothing needs to be installed, but Windows will
probably [warn you](#if-windows-warns-you-or-blocks-a-program) the first time. Each one has an
icon in the notification area, possibly behind the ^ arrow. Its menu has "Settings..." and Exit. The programs
remember what you choose there. Start one with `-help` to see its command line options. They can all run at the same time.

- xroach, xsnow, xantfarm and xbirds draw on the desktop and below every application window.
  Clicks go through to the desktop, unless you switch on squishing in xroach.
  Only a swooping bird of xbirds comes in front of windows for some seconds, when the mouse pointer [lies still](xbirds/README.md#the-buzzard-and-the-mouse-pointer).
- xneko and xeyes are small and stay on top of other windows. Clicks go through
  both. To move or resize the eyes, hold Shift. Both hide while an application has the screen they are on to itself, such as a game, a video or
  a presentation. The cat comes out if the pointer moves to another screen.

### If Windows warns you or blocks a program

The programs are **not digitally signed**, so Windows cannot tell who made them. It warns about
such downloads whether or not anything is wrong with them. Go on only if you got the programs
from this project's own page and trust it. If in doubt, read the source code and
[build them yourself](#build).

The steps are also on a [page of their own](https://fcarsten.github.io/WindoX11Toys/unsigned.html?app=WindoX11Toys), in English, French, German,
Spanish and Japanese.

**"Windows protected your PC"** comes from Microsoft Defender SmartScreen:

1. Click "More info".
2. Check that the name of the app is the one you started. The publisher is unknown.
3. Click "Run anyway".

If you downloaded a ZIP file, you can do this once for all the programs: before extracting it,
right-click it, choose Properties, tick "Unblock" and click OK.

**Smart App Control**, which is on in many installations of Windows 11, can block a program
without offering "Run anyway". Windows has no exceptions for single programs, and building them
yourself does not help either. The only way is to turn Smart App Control off for the whole PC,
under Windows Security > App & browser control. That also removes its protection against harmful
programs, so we do not recommend it just for a desktop toy.

If there is no "Run anyway" on a PC from work or school, its administrator has probably switched
that off. If your antivirus program reports one of the files as harmful, do not run it, and
please report it to this project.

### Behind the desktop icons

xsnow, xantfarm and xbirds draw behind the desktop icons if Windows allows it. To have them in front of
the icons, untick "Snow stays behind desktop icons" under "Settings..." in the tray menu, or use the option `-infront`.
In the other two it is "Farm stays" and "Birds stay behind desktop icons".

- After signing in, it can take up to 30 seconds until Windows has set up the desktop. The toy waits
  for that. At other times it gives up after some seconds.
- It needs Windows 11 24H2 or later, and parts of Windows that are not documented, so an update
  can put an end to it. The toy keeps checking that it works. If it does not, the toy draws in
  front of the icons and says why below that item. To try again, untick and tick the item.
- On some PCs, Windows has no separate window for the wallpaper until a program asks for it. The toy
  does that if necessary. You should not notice, and it lasts until Windows Explorer restarts.
- Changing between the two starts the snow afresh. The ant farm and the birds stay.
- It does not work together with a live wallpaper program that uses the same place.
- If the part of the toy that is tied to the desktop stops responding for some seconds, the toy
  ends itself, so that it cannot hold up the desktop. It says so in `%TEMP%`, as below.

### Settings

Choose "Settings..." in the tray menu. What you change in that window is in force at once. It is saved, like what you choose in the menu itself, and in force again the next time you start the program
without options. The same goes for the size and place of the eyes.

A start with options is for trying things: it uses only these options, ignores what is saved, and
does not save changes. `-delay`, `-log` and `-debug` do not count as options here. To keep the options that
you have started with, tick "Start app when I sign in". You can untick it again right away.

The settings are in `%LOCALAPPDATA%\WindoX11Toys`, in files like `xsnow-settings.txt`. To go back to
the defaults, start the program with `-reset`.

### Starting at sign-in

Tick "Start app when I sign in" under "Settings..." in the tray menu. The program then starts with Windows for your
user account. xroach gets going about 5 minutes later, the others right away. No
administrator rights are needed, and the entry also appears in Task Manager under Startup
apps.

It then uses your saved settings. If you move the program, tick it again. Untick it before
deleting the program.

### Staying out of the way

- The toys are ordinary programs that run at below-normal priority. Signing in does not wait
  for them, and works without them.
- After an unexpected error a toy closes, and leaves the details in `%TEMP%`, for example in
  `xsnow-error.txt`.
- To stop one: use Exit in the tray menu, start it a second time and answer Yes, run it with
  `-exit`, or end it in Task Manager. Nothing is left running.
- They stop while the PC is locked, the display is off or another user is signed in. While
  energy saver (or battery saver) is on they stand still. A notification says so once, and the icon in
  the notification area shows a pause sign. To keep them going then, click the notification, untick "Pause while energy saver
  is on" under "Settings..." in the tray menu, or use the option `-ignoresaver`.
- xroach, xsnow, xantfarm and xbirds need to know which window is the desktop. If that ever fails, they
  go below all other windows instead, and the tray menu says so.
- They show up in screen sharing and screenshots. Exit them first if that matters.

## Build

    powershell -ExecutionPolicy Bypass -File build.ps1

builds everything into `bin`, using the C# compiler that ships with Windows, so no SDK is
needed. Add a name, for example `xsnow`, to build just that program. Exit a program before
building it.

The icons of the program files, such as `xsnow/xsnow.ico`, are drawn by the programs themselves. If a drawing has
changed, build the program, run this, and build it again:

    powershell -ExecutionPolicy Bypass -File store\make-icons.ps1 -Out . -Ico

### Releases

GitHub builds the programs for every push, see
[build.yml](.github/workflows/build.yml). To publish a release:

1. Set the new version in `common/Version.cs`. All programs share it.
2. Describe the release in `release-notes`, in a file named after the version, like `v1.0.0.md`.
3. Push both, and then a tag with that name: `git tag v1.0.0` and `git push origin v1.0.0`.

GitHub then builds the programs from that tag, packs them with `package.ps1` and publishes them.

### Microsoft Store

`package-store.ps1` makes two packages for the Store: Retro X11 Desktop Toys with the five remakes, and
xbirds, which is a product of its own there, called Desktop Birds. It needs the Windows SDK. GitHub runs it as well: the results
are in `StorePackage` under the artifacts of each build. Upload each `.msix` file to its product in Partner
Center, with a higher version than last time, even if that submission was cancelled or rejected. The Store signs them, so they cannot be installed directly
before that. The texts for the Store pages are in [store/listing.md](store/listing.md) and
[store/listing-xbirds.md](store/listing-xbirds.md), and the privacy policy is [PRIVACY.md](PRIVACY.md).

## Source code

| Folder | Contents |
|---|---|
| `common` | shared code, compiled into each program |
| `xroach`, `xsnow`, `xneko`, `xeyes`, `xantfarm`, `xbirds` | one folder per program |
| `prototypes/behindicons` | tests drawing behind the desktop icons |
| `docs` | the web page on how to start the unsigned programs, published with GitHub Pages |
| `tests` | automatic tests, so far only for xbirds, see its [README](tests/README.md) |

The main parts of `common`:

- `ToyApp`: startup, single instance, tray icon and menu, error handling
- `SettingsDialog`: the window for the settings
- `ToyOptions`: command line parsing and the options every program has
- `ToyWindow`: click-through windows, either small ones or a layer covering a screen
- `Desktop`: finds the screens, the desktop and the application windows, and keeps our
  windows between the two
- `LayerToy`: base for toys that draw on a layer per screen, just above the desktop or
  behind its icons
- `BehindIcons`: decides whether to draw behind the desktop icons and checks that it works, with
  `DesktopHost` (looks at the desktop), `DesktopChild` (the window there) and `Compositor` (draws
  in it)
- `Canvas`: draws pixels and small images on such a layer
- `Ledge`: finds the edges of windows and icons on which something can stand
- `PointerToy`: base for toys that react to the mouse pointer
- `WindowWatch`: listens to the events that Windows sends when windows change. `Desktop` looks
  by itself only every 2 seconds, or more often for a while if an event turns out to be missing
- `Rest`: knows when the PC is locked, the display is off or energy saver is on
- `FullScreen`: finds the screens that a full-screen application has to itself
- `Autostart`: the sign-in entry, or its counterpart in a package from the Store (`StorePackage`)
- `Settings`: saves what the user has chosen

To add a program, create a folder with a `Program.cs` that calls `ToyApp.Launch` with its own
`ToyOptions` and `Toy`, add its name to the list at the top of `build.ps1`,
and put its icon next to it, such as `xsnow/xsnow.ico`.

## The originals

Thanks to the people who wrote these programs for X11:

| Original | Author | Licence of the original |
|---|---|---|
| xroach | J.T. Anderson, 1991 | "This program may be freely distributed provided that all copyright notices are retained." ([source](https://github.com/weiss/original-bsd/blob/master/games/xroach/xroach.c)) |
| xsnow | Rick Jansen, from 1984 | up to version 1: all rights reserved, may be passed on unchanged ([notice](https://metadata.ftp-master.debian.org/changelogs/non-free/x/xsnow/stable_copyright)) |
| xsnow 2 and 3 | Willem Vermin, from 2019, based on the above | GPL, version 3 or later ([notice](https://metadata.ftp-master.debian.org/changelogs/main/x/xsnow/stable_copyright), [project](https://sourceforge.net/projects/xsnow/)) |
| xneko | Masayuki Koba, 1990, after *neko* for the Macintosh by Kenji Gotoh | declared public domain by its author ([source](https://github.com/weiss/original-bsd/blob/master/games/xneko/xneko.c)) |
| oneko | Tatsuya Kato, 1990, based on xneko | public domain ([notice](https://metadata.ftp-master.debian.org/changelogs/main/o/oneko/stable_copyright)) |
| xeyes | X Consortium, 1991 | X11 licence, a form of the MIT licence ([notice](https://metadata.ftp-master.debian.org/changelogs/main/x/x11-apps/stable_copyright), [project](https://gitlab.freedesktop.org/xorg/app/xeyes)) |
| xantfarm | Jef Poskanzer, 1991 | BSD licence with 2 clauses ([project](https://acme.com/software/xantfarm/)) |

What we took from them is ideas: what the programs do, and the names and default values of
their options. The code and all the pictures here were made from scratch. For xroach we also
used a description of how its source code works, for the movement with `-classic`.

## Licence

Copyright (c) 2026 Carsten Friedrich

- **Everything except xsnow:** [MIT License](LICENSE). Do what you like with it, as long as you
  keep the copyright and licence notice.
- **xsnow**, which is the folder `xsnow` and the program `bin/xsnow.exe`:
  [GNU General Public License](xsnow/LICENSE), version 3 or later, like today's original. If
  you pass on a changed version, it has to be under the same licence, with its source code.

The shared code in `common` is under the MIT License, also when it is used in xsnow. There is
no warranty for any of it.

This covers only what is in this repository. If you add code or pictures from one of the
originals, the licence of that original applies to them.
