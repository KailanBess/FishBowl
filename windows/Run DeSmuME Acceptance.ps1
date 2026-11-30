param([Parameter(Mandatory=$true)][string]$EmulatorPath)
$ErrorActionPreference = 'Stop'
# Copy only the user's executable to an isolated temporary profile. Never copy games or saves.
$fixture = Join-Path ([IO.Path]::GetTempPath()) ('FB-DeSmuME-' + [Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $fixture | Out-Null
$emulatorCopy = Join-Path $fixture 'DeSmuME_0.9.13_x64.exe'
Copy-Item -LiteralPath $EmulatorPath -Destination $emulatorCopy
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'FishBowl.exe') -Destination $fixture
$compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$test = Join-Path $fixture 'DeSmuMeAcceptance.exe'
& $compiler /nologo /r:System.Windows.Forms.dll /r:System.Drawing.dll "/r:$fixture\FishBowl.exe" "/out:$test" (Join-Path $PSScriptRoot 'Tests\DeSmuMeAcceptance.cs')
if ($LASTEXITCODE -ne 0) { throw 'Native acceptance check compilation failed.' }
$process = Start-Process -FilePath $test -ArgumentList ('"' + $emulatorCopy + '"') -WorkingDirectory $fixture -WindowStyle Hidden -PassThru -RedirectStandardOutput (Join-Path $fixture 'result.txt') -RedirectStandardError (Join-Path $fixture 'error.txt')
$process.WaitForExit()
Get-Content -LiteralPath (Join-Path $fixture 'result.txt'), (Join-Path $fixture 'error.txt')
Write-Output "Native acceptance records: $fixture"
if ($process.ExitCode -ne 0) { throw 'DeSmuME native acceptance check failed.' }
