param([string]$OutputDirectory = (Join-Path $PSScriptRoot '../artifacts/windows'), [string]$ExpectedVersion)
$ErrorActionPreference = 'Stop'
$repository = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$changes = & git -C $repository status --porcelain
if ($LASTEXITCODE -ne 0 -or $changes) { throw 'Commit source changes before packaging so the app and source archive match.' }
& (Join-Path $PSScriptRoot 'Build.ps1')
$signed = & (Join-Path $PSScriptRoot 'Sign-Optional.ps1') -Files @((Join-Path $PSScriptRoot 'FishBowl.exe'), (Join-Path $PSScriptRoot 'FishBowl Setup.exe'))
$app = Join-Path $PSScriptRoot 'FishBowl.exe'
$setup = Join-Path $PSScriptRoot 'FishBowl Setup.exe'
$version = [Diagnostics.FileVersionInfo]::GetVersionInfo($app).ProductVersion
$version = ($version -split '\+')[0] -replace '\.0$',''
if ($ExpectedVersion -and $version -ne $ExpectedVersion) { throw "App version $version differs from requested version $ExpectedVersion." }
$setupVersion = [Diagnostics.FileVersionInfo]::GetVersionInfo($setup).ProductVersion -replace '\.0$',''
if ($setupVersion -ne $version) { throw 'App and installer versions differ.' }
$output = [IO.Path]::GetFullPath($OutputDirectory)
New-Item -ItemType Directory -Path $output -Force | Out-Null
$bundle = Join-Path $output ('FishBowl-' + $version)
$expectedNames = @('FishBowl.exe','FishBowl Setup.exe','FishBowl.ico','Uninstall FishBowl.bat','Uninstall FishBowl.ps1','README.md')
if (Test-Path -LiteralPath $bundle) {
 $extra = Get-ChildItem -LiteralPath $bundle -Force | Where-Object { $_.PSIsContainer -or $_.Name -notin $expectedNames }
 if ($extra) { throw 'Existing bundle contains unrelated files; choose a fresh output directory.' }
}
New-Item -ItemType Directory -Path $bundle -Force | Out-Null
foreach ($name in @('FishBowl.exe','FishBowl Setup.exe','FishBowl.ico','Uninstall FishBowl.bat','Uninstall FishBowl.ps1')) {
 Copy-Item -LiteralPath (Join-Path $PSScriptRoot $name) -Destination (Join-Path $bundle $name) -Force
}
@"
# FishBowl $version

Run FishBowl.exe, or keep these six files together and run FishBowl Setup.exe to install.

Home and appearance settings offer Compact/Standard/Roomy control spacing, Harmonized/Original color blending, theme samples, restrained accents, cover proportions, card ordering and accessibility presets. Compact spacing keeps your selected font and text size. Game tools includes native imports, Steam discovery, launch profiles, mod backups and rollback, media links, save history and play insights. Integrations includes reviewed metadata catalogs, declarative extensions, RetroAchievements progress and a paired read-only browser companion. API keys and pairing addresses stay private; online progress needs your own RetroAchievements account.

Game titles and artwork are stored in the library without renaming game files. Removing games/emulators supports Undo. Review mod changes and save restore destinations before applying them. Game files and emulator programs are supplied separately.

Source and platform build instructions are in the accompanying Source archive and the repository README.

Play opens compatible emulator windows inside FishBowl. Move window reveals a draggable title bar within Play; Fit to Play restores the full viewport. Positions are retained for each running session, stay within Play when resizing, and return after fullscreen. Switching Home, Library or Emulators leaves sessions running. Full screen expands Play; Exit full screen returns to the normal window. Open in window restores the emulator window. Closing FishBowl asks before closing running games. Close games and exit requests normal emulator shutdown; Cancel keeps playing and Keep games running restores their windows. Save/exit prompts are honored without force termination. Game view settings in More hides standard menus and lets you save toolbar/status edge sizes per emulator. Some elevated or renderer-managed windows require external mode. Share session selects the running game, opens its own window for sharing and returns it to Play when sharing closes. More opens session details, recovery guidance and a read-only Performance and battery panel. CPU uses verified consecutive session-process samples normalized to logical processors; memory is summed process working sets. Missing readings stay unknown and Windows battery values remain estimates. This panel does not measure FPS, GPU, temperature or power consumption and changes no tuning settings.

