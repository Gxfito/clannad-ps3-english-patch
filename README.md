# CLANNAD PS3 English Patcher v1.0

An unofficial Windows patcher for the Japanese PlayStation 3 release of **CLANNAD** (`BLJM60329`). It translates 203 story scripts, 246 images and the text inside the game executable.

> **Before you patch**
> The patcher saves the translated executable as `USRDIR/EBOOT.ELF` and moves the original `EBOOT.BIN` to a backup folder. The ELF is unsigned. The patched folder cannot boot directly on a PS3.

![CLANNAD English Patcher showing the game folder selector and patch contents](docs/preview.png)

## Installation

You’ll need Windows x64 with .NET Framework 4.8, a writable copy of the Japanese game in folder format and 5 GiB of free space on the game drive.

1. Close the game and run `CLANNAD_English_Patcher_1.0.exe`.
2. Drag the game folder into the window or click **Browse**. You can select the game root, `PS3_GAME` or `USRDIR`.
3. Click **Apply English Patch**, confirm the folder and wait for verification to finish.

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

### Build on Windows

Install Python 3 and the .NET Framework C# compiler. From the repository root, run the following commands with your own paths.

```powershell
python -m pip install Pillow
python assets.py "D:\Games\Clannad (Japan)\PS3_GAME"
python build.py "D:\Patches\CLANNAD_PS3_English_Patch_v1.1.zip" --test
```

The build produces the patcher, a SHA-256 checksum and `Tests.exe`. To run the tests, allow 10 GiB of free space and provide the Japanese game and the English reference mod containing `EBOOT.BIN`.

```powershell
.\Tests.exe "D:\Games\Clannad (Japan)\PS3_GAME\USRDIR" "D:\EnglishMod\USRDIR"
```

The tests check file contents, cancellation, backups and restoration. They do not test gameplay on a console.

## Credits

CLANNAD was created by Key. This independent fan project uses the earlier v1.1 patch for its translation data and engine. The game files and third-party installer are excluded from this repository.
