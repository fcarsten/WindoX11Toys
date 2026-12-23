# WindoX11Toys

Classic X11 desktop toys, rewritten for Windows 11.

| Program | What it does |
|---|---|
| [xroach](xroach/README.md) | Roaches live on your desktop, hide under your windows and scatter when exposed. |
| [xsnow](xsnow/README.md) | It snows on your desktop. Snow settles on your windows, and Santa flies by. |
| [xneko](xneko/README.md) | A cat chases the mouse pointer, and falls asleep when it has nothing to chase. |
| [xeyes](xeyes/README.md) | A pair of eyes follows the mouse pointer. |
| [xantfarm](xantfarm/README.md) | Ants dig tunnels in the lower part of your desktop and pile up the sand. |

These are new programs that recreate the behaviour of the originals. They contain no
original code or artwork.

## Run

Double-click a program in `bin`. Nothing needs to be installed. Each one has an icon in
the notification area, possibly behind the ^ arrow, with a menu for its settings. Start a
program with `-help` to see its command line options. They can all run at the same time.

- xroach, xsnow and xantfarm draw just above the desktop and below every application window.
  Clicks go through to the desktop, unless you switch on squishing in xroach.
- xneko and xeyes are small and stay on top of other windows. Clicks go through the cat. The
  eyes can be dragged, so they do take clicks, unless you choose "Let clicks through". Both
  hide while an application has the screen they are on to itself, such as a game, a video or
  a presentation. The cat comes out if the pointer moves to another screen.

### Starting at sign-in

Tick "Start when I sign in" in the tray menu. The program then starts with Windows for your
user account. xroach gets going about 5 minutes later, the others right away. No
administrator rights are needed, and the entry also appears in Task Manager under Startup
apps.

The entry keeps the options that are active when you tick it, except `-log`. To change them,
start the program the way you want it, then untick and tick the item again. Do the same if
you move the program. Untick it before deleting the program.

### Staying out of the way

- The toys are ordinary programs that run at below-normal priority. Signing in does not wait
  for them, and works without them.
- After an unexpected error a toy closes, and leaves the details in `%TEMP%`, for example in
  `xsnow-error.txt`.
- To stop one: use Exit in the tray menu, start it a second time and answer Yes, run it with
  `-exit`, or end it in Task Manager. Nothing is left running.
- They stop while the PC is locked, the display is off or another user is signed in. While
  energy saver is on they stand still. To keep them going then, untick "Rest while energy saver
  is on" in the tray menu, or use the option `-ignoresaver`.
- xroach, xsnow and xantfarm need to know which window is the desktop. If that ever fails, they
  go below all other windows instead, and the tray menu says so.
- They show up in screen sharing and screenshots. Exit them first if that matters.

## Build

    powershell -ExecutionPolicy Bypass -File build.ps1

builds everything into `bin`, using the C# compiler that ships with Windows, so no SDK is
needed. Add a name, for example `xsnow`, to build just that program. Exit a program before
building it.

## Source code

| Folder | Contents |
|---|---|
| `common` | shared code, compiled into each program |
| `xroach`, `xsnow`, `xneko`, `xeyes`, `xantfarm` | one folder per program |

The main parts of `common`:

- `ToyApp`: startup, single instance, tray icon and menu, error handling
- `ToyOptions`: command line parsing and the options every program has
- `ToyWindow`: click-through windows, either small ones or a layer covering a screen
- `Desktop`: finds the screens, the desktop and the application windows, and keeps our
  windows between the two
- `LayerToy`: base for toys that draw on a layer per screen, just above the desktop
- `Canvas`: draws pixels and small images on such a layer
- `PointerToy`: base for toys that react to the mouse pointer
- `Rest`: knows when the PC is locked, the display is off or energy saver is on
- `FullScreen`: finds the screens that a full-screen application has to itself
- `Autostart`: the sign-in entry

To add a program, create a folder with a `Program.cs` that calls `ToyApp.Launch` with its own
`ToyOptions` and `Toy`, and add its name to the list at the top of `build.ps1`.
