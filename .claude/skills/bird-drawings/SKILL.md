---
name: bird-drawings
description: Change, fix or add the drawing or the movement of a bird in xbirds, and check it on the sheets. Use it for anything about how a bird looks, such as its beak, legs, colours or neck, how it sleeps, lands or flies, and for a new kind of bird.
---

# Drawing birds

The program draws every bird itself. A small change in one place shows in many poses, and shared code shows in all
birds. So the work is: change, compare, look, repeat.

## Where things are

| File in `xbirds` | What it has |
|---|---|
| `Figure.cs` | `Figure`, the base of all birds with colours, sizes and marks, and the European birds |
| `Australian.cs` | the Australian birds |
| `BirdArt.cs` | the poses, and the body, wings, legs and heads that all birds share |
| `Painter.cs` | shapes, shading, outline and dithering |
| `Kind.cs` | size, speed and habits of each kind |
| `Bird.cs`, `Flock.cs`, `Hunter.cs` | which pose is shown when |

Prefer a value or an override in the class of the bird to a special case in `BirdArt.cs`.

## Steps

1. **See what is wrong.** Look at the sheet in `xbirds/sheets/<bird>.png`. The name under each picture is the pose. Find out
   whether other poses, the female or other birds have the same problem.
2. **Change the code.** C# 5 only. Draw from scratch: no pictures or shapes from elsewhere. Facts about what
   a bird looks like are fine.
3. **Compare** with the last commit, which has to be all birds after a change to shared code:
   `.\xbirds\sheets\compare.ps1 eagle`, or without a name for all of them. Look at `dist\tools\compare.png`: only the poses that should
   have changed may be in it. Nothing should be cut off, float or stick out.
4. **Look at the size on the desktop** too: `.\xbirds\sheets\compare.ps1 eagle -Size 1`, and `-Size 2`. A detail that
   works on the large sheet can be a stray dot there.
5. **Look at movements**, if the change can be seen in them: `.\xbirds\sheets\film.ps1 eagle`. Look at the `-moves`, `-ground` and `-window`
   pictures in `dist\tools`. Head, body and feet should not jump from one picture to the next. Large numbers in the list are
   normal when a bird takes off, lands or beats its wings; compare them with a similar bird.
6. **Run the tests:** `.\tests\run.ps1`. They also export and load all pictures as a theme.
7. **Draw the pictures in the project again:** `.\xbirds\sheets\make.ps1 eagle` with all birds that changed, and
   `.\xbirds\sheets\make.ps1 -Overview`. Look at them once more.
8. **Build:** `bin\xbirds.exe -exit`, `.\build.ps1 xbirds`, and start it again if it was running.

Show the user the sheet, and say which other birds or poses changed as well.

## A new kind of bird

It also needs an entry in `Kind.cs`, and to be in the lists of `xbirds/README.md`, `xbirds/GRAPHICS.md`, `xbirds/DESIGN.md` and
`store/listing-xbirds.md`. A European bird has to be added to the list in `sheets/Overview.cs`.

## The robin

It is also the icon of the program and the logo in the Store. After a change to it, or to shared code that changes how it stands, build xbirds,
run these, and build it again:

```
powershell -ExecutionPolicy Bypass -File store\make-icons.ps1 -Out . -Ico
powershell -ExecutionPolicy Bypass -File store\make-icons.ps1 -Out store -Logo
```
