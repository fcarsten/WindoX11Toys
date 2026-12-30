# xbirds: design and plan

Birds live on the desktop. They forage on the ground, perch and preen on windows, cling to window
sides, flock, flee from a bird of prey and come back. Status: the design and
the look are approved, see [sheet.png](sheet.png). All steps of the plan are done.

Unlike the other toys this is not a remake of an X11 program, and the README has to say so.

## Principles

- **Never in the way.** Clicks go through. Birds do not cover what someone is working on. No sound.
- **Calm by default.** Most of the time most birds sit, walk or preen. Flocks and hunts are events.
- **Believable, not exact.** Each kind is recognizable by how it moves, not only by its colours.
- **Cheap.** About the cost of xsnow, and nearly nothing while windows cover the desktop.
- Everything the toys already do applies: energy saver, locked PC, several screens, scaling, saved
  settings, `-delay`, `-exit`, starting at sign-in, drawing behind the desktop icons.

## The birds

| Kind | Company | Where | What sets it apart | Version |
|---|---|---|---|---|
| Sparrow | 3 to 6 | ground, window tops, icons | hops, never walks; restless; the first to flee and to return | 1 |
| Robin | alone | ground, window tops | runs, stops, listens, pulls a worm; chases off other robins | 1 |
| Blackbird | one or two | ground, window tops | hops; the female is brown | 1 |
| Blue tit | 2 or 3 | window tops, icons | small and restless | 1 |
| Pigeon | 2 to 4 | ground, window tops | walks and nods; hard to impress; flies up late, with a clatter of wings | 1 |
| Partridge | mother and chicks | ground only | chicks follow in a line; runs instead of flying, freezes when a buzzard is near | 1 |
| Woodpecker | alone | window sides | lands on a side edge, hitches upward, drums, looks around the corner | 1 |
| Starling | 25 to 60 | air, rests in a row on a window top | flocking and murmuration | 1 |
| Buzzard | alone, at most one | air, highest window top | circles, soars, glides, swoops | 1 |
| Owl, crow, swallows, geese in a V | | | the owl at night, by the clock of the PC | later |

Nine kinds instead of more, because every kind needs its own drawings and habits to be worth it.

The Australian theme (`-theme australia`) is a second set with the same ways of living: the eagle for the buzzard, red-rumped parrots
for the starlings of the flock, a treecreeper for the woodpecker (Australia has none), emus for the partridge, and
thirteen others in between. One of these, the budgerigar, only comes if the user chooses it. It is drawn by the program like the first set, so it is sharp at any size and needs no files. It is
in `Australian.cs`, and its numbers are in `Kind.cs`. See [australia.png](australia.png).

To check the drawings, `sheets\make.ps1` draws a large, labelled sheet with all poses of every bird into [sheets](sheets), or of
some with `sheets\make.ps1 eagle,buzzard`. Run it again after changing a drawing, and with `-Overview` for the two
pictures with all birds, `sheet.png` and `australia.png`. `sheets\compare.ps1` shows the poses that look different from an earlier
version, and `sheets\film.ps1 eagle` draws movements picture by picture and lists where they jump most.

Its magpies (1 September to 15 November) and kookaburras swoop at the pointer as well, under the same rules as the buzzard. Such a
bird gets a `Hunter` for a single swoop, flies off the screen, and is an ordinary bird again when it comes back.

## Behaviour

### One bird

Each bird is in one state, with a few numbers for its temper (boldness, energy, sociability).

    Perched or on the ground:  Stand, LookAround, Preen, Forage, Walk or Hop, Sleep, Cling, Drum
    In the air:                TakeOff, Fly (to a place), Flock, Circle, Glide, Swoop, Land
    Alarmed:                   Alert, Flee, Freeze (partridge)

- What comes next is drawn by lot from a table for the kind and the place. Foraging looks different
  on the ground (peck, pull) and on a window top (peck along the edge); a woodpecker drums instead.
- A bird turns into the wind of its flight: it flaps when climbing, glides when descending, and brakes
  with raised wings before landing. Small birds bound: some flaps, then wings closed.
- Birds on the same edge keep a distance. A bird that finds its place taken looks for another one.

### Places

A place is part of an edge, found anew at every scan of the windows:

