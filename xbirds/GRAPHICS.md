# Bird themes for xbirds

How to give xbirds other birds: other drawings, other species, or a whole new set. You need a program that draws or
makes PNG files, and a text editor. This describes format 1.

## In short

A theme is a folder. Each kind of bird in it has two files with the same name:

    seaside/
        theme.txt       about the theme, and which built-in birds stay
        gull.png        all pictures of the gull, in a grid
        gull.txt        how the grid is laid out, and what the gull is like
        tern.png
        tern.txt
        ...

If the females look different, there is a third file, for example `gull-female.png`, see [Males and females](#males-and-females).

Start from the birds that are there:

1. Run `xbirds -exporttheme my-birds`, or choose "Bird theme", "Save as a theme to change..." in the tray menu.
   To start from the Australian birds, choose those first, or add `-theme australia`.
2. Change the files.
3. Run `xbirds -theme my-birds`, or choose "Bird theme", "From a folder...". After every change choose "Reload".

If a file has a mistake, xbirds leaves out that bird and says what is wrong: in a message, and at the top of the tray menu.

## Which birds there are

- **Add** a kind: put its two files into the folder. The name of the files is the name of the bird. It may have the letters
  a to z, digits and hyphens.
- **Replace** a built-in kind: use its name for the files.
- **Remove** built-in kinds: say in `theme.txt` which ones stay.

The European kinds are `sparrow`, `robin`, `blackbird`, `blue-tit`, `pigeon`, `starling`, `woodpecker`, `partridge`, `chick` and `buzzard`. The Australian
kinds are `fairy-wren`, `noisy-miner`, `magpie`, `kookaburra`, `cockatoo`, `galah`, `gang-gang`, `king-parrot`, `rosella`, `eastern-rosella`, `lorikeet`, `red-rumped-parrot`, `budgerigar`,
`treecreeper`, `ibis`, `emu`, `emu-chick` and `eagle`. All of them are built in. A theme can have any
number of each type, also none. Without a bird like the buzzard nothing swoops, and without a kind that has `flocks = yes` there
is no large flock.

    # theme.txt
    name    = Seaside
    author  = Jo Example
    license = CC BY 4.0
    builtin = none

`builtin` says which built-in birds come as well: `europe`, `australia`, `none`, or a list such as `sparrow, robin, emu` or
`europe, emu`. The `budgerigar` comes with `australia` too, but only if the user ticks it in "Kinds of birds". Name it as well to have it from the
start: `australia, budgerigar`. Without the entry, or without `theme.txt`, `europe` applies. `all` means the same as `europe`.

A folder that is itself called `australia` or `europe` needs a path: `xbirds -theme .\australia`.

## What a bird is like

Every bird is **like** one of the built-in ones and does what that one does. An entry that is missing has the value of that one.

| `like` | How it lives |
|---|---|
| `sparrow`, `robin`, `pigeon`, `starling`, and all others | On the ground, on windows and on icons. They differ only in the numbers below. |
| `woodpecker`, `treecreeper`, `gang-gang` | The same, but mostly on the sides of windows, where it climbs and drums. |
| `partridge`, `emu` | On the ground only. It cannot fly, runs from danger, and may have young. |
| `chick`, `emu-chick` | Follows a bird like the partridge, and comes only with it. |
| `buzzard`, `eagle` | Circles, perches high up, and swoops at the flock and the mouse pointer. There is never more than one bird like this at a time. |

    # ostrich.txt
    format  = 1
    like    = partridge
    young   = ostrich-chick
    chicks  = 6
    group   = 1 2
    pace    = 60
    stride  = 50
    room    = 40
    cell    = 80 88
    anchor  = 36 80
    rows    = stand, walk, peck, preen, crouch

### The drawings

| Entry | Meaning |
|---|---|
| `format` | Always 1. |
| `like` | See above. Only a file with the name of a built-in bird can do without. |
| `cell` | Width and height of a cell in pixels, 4 to 256 each. |
| `anchor` | The point in the cell that xbirds puts at the place of the bird, see below. |
| `anchor.fly` | Another anchor for one row, here `fly`. |
| `detail` | How many pixels of the file make one dot, 1 to 4. Usually 1, see "Size". |
| `rows` | The names of the rows, from top to bottom, in any order. |
| `author`, `license` | Who made it, and what others may do with it. |

### Its habits

Lengths are in pixels on a screen at 100% scaling. An exported theme has the values of the built-in birds.

| Entry | Values | Meaning |
|---|---|---|
| `share` | 0 to 100 | How often it comes, compared with the others. With 0 it does not come by itself. |
| `single` | yes, no | Whether there is only one, or one group, at a time. |
| `group` | two numbers, 1 to 20 | The smallest and the largest number that come together. |
| `females` | 0 to 1 | How many of them are female. Only matters if they look different, see below. |
| `optional` | yes, no | Whether it stays away until the user ticks it in "Kinds of birds". Without the entry it is no. |
| `flocks` | yes, no | Whether it also comes as the large flock. If several kinds do, they take turns by chance. Not for birds like the partridge or the buzzard. |
| `young`, `chicks` | a name or `none`; 1 to 10 | Which bird follows it, and how many. The young bird must be like the chick. Only for birds like the partridge. |
| `speed` | 50 to 1000 | In the air, per second. Birds like the buzzard use it only to land. |
| `beat` | 0.5 to 30 | Beats of the wings per second. |
| `bounds` | yes, no | Whether it closes its wings now and then as it flies. |
| `pace` | 5 to 400 | On the ground, per second. |
| `stride` | 4 to 400 | How far it gets with one round of `walk`. If the feet seem to slide, change this. |
| `hops` | yes, no | Whether it hops instead of walking. |
| `sides` | 0 to 1 | For birds like the woodpecker: how likely it lands on the side of a window. |
| `taps` | 1 to 30 | For birds like the woodpecker: how often it taps there, per second. |
| `swoops` | yes, no | Whether it swoops at a mouse pointer that lies still now and then. Birds like the buzzard do so anyway. Not for birds like the partridge. |
| `season` | two days, or `always` | When it swoops, for example `09-01 11-15` for 1 September to 15 November. The second day may be in the next year. |
| `takes` | `nothing`, `lure`, `sausage` | What it carries off then. |
| `perches` | 0 to 1 | How likely it lands on a window or an icon rather than on the ground. |
| `notice` | 0 to 600 | How near the pointer has to be until it looks at it. |
| `shy` | 0 to 600 | How near a fast pointer may come. |
| `close` | 0 to 300 | How near any pointer may come. |
| `room` | 4 to 150 | How much room it keeps to each side, about half its width. |

The text is UTF-8. Lines that start with `#` are comments. Lists have commas or blanks in between, and decimal numbers a point.
To change only the habits of a built-in bird, leave out the picture, `cell`, `anchor` and `rows`.

## Males and females

A bird can have a second picture for the females. It has the name of the bird and `-female`, for example `sparrow-female.png`, and no text
file of its own.

- It has the same `cell`, `anchor`, `detail` and `rows` as the first picture. The number of frames in a row may differ.
- `females` says how many there are: 0.5 for as many as males, 0.7 for more of them. Without the entry it is 0.5, or the value of the bird that
  it is like. A group of two or more always has some of both, unless the value is 0 or 1.
- Without the second picture all birds look like the first one. So if you replace a built-in bird, give it both pictures or only one.
- In an exported theme these birds have one: `sparrow`, `blackbird`, `woodpecker`, `partridge`, `fairy-wren`, `magpie`, `cockatoo`, `galah`, `gang-gang`,
  `king-parrot`, `red-rumped-parrot`, `budgerigar` and `treecreeper`.

## Rows that are missing

- A bird with the **name of a built-in one** uses the built-in drawing for them. So you can try a single row, such as a new
  wing beat.
- A **new** bird uses the most similar of its own rows, for example `stand` instead of `preen`. It needs at least `stand`,
  and `fly` if it can fly, `cling` if it is like the woodpecker, and `soar-above` if it is like the buzzard.

## The picture file

- PNG with transparency, 32 bits per pixel, at most 4096 x 4096 pixels.
- No gaps between the cells and no margin around the grid. The width and the height of the file are
  multiples of the cell size.
- The background is fully transparent. No background colour, grid lines, labels or shadows.
- Every row is one animation, and its frames run from left to right.
- Every bird **faces right**. xbirds mirrors the pictures for the other direction.
- Rows may have different numbers of frames. Leave the cells after the last frame empty.
- Nothing may reach beyond its cell.

## The anchor

`anchor = 22 26` means 22 pixels from the left and 26 from the top. So the rows of pixels 0 to 25 are above
that point, and row 26 is the first one below it. What belongs there depends on the row:

| Rows | What is at the anchor |
|---|---|
| On the ground | The ground between the feet. The soles touch it from above. |
| On an edge, from the front | The middle of the edge on which the bird sits. The feet touch it from above. The tail may hang down below it. |
| On the side of a window | The edge of the window, at the height of the feet. The window is to the **right** of the anchor, and the bird is to the left of it, with its head up. |
| In the air, from above and from below | The middle of the body, without the head, the wings and the tail. It has to stay still while the wings beat, or the bird will shake. |

## Size

The built-in birds are drawn in dots, and one dot is 2 x 2 pixels on a screen at 100% scaling. With `detail = 1`
one pixel of the file is one dot. This is the usual way for pixel art.

For finer drawings use `detail = 2`. Then two pixels of the file make one dot, everything in the file is twice as
large, and at 100% scaling the screen shows the file pixel by pixel. `cell` and `anchor` always count pixels of the file.

A new bird may have any size that fits into a cell. Birds like the buzzard should stay within 58 dots of the anchor in every
direction, because the window for their swoop is not larger.

This is how much room the built-in birds need around the anchor, in dots, over all their rows. It helps
to draw birds that fit together.

| Kind | Left | Right | Above | Below | A cell that fits | Its anchor |
|---|---|---|---|---|---|---|
| sparrow | 14 | 17 | 19 | 14 | 48 48 | 22 26 |
| robin | 14 | 17 | 22 | 12 | 48 48 | 22 26 |
| blackbird | 17 | 19 | 22 | 17 | 48 48 | 22 26 |
| blue-tit | 13 | 16 | 18 | 11 | 48 48 | 22 26 |
| starling | 14 | 17 | 20 | 13 | 48 48 | 22 26 |
| woodpecker | 17 | 21 | 22 | 17 | 48 48 | 22 26 |
| pigeon | 22 | 22 | 28 | 22 | 56 60 | 26 32 |
| partridge | 13 | 18 | 24 | 0 | 48 48 | 22 36 |
| chick | 6 | 12 | 14 | 1 | 32 32 | 12 20 |
| buzzard | 29 | 29 | 37 | 30 | 72 80 | 34 42 |

Birds of the large flock are half as large in the air. They should still look like birds then.

## The rows

**Any** means 1 to 16 frames, spread evenly over the movement; the number in brackets is what the built-in birds use.
The other rows have the frames that are listed, in that order. If the last ones are missing,
xbirds shows another one of the row.

### On the ground, from the side: all birds

| Row | Frames | What it shows |
|---|---|---|
| `stand` | 6 | The bird stands. Only the head differs: ahead, up, down, at the viewer, back over the shoulder, back and up. |
| `walk` | any (4; 12 for the ibis and the emu, 8 for its chicks) | One full cycle, both feet. The bird stays in place in the cell. Not used with `hops = yes`: then it changes between `crouch` in the air and `stand`. |
| `peck` | 2 | Head low and looking, beak on the ground. On the way there and back it shows the third frame of `stand`, which looks down. |
| `preen` | any (2) | Cleans its feathers, with the head turned back. |
| `crouch` | 1 | Ducks, before it takes off. Birds like the partridge and the chick also freeze like this. |

### On an edge, from the front: all birds that fly

The bird sits on a window as on a wire and faces the viewer.

| Row | Frames | What it shows |
|---|---|---|
| `perch` | 4 | The bird sits. Only the head differs: to the right, up, down, at the viewer. |
| `shuffle` | 2 | A small step sideways: legs together, legs apart. |
| `groom` | any (2) | Cleans its feathers. |
| `doze` | 1 | Sleeps, fluffed up. |
| `flutter` | 2 | Wings raised, wings spread. For taking off, landing and stretching. |

### On the side of a window: birds like the woodpecker

| Row | Frames | What it shows |
|---|---|---|
| `cling` | 6 | Clings upright, with the same six positions of the head as in `stand`. |
| `tap` | 1 | The same, with the beak at the wood. xbirds changes between this and `cling` to drum and to climb. |

### In the air, from the side: all birds that fly

Draw the bird flying level. xbirds tilts it for climbing and descending, in steps of 15 degrees up to 45.

| Row | Frames | What it shows |
|---|---|---|
| `fly` | any (6) | One full beat, starting with the wings raised. The way down should take about half of the frames. |
| `glide` | 1 | Wings open and still. |
| `bound` | 1 | Wings closed. Only used with `bounds = yes`. |
| `brake` | 2 | Body upright, wings raised, feet forward, just before landing on the ground: wings high, wings lower. |
| `strike` | 1 | Only birds like the buzzard: reaches forward and down with open claws. |

### From above and from below: birds like the buzzard

One frame each, with the **head to the right**, and one wing up and one down in the picture. xbirds turns them into all 16
directions, and makes the wings narrower to show a roll. So the two halves should be symmetrical, with light that comes from
straight above.

| Row | Wings |
|---|---|
| `soar-above`, `soar-below` | Fully open. |
| `tuck-above`, `tuck-below` | Half closed, tips pointing back. |
| `dive-above`, `dive-below` | Closed against the body. |

The buzzard carries a toy lure, which xbirds draws. In `strike` the claws should be about 11 dots right of the anchor and
10 dots below it. In `fly` the lure hangs 5 dots below the anchor.

## Style

So that new birds go with the built-in ones:

- Light from the upper left. Mirrored birds are lit from the right, and that is not noticeable.
- A dark outline of one dot, but not pure black. The desktop can have any colour, so a bird without an outline may
  disappear.
- Few colours: about five shades each for the outline, shadow, middle, light and highlight of every part.
- Hard edges with `detail = 1`: pixels are either opaque or fully transparent.
- The same colours and the same body size in all rows. Otherwise the bird seems to change when it lands.

## With other tools

- **Pixel art editors:** export a sheet with a fixed grid and one row per animation, without trimming, padding or merging of
  equal frames.
- **3D programs:** render from the side, the front and above with the same scale and light and without perspective. Reduce the result to the cell
  size without smoothing, or use `detail = 2` to 4.
- **Image generators:** these seldom keep to a grid, to a size or to the same bird. Use them for single frames, and
  then cut out, scale and align the frames in an editor.

## Before you share it

- After "Reload" there is no message about a mistake.
- The size of the file fits the size of the cells, and `rows` lists every row.
- Playing a row in an editor, the feet or the body stay at the anchor.
- The bird can be seen on white, on black and on a photo.
- You may pass it on. For graphics to become part of xbirds, they need a license that allows changes and commercial use, such as
  CC0, CC BY or MIT, and that includes everything they were made from.
