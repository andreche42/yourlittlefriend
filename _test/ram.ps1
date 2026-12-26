param($job)
$d="$env:APPDATA\yourlittlefriend"; New-Item -ItemType Directory -Force $d,"$env:RUNNER_TEMP\out" | Out-Null
$out=@()
function One($tag,$exe,$won){
  Remove-Item "$d\*" -Recurse -Force -EA 0
  @{Name='Andre';Language='it';Onboarded=$true;LastVersion='2.1.0';Theme='ocean';Gear=$(if($won){'bowtie'}else{''})}|ConvertTo-Json|Set-Content "$d\settings.json"
  if($won){ '{"Won":{"stylist":"2026-12-26T10:00:00","hello":"2026-12-26T10:00:00","clean":"2026-12-26T10:00:00"},"Count":{"dj":40},"Seen":{},"LastDay":"2026-12-26"}'|Set-Content "$d\trophies.json" }
  $p=Start-Process $exe -PassThru; Start-Sleep 40
  $c0=(Get-Process -Id $p.Id).TotalProcessorTime.TotalSeconds; $v=@()
  1..4|%{ Start-Sleep 5; $v+=(Get-CimInstance Win32_PerfFormattedData_PerfProc_Process -Filter "IDProcess=$($p.Id)").WorkingSetPrivate/1MB }
  $cpu=((Get-Process -Id $p.Id).TotalProcessorTime.TotalSeconds-$c0)/20*100
  Stop-Process -Id $p.Id -Force; Start-Sleep 2
  $script:out+=("$tag ram {0:0.0} cpu {1:0.0}" -f ($v|Measure-Object -Average).Average,$cpu)
}
$a="..\old\out\YourLittleFriend.exe"; $b="..\new\YourLittleFriend.exe"
One 'scarto' $a $false
if($job%2){ $seq='old','new','fresh','fresh','new','old' } else { $seq='fresh','new','old','old','new','fresh' }
foreach($s in $seq){ if($s -eq 'old'){One old $a $false}elseif($s -eq 'new'){One new $b $true}else{One fresh $b $false} }
$out -join ' | ' | Tee-Object "$env:RUNNER_TEMP\out\log.txt"
