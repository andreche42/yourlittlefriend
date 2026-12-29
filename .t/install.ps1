# installa la 3.2.0 pubblicata, la usa, ci mette sopra quella nuova, controlla i dati, disinstalla
$ErrorActionPreference='Continue'; $out="$pwd\res"; ni -it d $out -Force | Out-Null; $log="$out\install.txt"
function L($s){ Add-Content $log "$s" -Encoding utf8; Write-Host $s }
Add-Type -A System.Windows.Forms,System.Drawing
Add-Type 'using System;using System.Runtime.InteropServices;public class U{[DllImport("user32.dll")]public static extern bool SetCursorPos(int x,int y);[DllImport("user32.dll")]public static extern void mouse_event(uint f,int x,int y,int d,UIntPtr e);}'
function Shot($n){ $s=[Windows.Forms.Screen]::PrimaryScreen.Bounds; $b=New-Object Drawing.Bitmap $s.Width,$s.Height; [Drawing.Graphics]::FromImage($b).CopyFromScreen(0,0,0,0,$b.Size); $b.Save("$out\$n.png"); $b }
$data="$env:APPDATA\yourlittlefriend"; $exe="$env:APPDATA\YourLittleFriend\YourLittleFriend.exe"
function Usa($n){
  $sw=[Diagnostics.Stopwatch]::StartNew(); $p=Start-Process $exe -PassThru; $a=Shot 'x'; $m=[int]([Windows.Forms.Screen]::PrimaryScreen.Bounds.Width/2); while($sw.Elapsed.TotalSeconds -lt 40){sleep -m 50; $q=New-Object Drawing.Bitmap 1,1; [Drawing.Graphics]::FromImage($q).CopyFromScreen($m+90,8,0,0,$q.Size); if($q.GetPixel(0,0) -ne $a.GetPixel($m+90,8)){break}}; $t=$sw.ElapsedMilliseconds
  sleep 20; $p.Refresh(); $c=$p.TotalProcessorTime.TotalMilliseconds; sleep 15; $p.Refresh(); $cpu=($p.TotalProcessorTime.TotalMilliseconds-$c)/150
  $ram=(Get-CimInstance Win32_PerfFormattedData_PerfProc_Process -Filter "IDProcess=$($p.Id)").WorkingSetPrivate/1MB
  L ("{0}: finestra dopo {1} ms, RAM {2:n1} MB, CPU {3:n2}% di un core, viva={4}, versione {5}" -f $n,$t,$ram,$cpu,(-not $p.HasExited),$p.MainModule.FileVersionInfo.ProductVersion); return $p }
# il mouse sul notch lo apre: si contano i punti dello schermo che cambiano nella zona del pannello
function Hover($n){ [U]::SetCursorPos(300,500); [U]::mouse_event(1,1,0,0,[UIntPtr]::Zero); sleep 3; $a=Shot "$n-chiuso"; $m=[int]([Windows.Forms.Screen]::PrimaryScreen.Bounds.Width/2); [U]::SetCursorPos($m,10); [U]::mouse_event(1,1,0,0,[UIntPtr]::Zero); sleep 2; $b=Shot "$n-aperto"
  $k=0; for($x=$m-250;$x -lt $m+250;$x+=10){ for($y=60;$y -lt 160;$y+=10){ if($a.GetPixel($x,$y) -ne $b.GetPixel($x,$y)){$k++} } }; L "${n}: apertura col mouse, punti cambiati $k su 500"; [U]::SetCursorPos(300,600); [U]::mouse_event(1,1,0,0,[UIntPtr]::Zero); sleep 2 }
