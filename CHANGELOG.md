# Changelog

What's new in each version of Smash It, newest first.

<!--
How this file works:
- The app shows these notes in "What's new", and each GitHub release uses its version's section.
- One section per version, titled "## vX.Y.Z" (a date can follow).
- People see every section above the version they have.
- "## Next version" is never shown: rename it to "## vX.Y.Z" when you tag the release.
- CHANGELOG.fr.md holds the French translation, section by section, shown when the app is in French.
-->

## Next version

### New
- **Animated GIFs become videos, often more than 10 times lighter.** In lossy mode, choose MP4 or WebM under Animated GIFs in the Images settings. A GIF made from a clip went from 4.85 MB to 364 KB in our tests, a screen recording from 1.23 MB to 22 KB, with every frame timed as before. The video replaces the GIF only when it is smaller; GIFs with transparent areas and still GIFs stay GIFs. On a web page, show it with a video tag instead of an image.
- **Sound files.** MP3, M4A, WAV, AIFF, FLAC, Ogg and Opus, under the new Sound settings. Lossless, a WAV becomes a FLAC about half the size with every sample kept, and other files lose their tags and cover art if you remove metadata. Lossy, choose Music or Voice: a minute of CD-quality music went from 10.09 MB to 763 KB in Opus in our tests, and an audiobook chapter lost half its weight in MP3 and three quarters in Opus. Keep each file's format, or turn everything into MP3, AAC or Opus. Web and Email presets now include sound.
- **PowerPoint and Keynote files.** Drop a presentation and the pictures, videos and sounds inside get compressed, with nothing else changed. In lossy mode, PowerPoint pictures far larger than their size on the slide are scaled down, like PowerPoint's own Compress Pictures: a deck of five photos went from 4.58 MB to 1.17 MB in our tests. They follow the Documents settings (formerly PDF).

### Improved
- **Steady video quality.** H.264 and HEVC videos now go through ffmpeg by default, at constant quality: detailed videos such as animation or screen recordings no longer come out blurry (VMAF 93 instead of 84 on our animated test clip), and dates and location stay when you keep metadata. It takes about real time for 1080p. For speed, choose the Windows encoder under Encoder in the Video settings: 4 to 6 times faster on the graphics card.
- **A lighter download.** Smash It now ships its own ffmpeg, built with only the codecs it uses: the installer is a third lighter (65.7 MB instead of 98.8), with the same results.

### Fixed
- AV1 videos now keep their dates and location when "Remove metadata" is unticked; the app always removed them.
- A damaged or crafted HEIC or AVIF file can no longer freeze the app when "Remove metadata" is unticked.

## v0.5.0 · November 21, 2026

### New
- **AV1 videos, about a third lighter.** Choose AV1 as the video codec and videos come out around 36 % smaller than with H.264 at the same visible quality, sometimes better looking too. It takes a few times longer, and plays in current browsers, on recent phones, and on Windows with the free AV1 Video Extension. H.264 stays the default, for videos that must play everywhere. The AV1 encoder (FFmpeg) makes the installer about 45 MB larger.
- **Lighter photos.** In lossy mode, pick a maximum size (3840, 2560, 1920 or 1280 pixels on the long side) and larger images are scaled down to it, never enlarged. A large photo at 2560 px is often half as heavy, at 1920 px a quarter, and still sharp on any screen. The Web preset uses 2560 px, Email 1920 px.
- **Fine tuning.** Under Images in Settings, for those who want more control: color detail for JPEG and AVIF, progressive or baseline JPEG, a maximum number of colors for PNG and GIF, dithering on or off, and Zopfli for the smallest PNGs. Without dithering, a lossy screenshot can get several times smaller.

### Improved
- **The window opens where you left it**, at the same size, maximized if it was. If that screen is no longer connected, it opens in the middle of the main one.

## v0.4.1 · November 20, 2026

This version also brings everything from v0.4.0 (presets, lighter phone videos, metadata kept from iPhone photos, 100 % zoom…), whose download wasn't available.

### Improved
- **"What's new" in your language.** When Smash It is in French, the notes of each update now show in French too.

### Fixed
- Sizes just under a megabyte read "0.98 MB" instead of "1003.4 KB".

## v0.4.0 · November 19, 2026

### New
- **Presets.** Pick "Web", "Email" or "Archive" and every setting follows, for images, PDFs and videos alike. The list sits at the bottom of the window, next to the Settings button. Change any setting and the preset becomes "Custom".
- **Lighter videos from your phone.** Choose a maximum resolution, 1080p or 720p, and 4K videos are brought down to it: often 3 to 4 times smaller, still sharp on any screen. The Web preset uses 1080p, Email 720p.
- **Your photos keep their story.** With "Remove metadata" unticked, the date, camera and location of an iPhone HEIC, an AVIF or a WebP now follow it when you convert it.
- **Zoom to 100 % in the before/after view.** Press "100 %" (or Z) to see every pixel and judge a lossy compression up close. Press it again to see the whole image.

### Improved
- **Better with a screen reader.** Each file in the list is read as one sentence ("photo.jpg, 2.3 MB → 1.1 MB, −52 %"), every button has a name, and settings that looked alike now have names that tell them apart.
- **Enter opens the before/after view** of the selected file, like a double-click.
- **A tidier empty window.** "Add files" now sits right under the drop area. The list buttons (Add, Recompress, Clear) and the column titles only show once there are files.
- **The Tab key follows the screen**: the files, then the settings when they're open, then the bottom bar.
- **Larger text, nothing cut off.** If you've made text bigger in Windows, the file list columns and the settings panel now grow with it.

### Fixed
- WebP files made by Smash It now keep the date, camera and location when you choose to keep metadata. Until now, only the color profile made it.

## v0.3.0 · November 19, 2026

### New
- **Smaller GIFs, animations included.** Smash It now compresses GIFs while keeping every frame and the looping. In lossy mode, they often end up much lighter.
- **Cleaner, lighter SVGs.** Smash It removes what design tools leave behind in SVG files and writes them more compactly. They look exactly the same.
- **Much lighter scanned PDFs.** In lossy mode, images far more detailed than their size on the page are brought down to 150 dpi (screen) or 300 dpi (print), your choice. A scanned document often ends up 5 to 10 times smaller, and still reads just as well.

### Improved
- Files Smash It can't work on, like a signed PDF, now say "Not supported" with the reason, instead of "Error".

### Fixed
- In "What's new", long items no longer break into several lines.

## v0.2.0 · November 19, 2026

### New
- **Right-click to compress.** Select images, PDFs, videos or whole folders in File Explorer and choose "Compress with Smash It". On Windows 11, it's under "Show more options". Turn it on or off in Settings.
- **Keep your originals tidy.** When you compress several files, choose where the smaller copies go: next to the originals, or together in a "compressed" folder. Smash It remembers your choice.
- **Get the whole set in one place.** With the "compressed" folder, files that were already as small as they can get can be copied there too.
- **Much smaller PNGs** in lossy mode.
- **Updates in one click.** Smash It tells you when a new version is out, shows what's new, and updates itself.
- **Your settings stay put** from one launch to the next.

### Improved
- The bottom bar shows how many files are being compressed and how many are waiting.
- A **Stop** button ends a batch. Files not yet compressed stay as they are.
- Settings now has an About section, with the open source projects Smash It is built on.

## v0.1.0 · November 19, 2026

The first public version.

- Make images (JPEG, PNG, WebP, AVIF, HEIC, TIFF, GIF), PDFs and videos smaller, with or without quality loss.
- Convert images to another format.
- Compare before and after for every image.
- Your originals are kept unless you choose otherwise.
- Available in English and French.