- **Ground**: the bottom of each screen, or the top of the taskbar.
- **Window and icon tops**: the visible part, as for xneko.
- **Window sides**: the visible part of the left and right edge, with enough free desktop next to it.

A place counts only if the bird on it would be seen, so nobody perches behind another window. The birds are
drawn below all windows, so windows further back count as well: what matters is that nothing covers the room
above the edge. If a window slowly moves, birds on it ride along; if it jumps or disappears, they fly up.

On a window or an icon a bird sits like on a thin branch or a wire: it faces the viewer, with its tail hanging
down behind the edge. There it looks around, preens, dozes, stretches its wings and shuffles sideways. On the
ground it is seen from the side.

### Watching the pointer

A bird that stands turns its head to the pointer when it comes near: ahead, up, down, over the shoulder, or
straight at the viewer. How near depends on the kind: about 95 pixels for a pigeon, 230 for a sparrow. Very close,
or fast, it becomes an alarm.

### Alarm, scatter, return

| Cause | Who | How strong |
|---|---|---|
| Buzzard swoops | all in sight of it | strongest: the ground clears, the flock closes up, partridge freeze |
| Window opens, closes, moves | birds on it, then those near it | strong |
| Pointer comes very close, at any speed | every bird, at 50 (pigeon) to 80 (sparrow) pixels | strong, and nobody gets used to it |
| Pointer moves fast nearby | birds within a distance that depends on the kind, 85 (pigeon) to 170 (sparrow) pixels | medium: some only hop aside |
| Another bird flees | neighbours, a moment later | weak, fades with the distance, so scatter spreads as a wave |

- First a bird looks up (Alert), then it flees away from the cause to a place out of reach.
- After a repeated alarm of the same sort, birds get used to it, except to a pointer that comes very close. Otherwise dragging a window or drawing
  with the mouse would keep the desktop empty.
- After 5 to 20 calm seconds they return one by one, the boldest first, often to where they were. Some flee
  beyond the edge of the screen and come back from there. Partridge run instead of flying, with the chicks behind.
- A bird that has just landed takes no notice of its neighbours and of a pointer that is not very close for some
  seconds. No bird lands next to the pointer.

### Flock

Starlings follow their seven nearest neighbours, at any distance. They fly like birds and not like fish:

- The speed stays within about 10%. Only a fright, or catching up with the others, makes them faster.
- A bird turns by banking. It rolls at a limited rate, and loses some height in the turn.
- A turn starts with one bird: the first that gets too far from the place above which they stay, or one at the
  tip of the flock. The others copy it from their neighbours a moment later. All fly the same curve, but each in
  its own place, and this bends, folds and thickens the flock.
- Only birds at the edge pull inwards, so the flock has a clear outline but no fixed shape. It is thin, as they
  keep level with their neighbours.
- The place above which they stay drifts slowly, and no wall holds them.
- They fly in three dimensions and are seen from slightly below: what is further away is lower on the screen.
- A diving buzzard splits the flock. The halves fly round it to both sides and meet above and behind it. Birds that
  have lost the flock fly to where its largest group will be.

A visit lasts about a minute, every five to twelve minutes:

1. Small groups come in from outside, one after the other, and join. Starlings that are there already take off and
   join too, but never so many that the desktop is empty.
2. The murmuration, for half a minute or a little more.
3. A few birds drop out, land, and are ordinary starlings from then on. The others fly off the screen, also with
   `-stay`. There, as many stay as have joined, and at most four more than wanted, however many visits there are.

In the air the flock is further away, so its birds are drawn at less than half the size, as far as whole pixels
allow; they come nearer to land.

No bird chooses to fly close to a bird of prey. The flock stays on the other side of the screen and turns back in
time, and single birds wait or fly elsewhere. A buzzard that does not hunt goes away from the flock as well.

### Bird of prey

1. **Circle and climb** in a slowly drifting thermal, hardly flapping. It is seen from the side;
   only while it turns at the ends of the circle it briefly shows its lower side or its back.
2. **Glide** to the next thermal, losing height.
3. **Perch** on the highest window top for a while.
4. **Swoop**, rarely, at a pointer that lies still or at the flock (which always gets away).

