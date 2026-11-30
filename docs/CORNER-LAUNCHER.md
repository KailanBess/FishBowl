# Corner launcher (Windows, unreleased)

Open **Settings → Corner launcher** to enable a small desktop icon. It is off by default. The icon uses a 40-pixel logical size, scales with Windows display settings and sits above the taskbar. It restores the existing FishBowl window with one click, stays available while minimized and closes when FishBowl exits. It does not enable startup with Windows or require Aquarium. Right-click the icon for its settings.

Choose the app icon or import a local PNG/GIF character. FishBowl copies the selected image into its own profile so moving the original does not break the launcher. Turn off **Animate character GIFs** for a still image. Images are limited to 4 MB, 1024 × 1024 pixels, 300 frames and 32 million total frame pixels. If a saved character is unavailable, the app icon is used.

**Get Dragon Quest slime GIF** downloads a transparent 48 × 48 idle animation only when clicked. Source: [Dragon Quest Wiki / Square Enix](https://dragonquest.fandom.com/wiki/File:DQERDTRI_HD2D_-_Slime_idle.gif). The original GIF format is requested explicitly because the image host may otherwise send WebP. The image is not bundled with the program. Custom images and launcher preferences remain local, outside the game library schema. Unsupported or unreadable launcher preferences are preserved and editing is disabled. A failed download retains the current appearance.

Apply and competing character choices wait until the download finishes. Closing the picker cancels the request without saving a new character; stalled transfers also stop after 30 seconds.

## Play fitting

The Play header has a visible **Show/Hide emulator controls** action. It switches the existing native menu and toolbar view without launching another emulator. Custom edge crops are suspended while controls are visible. The header owns its wrapping and More menu; generic overflow handling must not hide its buttons.

DeSmuME executables automatically keep their initial client-area proportions in Play, including fullscreen. This supports the emulator's initial vertical, horizontal or rotated layout without hard-coding a DS screen arrangement. **More → Session settings → Game view settings → Keep emulator screen proportions** overrides this per emulator. Start FishBowl's session again after changing DeSmuME's screen arrangement so the initial proportions can be measured again. FishBowl does not rewrite emulator configuration or touch games/saves.

Native no-game DeSmuME acceptance is optional:

```powershell
./windows/Build.ps1
& './windows/Run DeSmuME Acceptance.ps1' -EmulatorPath 'C:\path\DeSmuME_0.9.13_x64.exe'
```

The check launches an isolated copy of the supplied executable with no game loaded, reserves space for FishBowl's header/status, checks fullscreen viewport containment and each native menu item, detaches and closes normally. It does not certify game rendering, touchscreen input, audio, GPU backends or every DPI/monitor layout. No emulator executable is committed or distributed by the check. Full Windows regressions, both text-overflow audits and shared/Linux CI remain merge gates.
