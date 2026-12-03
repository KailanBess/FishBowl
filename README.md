# FishBowl

Windows appearance: [Aquarium family themes and customization](docs/AQUARIUM-APPEARANCE.md).

FishBowl is a hub for your emulators and games. It keeps your installed emulators, your game library, saves and setup information in one place, and launches everything with the emulator you already use.

| Platform | Version | Status |
| --- | --- | --- |
| Windows | 1.34.0 | Windows app ZIP with installer |
| Linux | 1.34.0 | Linux AppImage; testing on more Linux desktops is welcome |

**What's new in 1.34.0:** Windows adds an optional [corner launcher](docs/CORNER-LAUNCHER.md) using app artwork or custom PNG/GIF characters, including a transparent Dragon Quest slime download. Play exposes emulator controls and improves DeSmuME 0.9.13 fullscreen fitting. Existing readiness, session performance, saves and library features remain. Linux keeps its existing interface and matching release metadata; the optional screen-fit record is preserved across platforms.

Included features:
- **Windows:** gallery workspaces for Home, Emulators, Library, Play and Settings. Play keeps compatible games inside FishBowl and asks before closing running games. Documentation and other web links open in your system default browser. See [External links and game view](docs/BROWSER.md) and [Play validation](docs/PLAY-VALIDATION.md).
- **Linux:** launch options (GameMode, MangoHud, Gamescope, and Proton or Wine for Windows-only emulators), user profiles and guest mode, game details, Flatpak and AppImage updates, Add to Steam, EmuDeck/RetroDECK import, command-line launching and an AppImage download. See [Linux](#linux) below.

## Screenshots

These are from the Linux version, with made-up example games. The Windows version has the same sections, plus Play for compatible game windows. Web links open externally.

![Home: continue playing, play time this week, pinned games](docs/images/home.png)

![Library in cover view, with the selected game's details](docs/images/library.png)

![The Living-room Library: large covers for controller and couch use](docs/images/living-room.png)

## Bring your own games and emulators

**FishBowl does not include, download or link to games (ROMs, disc images), BIOS, firmware, keys or emulator packages.** It organizes and launches files you already have. Install emulators yourself from their official sources, and use only games and firmware you have dumped from hardware you own, or that you are otherwise legally allowed to use. Never post copyrighted games or firmware in issues or pull requests.

## Features

### Windows

- **Home, Emulators, Library, Play and Settings** sections, with a continue-playing dashboard, pinned games and quick actions.
- **Play:** use **Move window** to reveal a draggable title bar and reposition the emulator inside Play. Arrow keys move the focused title bar; **Fit to Play** restores the full viewport. Positions stay with their running sessions, and fullscreen temporarily fits the game before restoring its moved position. Compatible Windows emulator windows appear inside FishBowl, using child hosting or a borderless window aligned to Play for per-monitor renderers. Sessions remain open when switching sections; Full screen expands the player, and Open in window restores the emulator’s own window. Closing FishBowl asks before requesting normal emulator shutdown; Cancel keeps the app open, and Keep games running restores external windows. Save and exit prompts are honored. Elevated, incompatible or renderer-managed windows may require Open in window. Remote hosting keeps the game in Play. Open in window changes to Return to Play for reattaching the same session.
- **Game library** with cover artwork, game identification, collections (including nested collections), smart lists, a play queue, favorites, ratings, progress and custom metadata. Already installed games can be launched directly.
- **Emulator management:**
  - presets for more than 40 emulators, plus custom emulators
  - setup checks and folder routing for saves, save states, configuration, screenshots and logs
  - registered builds with rollback, and release checks against official GitHub feeds
- **Saves and backups:** archive and restore emulator configuration, in-game saves and save states; snapshots of linked saves, with restore previews and optional scheduled captures.
- **Profiles:** separate favorites, progress, play time and appearance for each person, plus a temporary guest mode.
- **Living-room mode and controller navigation** for full-screen, couch-friendly browsing.
- **Session resources:** Play → More → Performance and battery samples the selected Windows session's verified process identities. CPU needs consecutive complete samples; process working sets can include shared pages. Missing readings stay unknown, and battery values are Windows estimates. This read-only window does not change power plans or emulator settings. FPS, frame times, GPU usage, temperatures and power consumption are not supplied by this sampler.
- **Appearance:**
  - 40 themes, 28 accents and custom palettes
  - compact controls with Standard/Roomy spacing options, harmonized theme colors and Original color blending
  - adjustable text size, corner rounding, icon styles and backgrounds
  - reduced-motion and accessibility presets, theme samples, restrained accents and cover proportions
  - Home card ordering and visibility with page scrolling
- **Tools:**
  - command search (Ctrl+K)
  - ROM verification against a local DAT file
  - CSV and HTML catalog export
  - transferring a profile between computers
  - game-specific setup and launch profiles, Steam discovery and explicit native executable/shortcut imports
  - reviewed mod overlays with verified backups, resumable rollback and IPS patch copies
  - manuals, trailer links, screenshot galleries, monthly play summaries and session notes
  - reviewed local/HTTPS metadata catalogs and declarative importer/emulator extensions
  - cached RetroAchievements completion progress (your API key is required)
  - a paired read-only browser companion for a phone on the same private network

### Linux

The Linux version shares the emulator presets, folder routing, backups and library format with Windows, and adds Linux integration:

- **Emulator types:** native programs, AppImages, Flatpaks, shell scripts and `.desktop` entries. Find installed detects Flatpaks, packages on the `PATH`, and AppImages in common folders.
- **Folder routing** follows each emulator's Linux layout: XDG folders such as `~/.config/PCSX2`, Flatpak sandboxes under `~/.var/app/<app ID>`, and portable markers.
- **Installed versions** come from Flatpak metadata, the distribution package (pacman, dpkg or rpm), or the AppImage file name.
- **Running emulators** are detected, including Flatpak and AppImage processes. Opening one that is already running brings its window forward on Hyprland, Sway and X11.
- **Importing:** AppImages and ZIP packages can be imported into a dedicated emulator folder.

- **Launch options:** GameMode, MangoHud, Gamescope and environment variables per emulator or launch profile. Windows-only emulators (`.exe`) run through Proton (with umu-launcher) or Wine. Launch preview shows the exact command.
- **Integrations:** Flatpak permission checks and updates, AppImage updates, Add to Steam (non-Steam shortcuts), and importing emulators set up by EmuDeck or RetroDECK.
- **Command line:** `fishbowl --launch "Game"`, `--launch-last`, `--list` and `--living-room`. Opening FishBowl again hands over to the copy that's already running.

Everything else matches Windows except embedded Play: Home, the Library with collections, smart lists and the play queue, game details and setup, profiles and guest mode, play-time tracking, save snapshots and emulator backups, mods, media, and the Living-room Library. On Linux, emulators and browsers open in their own windows. Linux controller navigation reads controllers through evdev (`/dev/input/event*`), falling back to `/dev/input/js*`; mappings and device permissions depend on the system. The library file is shared; Linux preserves unfamiliar fields when it saves.

Session journals recover saved active time and resume verified running processes after restart. Time while FishBowl is closed is excluded; launchers without a verifiable process identity or ancestry remain uncertain. Linux leaves games running when FishBowl closes; Windows offers confirmed shutdown or explicit keep-running behavior. Windows includes browser window sharing and host-approved keyboard/gamepad-to-keyboard controls. Linux can join in the browser; native Linux hosting is not implemented. Remote play needs a configured LiveKit deployment and token service; see [setup and live-test checklist](remote-play/README.md).

## Installation

### Windows

Download `FishBowl-<version>.zip` from the [latest release](../../releases/latest) and extract it, keeping its six files together. Run `FishBowl Setup.exe` to install, or `FishBowl.exe` to run FishBowl without installing.

### Linux

Download `FishBowl-<version>-x86_64.AppImage` from the [latest release](../../releases/latest), make it executable (`chmod +x FishBowl-*.AppImage`, or your file manager's "Allow executing as program") and run it. It works on most x86_64 distributions without installing anything.

To build and install from source instead: building requires the [.NET 10 SDK](https://dotnet.microsoft.com/download). The installed program is self-contained and does not need .NET.

```sh
linux/install-linux.sh     # installs to ~/.local/lib/fishbowl and adds a menu entry and the fishbowl command
linux/uninstall-linux.sh   # removes the program; your library is kept
```

To run from source without installing: `dotnet run --project FishBowl.Avalonia`. To build an AppImage yourself: `linux/build-appimage.sh`. On Arch-based systems, `linux/PKGBUILD` builds a `fishbowl-git` package (`makepkg -si` in a copy of that folder); it isn't on the AUR yet.

## Tutorials

Short walkthroughs of common tasks. The steps and menu names follow the Linux version. Windows has the same features, though some menu names differ.

FishBowl doesn't include or download emulators, games, BIOS, firmware or keys. Install emulators from their official sites or your distribution, and use only games and firmware you are legally allowed to use.

### 1. Add your emulators

![Emulators page](docs/images/emulators.png)

1. Install your emulators the usual way, for example as Flatpaks, distribution packages or AppImages.
2. In FishBowl, choose **Emulators > Find installed emulators...**, then **Find installed emulators**.
3. Check the programs you want and click **Add checked programs**. To add one by hand instead, click **Add emulator** on the Emulators page and pick its preset and program.
4. Select an emulator to see its overview, setup, controls and folders on the right.

### 2. Add your games

![Library in list view](docs/images/library-list.png)

1. Open the **Library** tab.
2. Click **Add games** to choose files, or **Add folder** to add every file in a folder that your emulators can open. Your files stay where they are.
3. FishBowl names each game from the file and its built-in information, and picks the emulator by file type. If it can't tell which emulator to use, it asks when you first play the game.
4. To fix a title, cover, platform or rating, select the game and click **Edit game**.

![Edit game](docs/images/edit-game.png)

### 3. Play and track your time

1. Select a game and click **Play**, or press Enter. FishBowl opens it in its emulator.
2. FishBowl records how long the emulator runs. Play time, recent sessions and **Continue playing** on Home update when you close the emulator.
3. **Library > Session journal and charts...** shows every session. You can correct a session if the timing was off.
4. Mark games as **Favorite** or **Pin** them to keep them on Home, and use **Add to queue** for what you want to play next.

### 4. Check that an emulator is set up

![Setup checks](docs/images/setup-checks.png)

1. Select the emulator, then choose **Emulators > Setup checks...**.
2. FishBowl checks that the program exists and shows where the emulator keeps its saves, save states and settings.
3. BIOS and firmware setup happens inside the emulator. **Setup guide** opens the emulator's official instructions.

### 5. Keep your saves safe

![Save history for a game](docs/images/save-history.png)

1. Select a game in the Library and click **Save history** in its details.
2. Click **Link file** or **Link folder**, and choose the emulator's save file for that game (the setup checks show where the emulator keeps them).
3. Click **Create snapshot** whenever you want a copy. FishBowl verifies each copy.
4. To go back, close the emulator, select a snapshot and click **Restore**. FishBowl shows what will change and keeps a copy of the current save first.

To back up a whole emulator (settings, in-game saves and save states), choose **File > Emulator backups / restore...**, then **Preview backup** and **Create backup**. Game files and emulator programs are never included.

![Emulator backups](docs/images/backups.png)

### 6. Play from the couch

1. Choose **View > Living-room Library**, or press Ctrl+B.
2. Use a controller or the keyboard: A (Enter) plays, X (F) favorites, Y (I) shows details, LB and RB (Tab) switch shelves, Start (M) opens the menu and B (Esc) exits.
3. **View > Immersion settings...** sets backgrounds, sounds, the theme bubbles, and an artwork slideshow after idle time.

On Linux, FishBowl reads controllers from `/dev/input`. Your user needs read access to the controller's device, which most desktop distributions give the signed-in user.

### 7. Set up a game

![Game setup](docs/images/game-setup.png)

Select a game and click **Game setup** in its details to choose its emulator build, launch profile and controller profile. For multi-disc games, click **Choose discs**, select every disc file, then pick the disc FishBowl opens next. **Launch preview** in the game's details shows exactly what Play will run.

### 8. Linux: GameMode, MangoHud, Gamescope and Proton

![Launch options](docs/images/launch-options.png)

1. Select an emulator and choose **Emulators > Launch profiles...**.
2. Under **Emulator default**, check **GameMode**, **MangoHud** or **Gamescope**, or add environment variables. **Checks and command** shows whether each tool is installed and the exact command.
3. To use different options for some games only, click **New** to make a launch profile, then pick it in that game's **Game setup**.
4. If the emulator is a Windows program (`.exe`), FishBowl runs it through Proton (with umu-launcher) or Wine. Choose which, and the Proton build, in the same dialog.

## Where FishBowl keeps your data

| | Library and settings |
| --- | --- |
| Windows | `%LOCALAPPDATA%\FishBowl\library.json` |
| Linux | `~/.local/share/FishBowl/library.json` |
| Portable mode | A `FishBowlData` folder beside the program, used when an empty `portable.flag` file is present |

Saves are atomic, and the previous file is kept as `library.json.bak`. An unreadable library is preserved as a recovery copy instead of being overwritten.

What FishBowl never does on its own:
- **Emulators:** it opens your installed emulators and official project pages. It never downloads, installs or replaces emulator builds.
- **Firmware:** it never includes or downloads BIOS, firmware or keys.
- **Emulator files:** folder detection only reads emulator settings. Restoring a backup or changing a file happens only after you confirm it.

## Building from source

### Windows

The release source lives in [`windows/`](windows/) and builds with the .NET Framework C# compiler included in Windows:

```powershell
windows\Build.ps1          # builds FishBowl.exe and FishBowl Setup.exe
windows\Package.ps1        # complete six-file app bundle, source ZIP and SHA256SUMS
& "windows\Run Tests.ps1"  # runs the regression suite against a temporary portable library
```

### Linux

```sh
dotnet build FishBowl.Avalonia                        # the Linux app
dotnet run --project tests/FishBowl.Tests             # shared-logic tests
dotnet run --project tests/FishBowl.SchemaTests       # library format compatibility tests
```

### Continuous integration

Every push and pull request is checked by GitHub Actions:
- **Windows:** builds the app with `csc.exe`, runs the Windows regression suite, and checks that the shared files still compile as C# 5.
- **Linux:** builds and tests the Linux app, and publishes a Linux build.
- **Text overflow audit:** a separate workflow opens every Windows dialog at 100%, 150% and 200% text size and reports text that doesn't fit.

## Integrations and releases

RetroAchievements progress refreshes only on request and shows up to 500 account games. Achievement unlocking stays in the emulator. Windows can remember a Web API key encrypted for the current Windows account; Linux accepts `FISHBOWL_RA_API_KEY` or a key for the current request. Keys are not part of exported libraries.

Extensions are declarative JSON manifests of kind `Metadata`, `Importer` or `Emulator`. Catalog changes and import entries are reviewed before applying. Metadata matches require a unique normalized title and preserve custom titles. Extensions register data and adapters; they do not execute extension code. Use Create example in Extensions to generate a manifest and matching catalog.

The companion starts explicitly on localhost or a selected private network address. Its random pairing address grants read-only title and play-history access while it is running. Closing it stops the server. It does not serve game files, save contents, local paths or credentials.

Every passing Build provides a complete Windows app ZIP, a source ZIP, SHA256 checksums and a Linux build. To release, tag the matching source version (for example, `v1.29.5` for source version 1.29.5). The release workflow checks the versions, builds and tests both apps, and creates a draft release with the Windows ZIPs, the Linux AppImage and archive, and checksums. Review the draft, then publish it.

## Repository layout

| Path | Contents |
| --- | --- |
| `windows/` | Windows release source, build and test scripts, and change notes |
| `FishBowl.Model.cs` | The library data model (`library.json`), shared by both versions |
| `FishBowl.Games.cs`, `FishBowl.Library.cs`, `FishBowl.LivingRoom.cs`, `FishBowl.SaveTools.cs`, `FishBowl.Sessions.cs`, `FishBowl.GameTools.cs` | Shared library, living-room, save, session and game-tool helpers |
| `FishBowl.Profiles.cs`, `FishBowl.Integrations.cs` | Shared profiles, guest mode, transfer, multiplayer readiness, Linux launch options and integrations |
| `FishBowl.GameRecognition.cs` | Game identification from local metadata, shared by both versions |
| `FishBowl.Core.cs`, `FishBowl.Platform.cs` | Shared emulator logic, and the differences between Windows and Linux |
| `FishBowl.Avalonia/` | The Linux user interface; `FishBowl.Avalonia/Linux/` holds Linux-only integrations (Flatpak, AppImage updates, Steam, controllers) |
| `linux/` | Linux install scripts, desktop entry, AppImage build script and PKGBUILD |
| `docs/` | External links and game view, Play validation, development history and README screenshots |
| `tests/` | Linux and compatibility tests |
| `Folder Routing.md` | How FishBowl finds each emulator's save, state and configuration folders |
| `HANDOFF.md`, `AGENTS.md` | Current development status and instructions for contributors' coding agents |

Shared files must stay compatible with C# 5, because the Windows build uses the .NET Framework compiler. See [SOURCE-LAYOUT.md](SOURCE-LAYOUT.md) for how the two builds fit together.

## Contributing

- **Bugs:** report them with the [bug report form](../../issues/new/choose).
- **Changes:** make them on a branch and open a pull request into `main`. The checks must pass before merging.
- **Ground rules:** [DESIGN.md](DESIGN.md) covers how the Windows and Linux versions are developed together: shared files, the C# 5 requirement, library compatibility and the release process.

## Suite recovery and release trust

Settings → Readiness reports missing game/emulator files and links to existing moved-folder repair and save history. It does not certify rendering, audio or input compatibility. Play → More → Input and session details shows the active renderer and focus/controller evidence. Review reports before sharing; the readiness report includes emulator names/counts but omits game titles, local paths, accounts and credentials.

Remote couch play offers **Test service**. It reads the configured service's `/api/health` endpoint with a bounded request, requires the FishBowl protocol response and refuses redirects. Update the private reference service if it lacks this route. Reachability does not establish LiveKit authorization, audio/video or guest input; complete the documented two-device test.

Aquarium Recovery can encrypt a backup of the library and window-layout records. Referenced game/save/artwork files and portable profiles are not copied by that feature; use FishBowl save/emulator backups for payloads. Close FishBowl before restoring records. Supporting Aquarium settings can review and apply a family palette to the closed default profile while preserving unrelated settings. Shared quiet hours defer informational save-review/release balloons while review items remain available; errors retain their normal handling.

Windows takes a process-lifetime `profile.lock` lease in its data directory. Another editor or supporting recovery operation must finish before the same profile opens. Windows releases the lease after a crash; do not delete a live lock to bypass it.

Release packaging optionally signs the Windows app and installer using genuine publisher credentials from GitHub secrets `WINDOWS_SIGNING_PFX_BASE64` and `WINDOWS_SIGNING_PASSWORD`, plus `WINDOWS_TIMESTAMP_URL` with the certificate provider's HTTPS RFC 3161 endpoint. The signer verifies publisher trust and a timestamp before packaging. Missing configuration leaves the package explicitly unsigned; partial configuration or failed verification stops packaging. `BUILD-INFO.json` records the actual state. Checksums are not independent publisher authentication, and signing is not a security audit. No credentials are committed.

## License

KailanBess-owned source code is available under the [MIT License](LICENSE). See [licensing scope](LICENSING.md) for ownership limits and third-party components, dependencies and assets that retain their own terms.
