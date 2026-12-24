# TODO

## Tests on other PCs

Work through [TESTING.md](TESTING.md) on a PC that is not essential. Most of it has only been
simulated inside a test program or with a stand-in for the desktop, or not tested at all. Drawing
behind the desktop icons was tried on just one real PC, with one screen.

On a second PC, xsnow and xantfarm took 33 and 35 seconds to appear, most likely because the desktop there
was not as expected. They now give up sooner. Still to find out: what is different there, see the note
in the tray menu and the report of `prototypes/behindicons`.

## Ideas

None at the moment.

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
- Test and submit version 1.1.0, and publish the same version on GitHub.
- Take the screenshots, see [store/listing.md](store/listing.md).
- Policy 10.2.8 could rule out drawing behind the icons. If so, make `-infront` the default in the package.
