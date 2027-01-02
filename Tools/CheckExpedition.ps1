$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot
$version = ((Get-Content "$root/ProjectSettings/ProjectVersion.txt")[0] -split ' ')[1]
$mono = "$env:ProgramFiles/Unity/Hub/Editor/$version/Editor/Data/MonoBleedingEdge"
New-Item -ItemType Directory -Force "$root/Out" | Out-Null
$simulation = 'Expedition', 'Characters', 'Passives', 'Outlands', 'Inventory', 'BagLayout', 'Market', 'Storage', 'MineMap', 'MineDefense', 'Threat', 'Contacts', 'Loot', 'Builders', 'Echoes', 'Contracts', 'TowerTree', 'Gear', 'Workshop', 'Zones', 'Quests', 'Surveys', 'Ticket', 'RuneRules', 'RuneEffects', 'TowerCatalog', 'StatPool', 'CombatActions', 'Defenses', 'EnemyMoves', 'WavePlan', 'CombatMeter', 'Grants' | ForEach-Object { "$root/Assets/RuneTD/$_.cs" }
& "$mono/bin/mono.exe" "$mono/lib/mono/4.5/mcs.exe" -langversion:latest -r:System.Web.Extensions $simulation "$PSScriptRoot/CheckExpedition.cs" "$PSScriptRoot/CheckThreat.cs" "$PSScriptRoot/CheckLoot.cs" "$PSScriptRoot/CheckBuilders.cs" "$PSScriptRoot/CheckContracts.cs" "$PSScriptRoot/CheckTrees.cs" "$PSScriptRoot/CheckGear.cs" "$PSScriptRoot/CheckZones.cs" "$PSScriptRoot/CheckQuests.cs" "$PSScriptRoot/CheckSurveys.cs" "$PSScriptRoot/CheckRunes.cs" "$PSScriptRoot/CheckEngine.cs" "-out:$root/Out/CheckExpedition.exe"
if ($LASTEXITCODE) { throw "Compile failed" }
& "$mono/bin/mono.exe" "$root/Out/CheckExpedition.exe" "$root/Assets/RuneTD/Resources/Runes.json"
if ($LASTEXITCODE) { throw "Checks failed" }
