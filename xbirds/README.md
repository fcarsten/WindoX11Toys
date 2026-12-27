# xbirds

Birds live on your desktop. They peck about on the ground, sit on your windows and icons like on a wire,
preen, doze and look at the mouse pointer. Come too close, and they fly off. After a while they are back.

Unlike the other toys here, this is **not a remake** of an X11 program. It is new, in the same spirit.

## European birds

These come if you do not choose others.

![The European birds in all their poses](sheet.png)

- **Sparrows** hop about in small groups and are the first to flee. A **robin** runs, stops and pecks.
  **Pigeons** do not let much disturb them.
- **Blackbirds** hop about on the ground. **Blue tits** come in twos and threes, mostly to your windows and icons.
- A **woodpecker** climbs up the sides of your windows and drums.
- A **grey partridge** walks past with the chicks in a line behind.
- **Starlings** sit around in small groups. Now and then they gather in a large flock, which wheels through the sky and flies off. A few of them stay.
- A **common buzzard** circles, and perches on your highest window. At times it swoops: at the flock, which always gets
  away, or at a mouse pointer that lies still. There it picks up a toy lure. No bird is ever caught.

Where males and females look different, both come, usually in mixed groups. The female sparrow has no black bib, the female blackbird is
brown, the female woodpecker has no red on the head, and the female partridge has a paler face.

## Run

Double-click `bin\xbirds.exe`, or start it with options:

    bin\xbirds -birds 30 -without buzzard

| Option | Meaning | Default |
|---|---|---|
| `-birds n` | about how many birds, 1 to 200, without the large flock | 15 |
| `-stay` | the birds stay on the screen, and no others come | off |
| `-without list` | kinds that do not come, for example `partridge,buzzard` | |
| `-with list` | kinds that only come if you choose them: `budgerigar`, one of the [Australian birds](#australian-birds) | |
| `-flock n` | birds in the large flock, up to 200, 0 for none | 40 |
| `-noswoop` | no bird swoops at the mouse pointer | off |
| `-noflockswoop` | the buzzard does not swoop at the flock | off |
| `-size x` | scale of everything, 0.5 to 4 | 1.0 |
| `-dither` | draw the built-in birds with a pattern of dots where two shades meet | off |
| `-theme australia` | [Australian birds](#australian-birds), or `europe` for the [European ones](#european-birds) | `europe` |
| `-theme folder` | birds of your own, see [below](#other-birds) | |
| `-exporttheme folder` | save the birds in this folder, to draw others; with `-theme australia` the Australian ones | |
| `-infront` | draw in front of the desktop icons, not [behind them](../README.md#behind-the-desktop-icons) | |
| `-delay min` | minutes to wait before the birds come | 0 |
| `-debug` | more in the tray menu, for trying things out, see below | off |
| `-log file` | log once a second which windows it sees | off |
| `-exit` | stop the running xbirds | |

You can change most of these while it runs. The tray menu has the number and the theme, and "Replace all birds" starts
again with new ones. "Settings..." opens a window with the rest. What you change there is in force at once.

With `-debug`, the tray menu also has "Start a murmuration" and "Send in the buzzard", which show you the flock and the
buzzard without waiting, and says so if it cannot draw behind the desktop icons. After "Send in the buzzard", leave the mouse
alone for a few seconds.

Starting at sign-in, stopping and building work the same for all the toys and are described
in the [main README](../README.md).

## The buzzard and the mouse pointer

- It swoops only if neither mouse nor keyboard has been used for 20 seconds, and not again for some minutes. It never does so
  while a program has the screen to itself, such as a game, a video or a presentation.
- This is the only time that a bird is in front of your windows. Clicks go through it.
- If you use the mouse or the keyboard, it pulls up and leaves.
- It never moves, hides or clicks the real pointer.

If you do not like it, untick "Buzzard swoops mouse pointer" in the settings. With the Australian birds it is called "Birds swoop
mouse pointer", because magpies and kookaburras do it as well. The same rules apply to them.

## Australian birds

Choose "Bird theme", "Australian birds" in the tray menu, or start xbirds with `-theme australia`.

![The birds of the Australian theme](australia.png)

The folder [sheets](sheets) has a large picture of each bird, European and Australian, with all its poses.

- **Emus** stride past with their striped chicks. **Magpies** and **white ibises** walk about on the ground, and **superb fairy-wrens** hop there.
- **Kookaburras**, **gang-gang cockatoos** and **rainbow lorikeets** prefer your windows and icons. **Noisy miners**, **king parrots** and
  **crimson rosellas** like both, as do **eastern rosellas**, **sulphur-crested cockatoos** and **galahs**.
- A **white-throated treecreeper** climbs up the sides of your windows. Gang-gangs cling there at times too, to look for grubs.
- **Red-rumped parrots** gather in the large flock, and a few of them stay.
- **Budgerigars** do the same, but only if you want them: tick "Budgerigar" under "Kinds of birds" in the settings, or start xbirds with
  `-theme australia -with budgerigar`. In the wild they are birds of the dry inland. For budgerigars only, untick "Red-rumped Parrot".
- A blue male **fairy-wren** comes with one or more brown females. Female **king parrots** have a green head, female **gang-gangs** a grey one,
  female **red-rumped parrots** are olive without any red, and female **magpies** have a grey nape.
  The differences are smaller for the cockatoo and the galah (reddish eyes), the treecreeper (an orange spot on the cheek) and the
  budgerigar (brown above the beak instead of blue).
- A **wedge-tailed eagle** does what the buzzard does otherwise. The options with "swoop" in their name apply to it as well.
- **Magpies swoop** at a mouse pointer that lies still from September to mid-November, when they defend their nests. They always leave
  empty-handed. **Kookaburras** do so all year, and fly off with a sausage. With `-debug`, "Send in the magpie" and
  "Send in the kookaburra" in the tray menu show it at any time. Then leave the mouse alone for a few seconds.

## Shading

The birds have flat shades with hard edges. Tick "Dithered shading" in the settings to mix the shades in a pattern of dots where they
meet, as old games did. It is easiest to see on large birds and with a larger `-size`. Birds from picture files stay as they were drawn.

## Other birds

xbirds can load other birds from a folder: other drawings for the birds that it has, or whole new species with habits of
their own. [GRAPHICS.md](GRAPHICS.md) describes how to make such a theme.

- "Bird theme" in the tray menu loads one. It also saves the European or the Australian birds as one to start from.
- "Kinds of birds" in the settings switches single kinds on and off, also those of a theme.

## Known limits

- Birds are below your windows, so you see them only where the desktop is free. If windows cover everything, they pause.
- They can take 2 seconds to notice when icons are moved by something other than you.
- Birds that want to land on a window need room above it. Nobody sits on a maximized window.
