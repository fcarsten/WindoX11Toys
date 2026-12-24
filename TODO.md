# TODO

## Tests on other PCs

Work through [TESTING.md](TESTING.md) on a PC that is not essential. Most of it has only been
simulated inside a test program or with a stand-in for the desktop, or not tested at all. Drawing
behind the desktop icons was tried on just one real PC, with one screen.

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
  - Microsoft Store: free, and Microsoft signs the package. Settings and starting at sign-in are
    ready for it, but the startup task (`StorePackage`) has never run in a real package. Try that on
    a PC that is not essential, with Developer Mode on. Still to do: manifest with a startup task per
    program, named like it (`xsnow`), icons, a packaging script, another place for `-log` files, a
    privacy policy and the Store page. Policy 10.2.8 could rule out drawing behind the icons.
