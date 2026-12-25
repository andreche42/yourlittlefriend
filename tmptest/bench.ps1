$ErrorActionPreference='Stop'; $dir="$env:APPDATA\yourlittlefriend"; New-Item -ItemType Directory -Force $dir|Out-Null; $o=@()
git worktree add "$env:RUNNER_TEMP\old" 2.0.0
foreach($x in @(@('2.0.0',"$env:RUNNER_TEMP\old"),@('2.1.0',(Get-Location).Path))){ dotnet publish "$($x[1])\yourlittlefriend.csproj" -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:DebugType=none -o "$env:RUNNER_TEMP\p$($x[0])"|Out-Host
 $e="$env:RUNNER_TEMP\p$($x[0])\YourLittleFriend.exe"; $o+="$($x[0]) exe $([math]::Round((Get-Item $e).Length/1MB,1))MB"
 foreach($st in 'notch','bubble'){ '{"Onboarded":true,"LastVersion":"'+$x[0]+'","Name":"t","Language":"it","AutoUpdate":false,"Style":"'+$st+'"}'|Set-Content "$dir\settings.json"
  $p=Start-Process $e -PassThru; Start-Sleep 75; $p.Refresh(); $c=$p.TotalProcessorTime.TotalMilliseconds; $t=[Diagnostics.Stopwatch]::StartNew(); Start-Sleep 25; $p.Refresh()
  $o+='{0} {1}: cpu {2:n1}% ram {3:n0}' -f $x[0],$st,(($p.TotalProcessorTime.TotalMilliseconds-$c)/$t.ElapsedMilliseconds*100),((Get-CimInstance Win32_PerfFormattedData_PerfProc_Process -Filter "IDProcess=$($p.Id)").WorkingSetPrivate/1MB)
  Stop-Process $p -Force; Start-Sleep 2 } }
"::notice title=bench::"+(($o -join "`n").Replace('%','%25').Replace("`n",'%0A'))
