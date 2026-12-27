# Tests

```
.\tests\run.ps1                      all tests, about 10 seconds
.\tests\run.ps1 swoop-magpie,mix     only these; a part of a name is enough
.\tests\run.ps1 -Seed 5              the same tests with other birds, windows and mouse movements
.\tests\run.ps1 -List                the names of all tests
```

The script builds the tests with the compiler that comes with Windows. Nothing appears on the desktop, no settings are
changed, and toys that are running are left alone. GitHub runs all tests on every push.

**Only xbirds has tests so far.** The other toys have to be tried by hand, see [TESTING.md](../TESTING.md). What depends on real
windows, screens and the desktop also has to be tried by hand for xbirds.

| File in `xbirds` | What it tests |
|---|---|
| `LifeTests.cs` | hours with a user who moves the mouse and windows: number of birds, places to land, flocks, menu, which kinds come |
| `SwoopTests.cs` | birds that swoop at the mouse pointer or at a flock, and in which months |
| `ThemeTests.cs` | themes that are exported and loaded again look the same, and mistakes in themes are reported |
| `DrawingTests.cs` | sizes and dithering of the drawings |
| `SettingsTests.cs` | options, the menu, and the settings window at different scaling, opened off the screen |
| `SimulatedDesktop.cs` | no tests, but the screens, windows and the user that the others need |
| `Program.cs` | starts the tests, several at the same time, and has `Check` for what they expect |

## When a test fails

On the same PC, the same seed always gives the same birds, so a failure can be repeated: `.\tests\run.ps1 swoop-scaling -Seed 8`.
Other processors calculate a little differently, and after some simulated minutes the birds do something else there. So a test can fail on GitHub
and not on your PC. The message usually helps to find it with another seed. The screen on GitHub is also small, 1024 x 768 pixels.
After changes to how birds behave, also run some other seeds. They find what happens only rarely.
A failure can also come from a test that expects too much. Find out which it is before changing either.

## Adding a test

Write a method that calls `Check.That` or `Check.Same`, and add it with a name in `AddTo` of its class. Keep it below a few seconds.
If you fix a mistake, add a test that fails without the change where that is possible.
