# Test checklist

For trying the toys on another PC before they are published. Use a PC that is not essential, and
save your work first: some steps restart the desktop or the PC. Parts 1 to 4 matter most. Skip
what your PC cannot do.

## Prepare

- [ ] Extract the ZIP file of the release, or copy the `bin` folder. Also copy
      `prototypes\behindicons\behindicons.exe`, and open a terminal (PowerShell) in `bin`.
- [ ] Note the Windows version: press Win+R and run `winver`. Also note the number of screens and
      their scaling.
- [ ] Have a few icons on the desktop.
- [ ] If Windows warns about the programs, see
      [the README](README.md#if-windows-warns-you-or-blocks-a-program). Note which message came.
- [ ] Start all six. The first four write a log for troubleshooting, with the kind, position and
      size of windows, but no titles or contents:

```
.\xsnow -log xsnow.log
.\xantfarm -log xantfarm.log
.\xroach -log xroach.log
.\xbirds -log xbirds.log
.\xneko
.\xeyes
```

**If something goes wrong:** end the toy with Exit in its tray menu, with for example
`.\xsnow -exit`, or in Task Manager (Ctrl+Shift+Esc). If the desktop does not respond, end xsnow,
xantfarm and xbirds in Task Manager. If that is not enough, select "Windows Explorer" there and choose Restart.

"Fine" below means: everything still moves, no toy except cat, eyes and buzzard is in front of an application, no error
message, and the tray icons are there.

## 1. First look

- [ ] Every toy shows up within about 5 seconds, except right after signing in.
- [ ] Windows 11 24H2 or later: snow, ant farm and birds are **behind** the desktop icons.
- [ ] Older Windows: they are **in front** of the icons, and the settings of xsnow, xantfarm
      and xbirds say "In front of the icons: this needs Windows 11 24H2 or later".
- [ ] Desktop icons can be selected, dragged and opened. Drawing a selection frame and
      right-clicking the desktop work.
- [ ] In the settings of xsnow, xantfarm and xbirds, untick "... behind desktop icons": they go in front of the icons. Tick
      it: they go back.
- [ ] Clicks go through the eyes. With Shift held, they can be dragged, and resized with the
      mouse wheel.
- [ ] The cat walks along the bottom of the screen and gets onto
      windows and desktop icons near the pointer. It rides along when you drag its window. When you
      close that, it falls or jumps to something close by. Untick "Stay on the ground" in its
      settings: it runs anywhere.
- [ ] Jerk a window with snow on it, then close it: clumps fall in front of the windows, clicks go
      through them, and after some seconds nothing is left in front.
- [ ] With snow on some windows, point at a window's preview in the taskbar until the other windows
      disappear: their snow disappears too, and is back, no less than before, when they are.
- [ ] Move the mouse quickly across the desktop: the flakes around it swirl, and it takes a little
      off the snow that it passes. Dragging a window gently still leaves its snow on.
- [ ] After some minutes the desktop icons have small caps of snow. Drag an icon elsewhere: some of
      the snow goes with it, and the rest drops right away. Untick "Snow on desktop icons" in
      the settings of xsnow: all of them drop.
- [ ] Move, minimize and maximize some windows: snow settles on them, and roaches hide under them.

- [ ] Birds arrive within some seconds, and sit on windows and icons, on the ground and on the sides of windows. Move the
      pointer to one: it looks at it, and flies off when you are close. Close a window with birds on it: they fly up.
- [ ] Exit xbirds and start it with `-debug` for the next three. Choose "Send in the buzzard" in its tray menu and leave the mouse alone: within about 20 seconds the buzzard swoops
      at the pointer, in front of the windows, and flies away with a striped ball. Do it again and move the mouse when it hovers: it pulls
      up. Clicks go through it.
- [ ] Choose "Bird theme", "Australian birds", and then "Send in the kookaburra": it swoops in the same way, and flies off with a
      sausage in its beak. "Send in the magpie" does the same without one.
- [ ] Choose "Start a murmuration" in the tray menu of xbirds: a flock of starlings comes and wheels about.
- [ ] Open "Settings..." in the tray menu of xbirds: a window comes up in front, also if it was open already. Untick a kind of bird: those
      leave. Change the number and the size: the birds follow. Without `-debug` the menu has no "Send in the buzzard".
- [ ] Open "Settings..." of each of the other toys, and change every number, colour and tick there: the toy follows at once. "Reset" brings
      the usual colour back. In xroach, a smaller number takes roaches away, and a larger one adds some.
      Snow settles on the settings window of xsnow, roaches hide under that of xroach, and the cat and birds climb or sit on theirs.
- [ ] With two screens of different scaling, move the settings window from one to the other: texts and boxes change size with it, and
      nothing is cut off. On a small screen with a high scaling, the window can be scrolled up to "Close".
- [ ] Under "Bird theme", choose the European birds, save them as a theme in an empty folder, and then choose that folder: the birds look as before.
      Delete `robin.png` there and choose "Reload": a message says so, and the other birds still come.
- [ ] Change something in the settings of every toy, and move the eyes. Exit the toys and start them again
      without options: everything is as you left it. Start one with an option, for example
      `.\xsnow -snowflakes 500`: the tray menu says that changes are not saved. After that, a start
      without options is as before.

## 2. Desktop changes

- [ ] Change the wallpaper to another picture, to a plain colour, and to a slide show: fine.
- [ ] Right-click the desktop, View, "Show desktop icons" off and on: fine.
- [ ] Win+D twice, Win+Tab, and a second virtual desktop: fine.
- [ ] In Task Manager, select "Windows Explorer" and choose Restart: all toys are back within about
      half a minute, with snow and farm behind the icons.
- [ ] In Task Manager under Details, end `explorer.exe`. Wait 20 seconds, then use "Run new task"
      to start `explorer.exe`: the same.
- [ ] End xsnow in Task Manager: the snow is gone and the desktop still works. Start it again.

## 3. Lock, sleep and restart

After each step, check that all is fine and that snow and farm are still behind the icons.

- [ ] Lock with Win+L for a minute, then unlock.
- [ ] Let the display turn off, then wake it.
- [ ] Sleep for a few minutes. Hibernate as well, if the PC offers it.
- [ ] Open something that asks for administrator rights. Leave the question open for 10 seconds,
      then answer No.
- [ ] Tick "Start app when I sign in" in every toy, then sign out and in: nothing holds up signing out,
      and the toys start. xroach waits about 5 minutes.
- [ ] Restart the PC: the same. Then untick it in every toy.

## 4. Two screens

- [ ] Snow, farm and roaches are on both screens. If you can, give the screens different scaling.
- [ ] Gusts of wind reach all screens at the same time, and Santa flies from one screen to the next,
      behind the snow on windows.
- [ ] Unplug one screen and connect it again: the toys rearrange themselves, and each screen gets
      its own farm back.
- [ ] Change resolution and scaling: the same. The farm starts afresh, and the old one returns with
      the old setting.
- [ ] Play a full-screen video or game on one screen: cat and eyes hide on that screen only. The
      cat comes out when the pointer moves to the other screen.
- [ ] Birds and buzzard fly from one screen to the other, and have the right size on each. The buzzard swoops at a
      pointer on either screen.

## 5. If your PC has it

- [ ] A game or a video in full screen: the buzzard of xbirds does not swoop, also not after a minute without input, and if it
      is in front already when that starts, it goes away at once.
- [ ] Energy saver: the toys stand still, their icons show a pause sign, and the tray menus say
      "Resting while energy saver is on". Each toy shows a notification, but only the first time.
      Start one while energy saver is on: the same. Click its notification: it moves. Untick "Pause while energy saver is on": they move again.
- [ ] HDR switched on: snow and farm stay behind the icons for at least two minutes.
- [ ] A live wallpaper program, started before the toys and then after them: snow and farm go in
      front of the icons within about 20 seconds, and the settings say why. No flicker.
- [ ] Remote Desktop to this PC, and switching to another user and back: fine afterwards.
- [ ] A taskbar that hides itself, with a maximized window: cat and eyes stay visible. Without one,
      the snow on the ground goes up and down with the taskbar, on each screen.
- [ ] A program that runs as administrator: snow and roaches react to its window within about
      2 seconds.
- [ ] High contrast, another desktop shell, a tablet, or Windows on ARM: fine.

## 6. Finish

- [ ] Click every item in every tray menu and every settings window once.
- [ ] Choose Exit in all six: nothing is left on the desktop, and Task Manager shows none of them.
- [ ] Look for `xsnow-error.txt`, `xantfarm-error.txt` and so on in `%TEMP%`. There should be none.

## 7. The Store packages

Only for the packages from `package-store.ps1`. It needs Developer Mode, which allows apps that are not
from the Store: search for "developer settings" in Settings. Exit the other copies of the toys first.
Copy the folder `dist\store` to the PC, or take it from the artifact `StorePackage` on GitHub, and leave it
there during the test. In PowerShell, in each of its two folders:

```
Add-AppxPackage -Register AppxManifest.xml
```

- [ ] The five remakes are in the Start menu, in a folder "Retro X11 Desktop Toys", and xbirds is there on its
      own as "Desktop Birds". All have sharp icons and run as in the first part. Searching for `xneko` finds it.
- [ ] Tick "Start app when I sign in" in xsnow and xroach. Both are listed as on in Settings, Apps, Startup.
      Sign out and in: xsnow starts right away, xroach about 5 minutes later.
- [ ] Switch xsnow off in Settings, Apps, Startup. It is no longer ticked in its settings. Tick it:
      it says where to switch it on.
- [ ] Tick "Start app when I sign in" in the settings of xbirds, and change the number of birds there. It is listed as "Desktop Birds" in
      Settings, Apps, Startup. Sign out and in: the birds come, as many as you chose.
- [ ] Change something in the settings, exit the toy and start it again: the change is still there.
- [ ] `xsnow -snowflakes 500` in a new command prompt starts xsnow with more snow.
- [ ] `Get-AppxPackage Carsten.RetroX11DesktopToys | Remove-AppxPackage` removes the five remakes, also from the
      Start menu, but not xbirds. The same with `Carsten.DesktopBirds` removes xbirds.

Switch Developer Mode off again afterwards.

## What to report

If all went well, the Windows version, the number of screens and the parts you did are enough.
Otherwise, for each problem:

- the step, what you saw, and the time, so that it can be found in the log
- the top lines of the toy's tray menu, and the note about the icons in its settings, if there is one
- the log files next to the programs, and any `-error.txt` files from `%TEMP%`
- for problems behind the icons: run `behindicons.exe` and add the `report.txt` that it
  writes next to itself. Without options it only looks at the desktop and changes nothing.
