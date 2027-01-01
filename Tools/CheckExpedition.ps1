$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot
$version = ((Get-Content "$root/ProjectSettings/ProjectVersion.txt")[0] -split ' ')[1]
$mono = "$env:ProgramFiles/Unity/Hub/Editor/$version/Editor/Data/MonoBleedingEdge"
New-Item -ItemType Directory -Force "$root/Out" | Out-Null
& "$mono/bin/mono.exe" "$mono/lib/mono/4.5/mcs.exe" -langversion:latest "$root/Assets/RuneTD/Expedition.cs" "$root/Assets/RuneTD/Inventory.cs" "$PSScriptRoot/CheckExpedition.cs" "-out:$root/Out/CheckExpedition.exe"
if ($LASTEXITCODE) { throw "Compile failed" }
& "$mono/bin/mono.exe" "$root/Out/CheckExpedition.exe"
if ($LASTEXITCODE) { throw "Checks failed" }