The swoop at the pointer needs all of this: the pointer is visible, neither mouse nor keyboard has been used
for 20 seconds, no application has the screen to itself, and the last swoop was some minutes ago. The buzzard
may swoop wherever the pointer is, also over windows. It appears in front of the windows only where none is
near, or from outside the screen if windows cover everything, never out of nothing. It
hovers, folds its wings, dives, and strikes just past the pointer. If the pointer moves in time, it pulls
up and stays, or comes back after a few seconds if windows are in the way; using the keyboard has the same effect. Otherwise it flies off with a lure in its claws, a striped ball with ribbons that is clearly a toy. In the dive it is
seen from above. On the way there it rolls, so that both its lower side and its back show. **The real pointer is
never moved, hidden or clicked.**

### Coming and going

By default birds can leave and enter at the outer edges of the screens, but not between two screens.
Nobody leaves right after coming: a bird of prey stays for at least four minutes, unless it swoops, which it does not
do in the first minute and a half, and others stay for at least one minute.
With `-stay` they turn round before the edge, and the birds present at the start remain.

- There is a wanted number of birds (`-birds`, usual 15). The flock counts separately, as one guest.
- The fewer birds there are, the sooner the next ones come and the later any leave, and the reverse.
  Fixed limits on top: never fewer than a third of the wanted number, never more than one and a half times.
- Family and company come and go together. At most one buzzard, one flock and one partridge family at a time.
- Twelve kinds have a second drawing for the females (`Kind.Female`). Groups of two or more have both, in the share `Kind.Females`: usually half,
  and more for the fairy-wrens, which live as one blue male with brown females.
- Who comes next is drawn by lot, favouring kinds that are not there.
- At the start the first birds come within two seconds, the rest during half a minute.
- Fleeing birds may leave the screen. They count as present until they are back or replaced.

## Drawing

- **Pixel art made by the program** from a jointed model: body, neck, head, wings, tail and legs are shapes that
  are reduced to dots, with five shades per colour, light from the upper left and a dark outline so that birds
  show up on any background (`Painter.cs`). Every kind only has its build, colours and marks (`Figure.cs`), and
  any pose can be drawn, such as another turn of the head. Nothing is copied from elsewhere.
- One dot is 2 screen pixels at 100% scaling and always a whole number of pixels, so it stays crisp. A sparrow
  is about 22 dots long, a pigeon 34, a buzzard 75 wide with open wings.
- About 10 to 16 pictures per kind: stand, look, two of preening, two of foraging, two of walking, four of
  flapping, glide, brake. The buzzard also has circling (eight directions) and swooping.

### Which layer

| | Below the windows (as xsnow) | In front (as xneko) |
|---|---|---|
| Used for | everything except the swoop | only the buzzard, only during a swoop at the pointer |
| Why | flying birds pass behind windows; nobody is disturbed; one layer for any number of birds | the pointer is usually over a window |

The birds still seem to stand on windows, since the desktop is visible above the edge.

## Structure

    common/Ledge.cs     moved from xneko, shared by both
    xbirds/Side.cs      the sides of windows, for the woodpecker
    xbirds/Program.cs, Options.cs
    xbirds/Aviary.cs    the toy: LayerToy, one world for all screens, tray menu
    xbirds/World.cs     places, birds, alarm; knows nothing about Windows or drawing
    xbirds/Bird.cs      states and flight of one bird
    xbirds/Kind.cs      the numbers and habits of each kind, as tables
    xbirds/Flock.cs     starlings
    xbirds/Hunter.cs    flies the bird of prey
    xbirds/Prowl.cs     what it needs to know about the world, and how it frightens the others
    xbirds/Lure.cs      the toy that it carries off
    xbirds/Alarm.cs     what frightens birds, and how they get used to it
    xbirds/Visitors.cs  who comes and goes
    xbirds/Painter.cs, Figure.cs, Australian.cs, BirdArt.cs      the drawings
    xbirds/SheetArt.cs  drawings from a file
    xbirds/Theme.cs, ThemeExport.cs      reads and writes themes
    xbirds/Swoop.cs     the small window in front of the others

- `World` gets the time step, the random numbers, the windows and the pointer from outside. So hours can
  be simulated in seconds in tests, with the same result every time.
- `common/LayerToy.cs` gets a way to draw less often, for when no bird is flying.
- Code from xsnow is not reused, because it is under the GPL and xbirds is to be under the MIT License.

## Options and menu

