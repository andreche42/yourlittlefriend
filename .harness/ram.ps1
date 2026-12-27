param($scenario)
Add-Type 'using System;using System.Runtime.InteropServices;public class M{[DllImport("user32.dll")]public static extern bool SetCursorPos(int x,int y);}'
$d="$env:APPDATA\yourlittlefriend"; $r=@()
foreach($v in 'old','new','old','new'){
 Remove-Item $d -Recurse -Force -EA 0; mkdir $d -Force|Out-Null
 [IO.File]::WriteAllText("$d\settings.json",'{"Onboarded":true,"Name":"A","Language":"it","AutoUpdate":false,"WeatherOn":false,"LastVersion":"'+$(if($v -eq 'old'){'2.2.1'}else{'2.3.0'})+'"}')
 if($scenario -eq 'ring'){[IO.File]::WriteAllText("$d\reminders.json",'[{"Text":"prova","At":"2026-01-01T10:00:00"}]')}
 [M]::SetCursorPos(500,600)|Out-Null
 $p=Start-Process "$PWD\$v\YourLittleFriend.exe" -PassThru; Start-Sleep 20
 [M]::SetCursorPos(512,15)|Out-Null; Start-Sleep 3; [M]::SetCursorPos(500,600)|Out-Null; Start-Sleep 22
 $m=(Get-CimInstance Win32_PerfRawData_PerfProc_Process -Filter "IDProcess=$($p.Id)").WorkingSetPrivate/1MB
 $r+="$v $([math]::Round($m,1))"; Stop-Process -Id $p.Id -Force; Start-Sleep 1 }
"::notice::RAM $scenario "+($r -join ' | ')