The Web workspace and browser settings have been removed. Documentation, saved website links and remote-play clients open in the system default browser. Existing browser data and optional saved preferences are retained without being used or deleted.

Remote couch play includes a browser media client and host-approved keyboard controls. It requires a LiveKit deployment and the private token service described in remote-play/README.md in the Source archive. This package does not deploy the service or include credentials. Live streaming and emulator key mappings require a two-device test; Linux can join as a browser guest.
"@ | Set-Content -LiteralPath (Join-Path $bundle 'README.md') -Encoding UTF8
$commit = & git -C $repository rev-parse HEAD
if ($LASTEXITCODE -ne 0) { throw 'Cannot identify the packaged source commit.' }
@{ version=$version; sourceCommit=$commit; appFile='FishBowl.exe'; installerFile='FishBowl Setup.exe'; appFiles=$expectedNames; sourceOnly=$false; signed=[bool]$signed } |
 ConvertTo-Json -Depth 4 | Set-Content -LiteralPath (Join-Path $output 'BUILD-INFO.json') -Encoding UTF8
@"
# FishBowl $version

Download **FishBowl-$version.zip** for the Windows app. Extract it, keep the six files together, and run FishBowl.exe or FishBowl Setup.exe.

**FishBowl-$version-Source.zip** contains source code for contributors. Build instructions are in its README; it does not include compiled executables. The Linux archive is a separate executable build.

Windows 1.34.0 adds an optional desktop corner launcher with app artwork, custom PNG/GIF characters and an explicit transparent Dragon Quest slime download. GIF frame streams stay alive, downloads cancel when the picker closes, and Apply waits for completion. Play exposes emulator controls, fixes conflicting header overflow and preserves DeSmuME screen proportions in fullscreen. Existing Performance and battery observations remain available. Unknown readings retain their meaning; no FPS/GPU/temperature claims are made. The C# 5 sampler is shared and covered by both platforms. Existing Settings → Readiness remains available for missing paths, private compatibility reports and save recovery. Remote couch play can test the token-service health protocol without creating a session. Optional Aquarium quiet hours defer informational notices, and a profile lease prevents conflicting editors. Existing movable Play windows, gallery workspaces and external web links remain. Linux behavior is unchanged. BUILD-INFO.json records the actual publisher-signature state; missing signing configuration leaves an unsigned build. Physical emulator/controller, two-device streaming and independent security acceptance remain external checks.
"@ | Set-Content -LiteralPath (Join-Path $output 'RELEASE-NOTES.md') -Encoding UTF8
$zip = Join-Path $output ('FishBowl-' + $version + '.zip')
Compress-Archive -LiteralPath $bundle -DestinationPath $zip -Force
$source = Join-Path $output ('FishBowl-' + $version + '-Source.zip')
& git -C (Join-Path $PSScriptRoot '..') archive --format=zip "--output=$source" HEAD
if ($LASTEXITCODE -ne 0) { throw 'Source packaging failed.' }
$hashes = @($zip,$source,(Join-Path $output 'BUILD-INFO.json'),(Join-Path $output 'RELEASE-NOTES.md')) | ForEach-Object { $hash = Get-FileHash -LiteralPath $_ -Algorithm SHA256; $hash.Hash.ToLowerInvariant() + '  ' + [IO.Path]::GetFileName($_) }
$hashes | Set-Content -LiteralPath (Join-Path $output 'SHA256SUMS.txt') -Encoding ASCII
Write-Output "Complete app and source bundles: $output"
