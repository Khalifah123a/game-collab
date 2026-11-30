$ErrorActionPreference = 'Stop'
$packetRoot = (Resolve-Path (Join-Path $PSScriptRoot '../..')).Path
$compiler = Join-Path $env:WINDIR 'Microsoft.NET/Framework64/v4.0.30319/csc.exe'
$outputExe = Join-Path $packetRoot 'artifacts/ModularAnimationChecks.exe'
New-Item -ItemType Directory -Path (Join-Path $packetRoot 'artifacts') -Force | Out-Null
& $compiler /nologo /r:Microsoft.CSharp.dll "/out:$outputExe" `
    (Join-Path $PSScriptRoot 'ModularAnimationChecks.cs')
if ($LASTEXITCODE -ne 0) { throw 'Modular animation checks compilation failed.' }
& $outputExe
if ($LASTEXITCODE -ne 0) { throw 'Modular animation checks failed.' }
