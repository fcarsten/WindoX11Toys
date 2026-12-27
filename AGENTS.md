# Instructions for coding agents

Classic X11 desktop toys, rewritten for Windows 11: xroach, xsnow, xneko, xeyes, xantfarm, and xbirds, which is
new. They are for the public, as downloads from GitHub and in the Microsoft Store. So they have to work on
other people's PCs, not just on the one you are on.

Where to read more:

- [README.md](README.md): behaviour, settings, building, releases, and what each file in `common` does
- `README.md` in the folder of each program: its options
- [xbirds/DESIGN.md](xbirds/DESIGN.md) and [xbirds/GRAPHICS.md](xbirds/GRAPHICS.md): how xbirds works, and the format of themes
- [tests/README.md](tests/README.md): the automatic tests
- [TESTING.md](TESTING.md): the checklist for tests by hand
- [TODO.md](TODO.md): what is open, and tests that need another PC
- [.claude/skills](.claude/skills): step by step, how to [change a bird](.claude/skills/bird-drawings/SKILL.md) and how to
  [prepare a release](.claude/skills/release/SKILL.md). They are useful for other agents too

## Rules that must not be broken

- **Licences.** `xsnow` is under the GPL, everything else under the MIT License. Never copy or move code from `xsnow` to
  `common` or to another program. The other way round is fine. Do not take code, pictures or sounds from the original programs or from
  elsewhere: everything here was made from scratch.
- **The PC is in use.** Assume that you are on somebody's main PC. No experiments that could make Windows unstable, such as
  killing or restarting Explorer, changing drivers or system settings, or signing out. Add such tests to `TODO.md` or
  `TESTING.md` instead.
- **Ask before you download** and run anything from the internet, tools and packages included.
- **Do not disturb the user.** Do not move the mouse, type, or take screenshots of the desktop in tests. Open test
  windows off the screen. If disturbing the user is necessary, ask the user for permission first and afterwards let the user know once you are done.
- **Do not commit, push, tag or publish** unless you are asked to. A pushed `v*` tag publishes a release.
- **Privacy.** The programs send nothing anywhere, see [PRIVACY.md](PRIVACY.md). If a change makes something in there wrong, say so
  first. The repository is public, so keep private details, local paths and names of users out of it.

## Building

```
.\build.ps1             all programs, into bin
.\build.ps1 xbirds      just one
.\package-store.ps1     packages for the Microsoft Store, from bin into dist (needs the Windows SDK)
```

- The compiler is the `csc.exe` that comes with Windows, so **C# 5 only**: no `$"..."`, `?.`, `nameof`, `=>` members,
  `out var`, auto-property initializers or tuples with names. No NuGet packages, no project files, no SDK.
- It builds with `/warn:4`. Keep it free of warnings.
- `common/*.cs` is compiled into every program. After a change there, build all of them.
- A running program locks its file in `bin`. `bin\xbirds.exe -exit` ends it properly. Ask first if the user started it, unless they
  have allowed it, and start it again afterwards.
- The programs in `bin` are in Git. Build before a commit, so that they match the source.
- `package.ps1` **deletes all of `dist`** and runs every program with `-exit`, which ends those that are running. It is meant for
  GitHub. Do not run it without saying so.
- `-help` and wrong options open a message box that waits for a click. Do not run them unattended.
- The version is in `common/Version.cs`. Change it only for a release, see "Releases" in the README.

## Code

- Look at the neighbouring code and write like it: short methods, a `<summary>` where the name does not say it all,
  and comments that say why, in plain English. British spelling in texts for users.
- Put what several programs need into `common`, and what only one needs into its folder.
- The programs run all day. Watch processor time, memory and handles: draw only what has changed, do little or nothing while
  nothing is visible, and dispose of what you create.
- Never get in the way: no taking the focus, no window over a full-screen program, clicks go through, except where
  the README says otherwise.
- **Undocumented features of Windows** need a check that they work, and a safe way to go on if they do not or stop working, as in
  `BehindIcons`. Assume an up-to-date Windows, and no techniques that only work on older versions.
- Support several screens, different scaling, and screens that come and go. The programs are aware of the scaling
  of each screen (PerMonitorV2), but Windows Forms does not scale by itself here. `SettingsDialog` shows how to do it.
- An error must not lead to message boxes over and over. `ToyApp` writes it to a file in `%TEMP%` and ends the program.

### Options and settings

- Options are parsed in `ToyOptions` and in `Options.cs` of each program. The settings file is written like a command line, so an
  option that is a setting has to be in `ParseOption`, `OwnArguments` and `OwnUsage`.
- If one option in the settings file is invalid, **all** settings are ignored. So when you remove an option that was in a release,
  go on accepting it without effect, like `-noalarm` in xbirds.
- The menu is for doing things, the settings window for what one sets once. What only helps with testing
  goes behind `-debug`.

### Drawings

- The program draws all pictures itself. There are no image files to edit, except in themes that users load.
- Changes to a bird can have side effects in other poses and on other birds. Draw the sheets with
  `.\xbirds\sheets\make.ps1 eagle,buzzard` (no names for all birds) and **look at them**, also at the small sizes.
- `.\xbirds\sheets\compare.ps1` draws all poses that look different from the last commit, before and after. Check that only those
  have changed that should have.
- Then look at movements too: neighbouring poses should not jump. `.\xbirds\sheets\film.ps1 eagle` lists the largest changes and
  draws some movements picture by picture.
- At the end run `make.ps1` for the birds that have changed, and `make.ps1 -Overview`.
- After a change to an icon, run `store\make-icons.ps1` as described in the README.

## Checking your work

Only xbirds has automatic tests, in [tests](tests/README.md). Do at least this:

1. Build every program that is affected, without warnings.
2. After changes to `xbirds` or `common` run `.\tests\run.ps1`, and after changes to behaviour also with some other seeds
   (`-Seed 1` and so on). Add tests for what is new. If one fails, find out whether the program or the test is wrong.
3. Test the logic of the other toys in a small console program of its own, compiled together with `common/*.cs` and the folder of the toy (choose its
   `Main` with `/main:`). Put it into a temporary folder, not into the repository.
4. For windows and drawings, draw them into a picture and look at it, at 100%, 150% and 200%.
5. Say what you have tested and what not. Add what needs a person, a second screen or another PC to `TESTING.md`.

## Documents

Keep these in step with the program, in the same change:

- names of menu items and options: search all `*.md` files for the old name. `release-notes` for published versions stay as they were
- `store/listing.md` and `store/listing-xbirds.md`: the texts for the Store, including the notes for the testers there
- `release-notes/v<version>.md` for the version in progress
- this file and the skills in `.claude/skills`: when a way of working changes, or a mistake shows that a step is missing or wrong,
  correct it there. Only what will matter again, not what happened once, and shorten or remove what is out of date. Tell the user
  what you changed. Do not loosen rules or permissions unless the user asks for it

Write for users who are not programmers: short sentences, plain words, no advertising.

## Commit messages

The first line starts with the program and a colon, such as `xbirds: smoother landings, better eagle`, or with `All toys:` and
the like. Then an empty line and a few sentences on what is different for the user and why, in lines of up to about 75 characters.
If you are asked for a message only, do not commit. Mention new files that have to be added.
