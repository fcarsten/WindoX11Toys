# TODO

## Tests on other PCs

Work through [TESTING.md](TESTING.md) on a PC that is not essential. Most of it has only been
simulated inside a test program or with a stand-in for the desktop, or not tested at all. Drawing
behind the desktop icons was tried on just one real PC, with one screen.

On a second PC, with Windows 11 25H2, the desktop has no separate window for the wallpaper until a
program asks for it. The toys now do that, and xsnow and xantfarm work as expected there. Still to check
on that PC, unless already done: both after Explorer has restarted, and after signing in.

## xbirds: the flock of starlings

- It flies around for too long.
- When it breaks up, only a few birds should stay and perch. The rest should fly off the screen, also with
  `-stay`, where birds otherwise do not leave.
- That needs a good way for a flock to form, above all with `-stay`. For example, starlings could come in
  from outside in small groups and join those that are there already.
- The way it moves does not look natural yet. It is more like a school of fish than a flock of birds.

## Signing

- Consider signing the programs. The README explains the warnings for now. Signing gets them past
  Smart App Control, but SmartScreen still warns until enough people have downloaded them.
  - [SignPath Foundation](https://signpath.org/terms.html): free for open source. The release,
    the automated build and the version details it asks for are done. It also wants the project to
    have some reputation, so apply once people use it.
  - [Azure Artifact Signing](https://learn.microsoft.com/en-us/azure/artifact-signing/quickstart):
    from about $10 a month. Individuals only in the USA and Canada, organizations in more countries.
  - Microsoft Store: free, and Microsoft signs the package. See below.

## Microsoft Store

The package was installed on a second PC and works in general. Before submitting it:

- On a PC that is not essential, work through "The Store package" in [TESTING.md](TESTING.md).
- Make sure that the reserved name is exactly "Retro X11 Desktop Toys", as in
  `store/AppxManifest.template.xml`.
- Version 1.1.0 with five programs is submitted, and its certification is not finished. Until then xbirds and version 1.2.0 stay
  on the branch `feature/xbirds`.
- Before version 1.2.0: take a screenshot of xbirds, see [store/listing.md](store/listing.md).
- Policy 10.2.8 could rule out drawing behind the icons. If so, make `-infront` the default in the package.
