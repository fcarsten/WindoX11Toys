# TODO

## Tests for a PC that is not essential

These change or disturb the whole system, so they have not been run on the main development
PC. So far each was only simulated inside a test program, or not tested at all.

| Test | What should happen |
|---|---|
| End `explorer.exe` in Task Manager and start it again, with each toy running | xroach, xsnow and xantfarm are back above the desktop a few seconds after Explorer; tray icons return |
| Leave Explorer ended for more than 10 seconds | The three stay below all windows, the tray menu (once back) shows no error, all is normal after Explorer is back |
| Lock and unlock with Win+L | No CPU use while locked; everything goes on within a second of unlocking |
| Let the display turn off, and wake it | The same |
| Sleep and hibernate | The same; `-delay` does not count the time asleep |
| Switch energy saver on and off, on battery and plugged in | Toys stand still and the tray menu says so; "Rest while energy saver is on" turns that off |
| Switch to another user and back; connect with Remote Desktop | Toys stop for the user who is away, and go on when that user is back |
| Real full-screen game (exclusive and borderless), video, slide show, each with two screens | xneko and xeyes hide only on that screen; the cat comes out when the pointer goes to the other one |
| Taskbar that hides itself, with a maximized window | xneko and xeyes stay visible |
| Unplug and reconnect a screen; change resolution and scaling | Toys rearrange themselves; each screen gets its old ant farm back |
| Sign out, sign in and restart with "Start when I sign in" ticked | No delay, no error message, toys start |
| Virtual desktops, tablet mode, high contrast | No toy in front of an application |
| Another desktop shell, or a live wallpaper program at the same time | Toys are visible or stay away, without flicker |
| Move a window that runs as administrator, with roaches under it and snow on it | The toys react within about 2 seconds, and faster after that |
| Windows on ARM, and a PC that never had these programs | They start and behave the same |

Also to be clicked through by hand: every tray menu item of every toy.

## Ideas

- Draw xsnow and xantfarm behind the desktop icons, as an option. It needs undocumented
  features, so it must check that it works and otherwise go back to the present method. The
  prototype attaches a window to Explorer, so try it on a PC that is not essential.

## Before publishing

- Sign the programs, or explain the warning that Windows shows for unsigned downloads.