| Option | Meaning | Usual |
|---|---|---|
| `-birds n` | wanted number, without the flock | 15 |
| `-stay` | birds neither leave nor enter | off |
| `-without list` | kinds that do not come, for example `partridge,buzzard` | none |
| `-flock n` | size of the flock, 0 for none | 40 |
| `-theme australia` | the Australian birds | |
| `-theme folder` | other birds, see [GRAPHICS.md](GRAPHICS.md) | the European ones |
| `-exporttheme folder` | save the European or Australian birds as a theme | |
| `-size x` | 1 is the usual size | 1 |
| `-dither` | a pattern of dots between the shades of the built-in birds | off |
| `-noswoop` | no bird swoops at the mouse pointer | off |
| `-noflockswoop` | the buzzard does not swoop at the flock | off |
| `-debug` | more in the tray menu, for trying things out | off |

Tray menu: pause; "Replace all birds"; number (few, some, many, very many); theme; "Settings..."; exit. With `-debug` also
"Send in the buzzard" and "Start a murmuration", to see them without waiting, and why it does not draw behind the icons.

Settings window (`common/SettingsDialog.cs`): number, size of the flock, size, each kind on or off; "Birds can leave";
"Buzzard swoops mouse pointer"; "Birds of prey swoop flocks"; "Dithered shading"; "Birds stay behind desktop icons"; energy saver and
sign-in. The menu does things, the window is for what one sets once.

## Risks

| Risk | Answer |
|---|---|
| The drawings are the largest part and decide whether people like it | drawings first, on one sheet, approved before the behaviour is built |
| Birds scattered over a large screen mean redrawing much of it | only the changed places are drawn and sent, as small rectangles (`common/Patches.cs`), to a picture on the graphics card, which copies the area around them to the window (`common/Compositor.cs`). Sending one rectangle around all birds took up to 640 MB, because the graphics driver keeps copies. Now, on two screens of 2560 x 1440: about 150 MB and 2% of one processor core, and xsnow 170 MB and 4%. Count processor cycles to measure this: the usual processor time is several times too high for a program that wakes with the timer |
| Constant alarm while someone works | birds get used to it |
| The swoop annoys | needs 20 idle seconds, rare, `-noswoop`, one click in the settings |
| Several rules together lead to an empty or a crowded desktop | simulate a day in the test and check the numbers |

`PRIVACY.md` must mention that xbirds looks at where the pointer is and how long ago the last input was, not
what it was.

## Ideas for later

- **Nests.** Ground birds such as the partridge build a nest on the ground, lay eggs and raise their young. They do not
  leave the screen until the young have left the nest. Only on the ground, never on windows, so that nobody
  destroys a nest by closing a window. The buzzard leaves nests alone.
- Owl at night, crows, swallows, geese flying in a V. The selection of birds may change as we go.

## Plan

Each step ends with something to look at, and with checks that run without touching the desktop.

1. **Drawings and technique.** Done: sheet with all kinds and pictures, and a first version with birds that
   arrive, fly, land, walk, peck, preen and watch the pointer, all on the ground. Added after the review: birds on an edge seen from the front, and the buzzard from
   above, with half and fully closed wings and in every phase of a roll.
2. **Life on edges.** Done: birds land and live on windows and icons, keep their distance, and ride along with
   a window. `Ledge` is now in `common`, and finds the same for xneko as before.
3. **Alarm and return, coming and going**, `-stay`. Done, except for the alarm by the buzzard, which belongs to
   step 5. In simulated days with 1 to 60 birds the number stayed within the limits.
4. **Woodpecker and flock**, with murmuration. Done, with `-flock n` and "Start a murmuration" in the menu, now only with `-debug`. The
   buzzard splitting the flock belongs to step 5.
5. **Buzzard**, with circling, gliding, perching, swooping at the flock and at the pointer. Done, with `-noswoop`,
   `-noflockswoop`, and "Buzzard swoops mouse pointer" and "Birds of prey swoop flocks" in the settings. "Send in the buzzard" is in the menu with `-debug`.
   Added after it: themes, which add, replace and remove species, see [GRAPHICS.md](GRAPHICS.md).
6. **Finish.** Done. Options, menu, icon, README, privacy policy, TESTING.md, build and package scripts, tests with
   several screens and scalings.

xbirds is part of version 1.2.1. In the Microsoft Store it is a product of its own, Desktop Birds, because it is not a remake.
