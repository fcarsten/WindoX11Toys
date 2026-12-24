# Test for drawing behind the desktop icons

This began as a prototype. The code is now in `common` and used by xsnow and xantfarm.
What is left here is a program to test it, with a simple picture and a report.
It attaches a window to the desktop of Windows Explorer, which is undocumented, so run it with
`-attach` first on a PC where a frozen or restarted desktop does no harm.

    behindicons                       only looks at the desktop, changes nothing
    behindicons -attach -seconds 60   draws a test picture behind the icons for a minute

Both write what they find to `report.txt` next to the program.

## How it works

1. It looks at the desktop window. Since Windows 11 24H2 this holds a window with the icons
   and, behind that, one with the wallpaper. If anything is different, it stays away.
   On one PC with 25H2 the one for the wallpaper was missing, and without it nothing of ours
   appeared. With `-attach` it then asks Explorer to make it, by sending the undocumented message
   0x052C to the desktop window, as live wallpaper programs do. It does so once, and not in
   the first 20 seconds after Explorer has started. The window stays until Explorer restarts.
2. It adds a window of its own between the two, which lets clicks through.
3. It draws with DirectComposition, which is documented. The method that the toys use
   (`UpdateLayeredWindow`) reports success there, but nothing appears.
4. It checks four times a second that its window is still there, in the right place and order.
   It also looks up a few points on the screen to see if the picture is there.
5. If something stays wrong for 3 seconds, it removes its window and tries again. It gives up
   after three such problems, or after 1 to 30 tries, depending on the problem. The toys then
   draw in front of the icons. If the desktop is gone, it waits for it.

Windows ties the input of our window to that of the desktop, so if our program froze, the
desktop could freeze too. The window therefore has a thread of its own, and if that does not
respond for about 5 seconds, the program ends itself, which removes the window.

## What has been tested

- With `standin`, a small window that is built like the desktop, using xsnow and xantfarm: both
  at once, transparency, icon in front, clean removal, wrong order, wallpaper window replaced,
  wallpaper window missing and made on request or not at all, unknown window, desktop frozen for 3 seconds, desktop gone and back, old layout, a picture that
  does not appear, program frozen for 8 seconds, and our own thread stuck.
- On a real desktop, on one PC with one screen: an earlier version of this program, and the toys.
- On a second PC, with 25H2 and one screen, where the window with the wallpaper was missing: Explorer
  made it when asked, and the picture appeared. That was a run of 20 seconds.

## To do on a PC that is not essential

Copy `behindicons.exe` to it. Save your work there first. If the desktop stops responding, end
`behindicons.exe` in Task Manager (Ctrl+Shift+Esc), and if that is not enough, restart
"Windows Explorer" there.

1. Run `behindicons`. Go on only if it says "the desktop is as expected", or that
   the window with the wallpaper is missing.
2. Run `behindicons -attach -seconds 20` with some of the desktop visible. Expected: brown ground,
   blue water that the wallpaper shines through and an orange ball, all **behind** the icons.
   The report ends with "RESULT: works", and the picture goes away.
3. Run it again with `-seconds 600` and try, keeping an eye on the picture:
   - select, drag and open icons, draw a selection frame, right-click the desktop
   - Win+D twice, Win+Tab, another virtual desktop
   - change the wallpaper, a wallpaper slide show, switch the icons off and on
   - lock and unlock, display off and on
   - restart "Windows Explorer" in Task Manager
   - with two screens: is it on both? Unplug one
   - end `behindicons.exe` in Task Manager: the picture must go and the desktop still work
4. Sign out while it is running. Nothing should hold that up.
5. Keep `report.txt` of each run; it is overwritten by the next one.

## Build

    powershell -ExecutionPolicy Bypass -File build.ps1

Add `-StandIn` to build the stand-in as well. It prints a number; pass that to
`behindicons -attach -standin <number>`.
