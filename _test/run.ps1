$ErrorActionPreference='Continue'
$d="$env:APPDATA\yourlittlefriend"; $env:H_OUT="$env:RUNNER_TEMP\out"; New-Item -ItemType Directory -Force $env:H_OUT,$d | Out-Null
$exe="..\harness\bin\Release\net8.0-windows10.0.19041.0\harness.exe"
function Seed($h){ Remove-Item "$d\*" -Recurse -Force -EA 0; ($h | ConvertTo-Json) | Set-Content "$d\settings.json" }
function Go($p,$s){ $x=Start-Process $exe $p -PassThru; if(-not $x.WaitForExit($s*1000)){ $x.Kill(); Add-Content "$env:H_OUT\log.txt" "FAIL timeout $p" } }
Seed @{Name='Andre';Language='it';Onboarded=$true;LastVersion='2.1.0';Theme='ocean'}
Go one 120
Seed @{Name='Altro';Language='it';Onboarded=$true;LastVersion='2.1.0';Theme='dark';DeepLKey='locale'}
Go two 60; Start-Sleep 3
Go three 40
Seed @{Name='Andre';Language='en';Onboarded=$true;LastVersion='2.1.0';Theme='light'}
Go mem 100
Get-Content "$env:H_OUT\log.txt"
