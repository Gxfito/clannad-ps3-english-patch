# CLANNAD PS3 English Patch v1.0

A port of the official English translation for CLANNAD for the Playstation 3, it includes a easy to setup .exe patcher.

> **Before you patch**
> The patcher saves the translated executable as `USRDIR/EBOOT.ELF` and moves the original `EBOOT.BIN` to a backup folder. The ELF is unsigned. The patched folder cannot boot directly on a PS3, you will need a resigner like `TrueAncestor SELF Resigner` that you can download from here: https://consolemods.org/wiki/File:TrueAncestor_SELF_Resigner_v1.96.zip

![CLANNAD English Patcher showing the game folder selector and patch contents](docs/preview.png)

## Screenshots

<img src="docs/screenshots/01.png" width="49%" alt="Title screen">
<img src="docs/screenshots/02.png" width="49%" alt="Settings menu">
<img src="docs/screenshots/03.png" width="49%" alt="Opening">
<img src="docs/screenshots/04.png" width="49%" alt="First dialogue">
<img src="docs/screenshots/05.png" width="49%" alt="Date card">
<img src="docs/screenshots/06.png" width="49%" alt="Sunohara">

## Installation

You’ll need Windows x64 with .NET Framework 4.8, a Modded Playstation 3 with either HEN or CFW, a copy of the Japanese game (BLJM60329) in folder format and 5 GB of free space.


1. Download it from releases the patcher and run `CLANNAD_English_Patcher_1.0.exe`.
2. Drag the game folder into the window or click **Browse**. You can select the game root, `PS3_GAME` or `USRDIR`.
3. Click **Apply English Patch**, confirm the folder and wait for verification to finish.
4. If you're gonna play it on RPCS3, just open it as a normal game, the emulator will run the game no problem.
5. If you're gonna play it on real PS3 hardware, you'll need to resign the `EBOOT.ELF` file to a signed one that the PS3 can run, here's a simple tutorial on how to resign it with TrueAncestor SELF Resigner.
6. Install and extract the .zip to a folder, make sure it contains `resigner.exe`
7. Drag and drop `EBOOT.ELF` to the root of the folder, make sure it's right next to `resigner.exe` and run resigner.exe
8. A command window with green text should appear, first of all type "O" until the Output method is set to 3.XX STD.
9. Then press "2" to Resign to NON-DRM EBOOT and press Enter, it should make the signed EBOOT.BIN file ready for your PS3 to run.
10. Simply drag and drop the signed EBOOT.BIN file to "Your CLANNAD PS3 game folder"\PS3_GAME\USRDIR
11. Done, use a USB drive and put the game on a folder named "GAMES" or transfer the game to your PS3 Internal storage to dev_hdd0/GAMES through FTP or other means.

The patcher checks SHA-256 hashes and verifies the translated files on a temporary copy before replacing the originals. If it detects an unknown file or finds both `EBOOT.BIN` and `EBOOT.ELF`, it stops to protect your changes.

## Restore Japanese

Keep the backup folder ending in `.BLJM60329-JP` beside your game. To undo the patch, select the same game folder and click **Restore Japanese**. If the backup is missing, the patcher can use a clean Japanese copy.

## Source code

This repository contains the installer source. The Windows executable bundles the translation engine from **CLANNAD PS3 English Patch v1.1**. Building from source requires that separate package and your own game artwork.

| File | Purpose |
| --- | --- |
| `Window.cs` | Windows Forms interface |
| `Patch.cs` | Installation, verification, backups and restoration |
| `Catalog.cs` | Expected file sizes and SHA-256 hashes |
| `assets.py` and `build.py` | Prepare the artwork and build the installer |
| `Tests.cs` | Test installation and restoration on temporary copies |

## Important Note

This was fully Vibecoded with the help of ChatGPT and Claude in terms of making the patcher and unpackaging/repackaging the game files, in terms of the main translation of the game, it was taken from the PC port of CLANNAD, the AI only translated some texts that were exclusive to the PS3 version that weren't on the PC port.

## Credits

CLANNAD was created by Key. This independent fan project uses the official English translation of CLANNAD taken straight from the PC version. The game files and third-party installer are excluded from this repository.
