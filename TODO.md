# TODO

## Tests on other PCs

Work through [TESTING.md](TESTING.md) on a PC that is not essential. Most of it has only been
simulated inside a test program or with a stand-in for the desktop, or not tested at all. Drawing
behind the desktop icons was tried on just one real PC, with one screen.

On a second PC, with Windows 11 25H2, the desktop has no separate window for the wallpaper until a
program asks for it. The toys now do that, and xsnow and xantfarm work as expected there. Still to check
on that PC, unless already done: both after Explorer has restarted, and after signing in.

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

- On a PC that is not essential, work through "The Store packages" in [TESTING.md](TESTING.md).
- Make sure that the reserved name is exactly "Retro X11 Desktop Toys", as in
  `package-store.ps1`.
- Version 1.1.0 with five programs is submitted, and its certification is not finished.
- xbirds becomes a product of its own, and does not have to wait for that:
  1. Reserve a name in Partner Center. Enter the name and the identity (Product identity,
     Package/Identity/Name) in `package-store.ps1`, and remove `Provisional` there. If the name is not
     "xbirds", also change it in PRIVACY.md.
  2. Merge `feature/xbirds` into `main`, because the Store page links to the privacy policy there.
  3. Take screenshots, see [store/listing-xbirds.md](store/listing-xbirds.md).
  4. Build, run `package-store.ps1`, test the package, and submit `dist/xbirds-1.2.0.msix`.
- Policy 10.2.8 could rule out drawing behind the icons. If so, make `-infront` the default in the package.