iwr https://github.com/andreche42/yourlittlefriend/releases/download/3.2.0/YourLittleFriend-setup-3.2.0.exe -OutFile old.exe
$new=(gi dist\*.exe | select -First 1).FullName
L "installer: vecchio $((gi old.exe).Length) nuovo $((gi $new).Length)"
$sil='/VERYSILENT','/SUPPRESSMSGBOXES','/NORESTART','/NOCANCEL','/SP-'
$i=Start-Process old.exe -ArgumentList ($sil+'/TASKS=startup,desktopicon') -Wait -PassThru; L "installa 3.2.0: $($i.ExitCode), exe $((gi $exe).Length)"
ni -it d $data -Force | Out-Null
'{"Name":"Prova","City":"Roma","Lat":41.89,"Lon":12.51,"Language":"it","LastVersion":"3.2.0","Onboarded":true,"CountMe":false,"AutoUpdate":false,"Theme":"dark"}' | Set-Content "$data\settings.json" -Encoding ascii
'[{"Kind":"text","Value":"nota da tenere","At":"2026-12-28T10:00:00+01:00"}]' | Set-Content "$data\holder.json" -Encoding ascii
'{"Won":{"hello":"2026-12-20T10:00:00+01:00","dj":"2026-12-21T10:00:00"},"Count":{"chatty":3},"Seen":{"wiki":["Roma"]},"LastDay":"2026-12-28"}' | Set-Content "$data\trophies.json" -Encoding ascii
'[{"Text":"tra anni","At":"2031-01-01T10:00:00+01:00"}]' | Set-Content "$data\reminders.json" -Encoding ascii
New-ItemProperty HKCU:\Software\Microsoft\Windows\CurrentVersion\Run -Name yourlittlefriend -Value "`"$exe`"" -Force | Out-Null
$lnk=(New-Object -ComObject WScript.Shell).CreateShortcut("$([Environment]::GetFolderPath('Desktop'))\YourLittleFriend.lnk"); $lnk.TargetPath=$exe; $lnk.Save()
$p=Usa 'vecchia'; Hover 'vecchia'
$p2=Start-Process $exe -PassThru; sleep 6; L "seconda copia si chiude da sola: $($p2.HasExited)"
# lo stesso comando che usa l'app quando si aggiorna da sola, con l'app aperta
$bat="$pwd\update.cmd"; "@echo off`r`n`"$new`" $($sil -join ' ')`r`nif exist `"$exe`" ( start `"`" `"$exe`" )" | Set-Content $bat -Encoding ascii
Start-Process cmd.exe -ArgumentList "/c call `"$bat`"" -WindowStyle Hidden; $sw=[Diagnostics.Stopwatch]::StartNew()
while($sw.Elapsed.TotalSeconds -lt 120){ sleep 2; $n=@(Get-Process YourLittleFriend -EA SilentlyContinue | ? {$_.Id -ne $p.Id}); if($n.Count -and $p.HasExited){break} }; sleep 12
$n=@(Get-Process YourLittleFriend -EA SilentlyContinue); L "dopo l'aggiornamento: aperta=$($n.Count) vecchia chiusa=$($p.HasExited) versione $($n[0].MainModule.FileVersionInfo.ProductVersion) exe $((gi $exe).Length)"
Shot 'aggiornata' | Out-Null
L ("portafile: " + (Get-Content "$data\holder.json" -Raw)); L ("trofei: " + (Get-Content "$data\trophies.json" -Raw)); L ("promemoria: " + (Get-Content "$data\reminders.json" -Raw))
$s=Get-Content "$data\settings.json" -Raw | ConvertFrom-Json; L "impostazioni: $($s.Name) $($s.City) $($s.CountMe) $($s.Onboarded)"
L "avvio automatico: $((gp HKCU:\Software\Microsoft\Windows\CurrentVersion\Run).yourlittlefriend) icona: $(Test-Path "$([Environment]::GetFolderPath('Desktop'))\YourLittleFriend.lnk")"
Stop-Process -Name YourLittleFriend -Force; sleep 2
foreach($k in 1..2){ $p=Usa "nuova $k"; Hover "nuova$k"; Stop-Process $p -Force; sleep 2 }
Move-Item $data\settings.json "$pwd\s.bak"; $p=Start-Process $exe -PassThru; sleep 10; Shot 'primo-avvio' | Out-Null; $p.Refresh(); L "primo avvio: viva=$(-not $p.HasExited) finestra=$($p.MainWindowTitle)"; Stop-Process $p -Force; sleep 1; Move-Item "$pwd\s.bak" $data\settings.json -Force
$ev=Get-WinEvent -FilterHashtable @{LogName='Application';ProviderName='.NET Runtime','Application Error';StartTime=(Get-Date).AddMinutes(-30)} -EA SilentlyContinue | ? {$_.Message -match 'YourLittleFriend'} | % {($_.Message -split "`n")[0..5] -join ' '}
L "errori registrati da windows: $(@($ev).Count) $($ev -join ' || ')"
$i=Start-Process "$env:APPDATA\YourLittleFriend\unins000.exe" -ArgumentList '/VERYSILENT' -Wait -PassThru; sleep 6
L "disinstalla: $($i.ExitCode) exe resta=$(Test-Path $exe)"
$tx=Get-Content $log -Raw -Encoding utf8
$t=$tx.Trim() -replace '%','%25' -replace "`r",'' -replace "`n",'%0A'; Write-Host "::notice title=installer::$t"
$e=@()
if($tx -notmatch 'nota da tenere' -or $tx -notmatch 'tra anni' -or $tx -notmatch 'impostazioni: Prova Roma'){$e+='dati persi'}
if($tx -notmatch 'aperta=1 vecchia chiusa=True versione 3\.2\.1'){$e+='aggiornamento non riuscito'}
if($tx -notmatch 'avvio automatico: "' -or $tx -notmatch 'icona: True'){$e+='avvio automatico o icona persi'}
if($tx -match 'viva=False'){$e+='app chiusa da sola'}
if($tx -notmatch 'registrati da windows: 0'){$e+='errori di windows'}
if($tx -notmatch 'disinstalla: 0 exe resta=False'){$e+='disinstallazione'}
if($e){ Write-Host "::error title=installer::$($e -join ', ')"; exit 1 }
