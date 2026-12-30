---
name: release
description: Prepare a new version of the toys for GitHub or the Microsoft Store.
disable-model-invocation: true
argument-hint: "[version, such as 1.3.0]"
---

# Preparing a release

Version: $ARGUMENTS. If it is missing, look at `common/Version.cs`, the tags and `release-notes`, suggest one, and ask.

You prepare, and **the user publishes**. Do not commit, push, tag, merge or upload anything unless the user asks for that
step. A pushed `v*` tag publishes a release at once.

## Prepare

1. **Look at the state:** `git status`, the branch, and all commits since the last tag. Releases are made from `main`. If the work
   is on another branch, say that it has to be merged first. Read what is open in `TODO.md`.
2. **Version:** all three numbers in `common/Version.cs`.
3. **Release notes:** `release-notes/v<version>.md`, in the form of the version before. Take the changes from the commits, and
   describe what is different for users. Links point to the new tag. Notes of published versions stay as they are.
4. **Texts:** check that the READMEs, `PRIVACY.md`, `TESTING.md` and `store/listing*.md` still fit the programs. Fill in
   "What's new in this version" for the Store.
5. **Build:** end the toys that are running, then `.\build.ps1`. There must be no warnings.
6. **Test:** `.\tests\run.ps1`, and again with `-Seed 1` to `-Seed 3`.
7. **Pack:** `.\package.ps1 v<version>`, then `.\package-store.ps1`, in this order, because `package.ps1` deletes all of `dist`.
   Tell the user before that. It also ends all toys that are running.
8. **Start the toys again** that were running.

## Hand over

Say what was tested and what was not, and give the user:

- a commit message
- the commands to push, and then to tag: `git tag v<version>` and `git push origin v<version>`. The build on GitHub should have
  succeeded before the tag is pushed.
- which `.msix` file in `dist` belongs to which product in Partner Center. Only products that have changed need an update, and
  the version has to be higher than the last one uploaded there, even if that submission was cancelled or rejected.
- the parts of `TESTING.md` that are worth trying by hand, on a second PC
