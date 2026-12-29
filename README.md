# Ultra File Explorer

Deep-black Metro UI file explorer for Windows 10 Mobile (UWP) with accent-color theming, transparent live tiles, and persistent Downloads access.

## Features
- **Deep AMOLED black Metro UI** with sharp `0` corner radius cards and bars
- **Windows accent-color theming** with translucent wave-merge header
- **Transparent app icon & live tiles** that inherit your Start screen transparency/accent
- **Transparent pinned-folder icons** for Main Storage, Downloads, Documents, Images, Audio, Videos, Recycle Bin, SD Card, and custom folders
- **Persistent Downloads folder** saved across app restarts via `FutureAccessList` + `LocalSettings`
- **Storage analyzer & cleaner** (category breakdown, large files, duplicate detection, cache clearing)
- **File browser** with copy, move, rename, delete/Recycle Bin, search, sort, and folder creation

## Installing on Windows 10 Mobile (ARM)
Download the assets from the latest [GitHub Release](../../releases/latest):
1. Enable **Developer mode** (and **Device Portal** if installing from a PC) in Settings → Update & security → For developers.
2. Trust **`UltraFileExplorer.cer`** on your device.
3. Install the dependencies first:
   - `Microsoft.NET.CoreRuntime.1.1.appx`
   - `Microsoft.VCLibs.ARM.Debug.14.00.appx`
4. Install **`CxFileExplorerUWP_1.0.0.0_ARM_Debug.appx`**.

## Building
Open `CxFileExplorerUWP.sln` in Visual Studio 2022 with the Universal Windows Platform development workload and Windows 10 SDK (`10.0.19041.0`), then build `Debug|ARM` or `Release|ARM`.
