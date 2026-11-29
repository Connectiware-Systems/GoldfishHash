<p align="center"><img src="GoldfishHash.png" width="128" alt="GoldfishHash icon"></p>

<p align="center"><img src="screenshot.png" width="700" alt="GoldfishHash comparing two builds"></p>
<p align="center"><em>The current release matches the published hash (green); an older build doesn't (red).</em></p>

# GoldfishHash

A tiny Windows app for checking SHA-256 file hashes. Pin it to your taskbar, drop files on it, and see at a glance whether they match a published hash.

Like a goldfish, it forgets everything when you close it. Nothing is saved, installed or sent anywhere.

## What it's for

- **Verifying downloads:** copy the SHA-256 hash from a GitHub release or download page, paste it into **Compare to**, add the file you downloaded, and see right away whether it matches.
- **Quick integrity checks:** add two versions of a document or program to see whether it has changed.

## Features

1. **Drop files** onto the window (or onto `GoldfishHash.exe` or a shortcut to it). Each file adds a row showing Filename, Filepath and Hash.
2. **Get Hash...** opens a file dialog. Each file you choose adds a row.
3. **Remove** selected rows (or press Delete), or **Clear all**.
4. **Compare to:** paste a hash, or right-click a row and choose **Use as reference**. Matching rows turn green and other rows red. Prefixes such as `sha256:`, spaces, and upper/lower case are ignored.
5. **Copy:** right-click a row and choose **Copy hash**, or press Ctrl+C.

GoldfishHash supports SHA-256 only, the format most publishers use, GitHub included.

## Download

Get `GoldfishHash.exe` from the [Releases](../../releases) page. Each release lists the SHA-256 hash of the .exe, so you can check your download, with GoldfishHash itself if you like.

> **Windows SmartScreen warning:** the .exe isn't code-signed, so Windows may show "Windows protected your PC" the first time you run it. Click **More info → Run anyway**, or build it from source yourself.

## Build from source

You only need Windows 10 or 11, because the C# compiler is built into Windows (.NET Framework 4.x).

1. Download or clone this repository.
2. Double-click `build.bat`.
3. Run `GoldfishHash.exe`, then right-click its taskbar button and choose **Pin to taskbar**.

A build from source works the same, but its hash won’t match the Release, because each build is stamped with the time it was built. (you will get your own hash!)

## License

MIT. See [LICENSE](LICENSE).

---

Made by [Connectiware Systems](https://github.com/Connectiware-Systems).
