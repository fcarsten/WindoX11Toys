# TODO

## Tests on other PCs

Work through [TESTING.md](TESTING.md) on a PC that is not essential. Most of it has only been
simulated inside a test program or with a stand-in for the desktop, or not tested at all. Drawing
behind the desktop icons was tried on just one real PC, with one screen.

## Ideas

- Improve graphics for xantfarm. While it looks very 90s it hasn't aged well. Consider going more backward with more 80s style pixel art or going more modern.
- Improved graphics for the roaches in Xroach. Still stylized but higher quality and better animation.

## Signing

- Consider signing the programs. The README explains the warnings for now. Signing gets them past
  Smart App Control, but SmartScreen still warns until enough people have downloaded them.
  - [SignPath Foundation](https://signpath.org/terms.html): free for open source. The release,
    the automated build and the version details it asks for are done. It also wants the project to
    have some reputation, so apply once people use it.
  - [Azure Artifact Signing](https://learn.microsoft.com/en-us/azure/artifact-signing/quickstart):
    from about $10 a month. Individuals only in the USA and Canada, organizations in more countries.
  - Microsoft Store: no warnings at all, but the programs have to be packaged for it.
