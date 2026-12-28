Add-Type -AssemblyName UIAutomationClient,UIAutomationTypes,System.Windows.Forms,System.Drawing
$A=[System.Windows.Automation.AutomationElement]; $root=$A::RootElement
$sf="$env:APPDATA\yourlittlefriend\settings.json"; $U='http://localhost:8799/persone'
function Serv { $script:w = Start-Process cmd -ArgumentList '/c',"npx wrangler dev --config $PWD\contatore\wrangler.jsonc --port 8799 --persist-to C:\w\st > C:\w\log.txt 2>&1" -WorkingDirectory C:\w -PassThru -WindowStyle Hidden
  for($i=0;$i -lt 60;$i++){ try { Invoke-RestMethod $U | Out-Null; return } catch { Start-Sleep 1 } }; "contatore non parte"; Get-Content C:\w\log.txt }
function Giu { taskkill /T /F /PID $w.Id | Out-Null; Get-Process workerd -ea 0 | Stop-Process -Force; Start-Sleep 1 }
function N { (Invoke-RestMethod $U).persone }
function El($id,$t=15){ for($i=0;$i -lt $t*4;$i++){ $e=$root.FindFirst('Descendants',(New-Object System.Windows.Automation.AndCondition((New-Object System.Windows.Automation.PropertyCondition($A::ProcessIdProperty,$script:p.Id)),(New-Object System.Windows.Automation.OrCondition((New-Object System.Windows.Automation.PropertyCondition($A::AutomationIdProperty,$id)),(New-Object System.Windows.Automation.PropertyCondition($A::NameProperty,$id)))))));
  if($e){return $e}; Start-Sleep -m 250 }; "MANCA $id" | Out-Host }
function Click($id){ $e=El $id; $e.GetCurrentPattern([System.Windows.Automation.InvokePattern]::Pattern).Invoke(); Start-Sleep -m 700 }
function Shot($n,$id){ Start-Sleep -m 500; $e=El $id; while($e.Current.ControlType.ProgrammaticName -ne 'ControlType.Window'){ $e=[System.Windows.Automation.TreeWalker]::ControlViewWalker.GetParent($e) }
  $r=$e.Current.BoundingRectangle; $b=New-Object System.Drawing.Bitmap([int]$r.Width,[int]$r.Height); [System.Drawing.Graphics]::FromImage($b).CopyFromScreen([int]$r.X,[int]$r.Y,0,0,$b.Size); $b.Save("$PWD\prova\$n.png") }
function Via { $script:p=Start-Process C:\app\YourLittleFriend.exe -PassThru }
function Ferma { Stop-Process $p -Force; Start-Sleep 1 }
function S { $j=Get-Content $sf -Raw -Encoding UTF8 | ConvertFrom-Json; "  CountMe=$($j.CountMe) Counted=$($j.Counted) codice=$($j.CountId.Length) caratteri, contatore=$(try{N}catch{'giu'})" }
function Cambia($h){ $j=Get-Content $sf -Raw -Encoding UTF8 | ConvertFrom-Json; foreach($k in $h.Keys){ $j.$k=$h[$k] }; [IO.File]::WriteAllText($sf,($j|ConvertTo-Json)) }
New-Item HKCU:\Software\yourlittlefriend -Force | Out-Null; Set-ItemProperty HKCU:\Software\yourlittlefriend Language it
Serv; "inizio: $(N)"
"1 primo avvio, si"; Via; $null=El NameIn; Click BNext; Click BSkip; Click BSkip; Click BSkip; Shot 1-domanda BNext; Click BNext; Shot 2-fine BNext; Click BNext; Start-Sleep 4; S; Ferma
"2 riavvio: non richiede e non riconta"; Via; Start-Sleep 7; if($root.FindFirst('Descendants',(New-Object System.Windows.Automation.PropertyCondition($A::NameProperty,'Sì, contami')))){"ERRORE: richiede"}; S; Ferma
"3 dopo l'aggiornamento (altra persona)"; Cambia @{CountMe=$null;Counted=$false;CountId='';LastVersion='3.0.0'}; Via; Shot 3-novita BOk; Click BOk; $null=El 'Sì, contami'; Shot 4-dopo-aggiornamento 'Sì, contami'
[System.Windows.Forms.SendKeys]::SendWait('{ENTER}'); Start-Sleep 1; "  dopo Invio:"; S; Click 'No, grazie'; Start-Sleep 2; "  dopo no:"; S; Ferma
$env:YLF_SET='1'
function Imp($foto){ Via; $n=El 'Info e aggiornamenti'; $n.GetCurrentPattern([System.Windows.Automation.SelectionItemPattern]::Pattern).Select(); Start-Sleep -m 500; (El CountCb).GetCurrentPattern([System.Windows.Automation.TogglePattern]::Pattern).Toggle(); if($foto){Shot $foto CountCb}; Click BSave; Start-Sleep 4; S; Ferma }
"4 acceso dalle impostazioni"; Imp 5-impostazioni
"5 spento dalle impostazioni"; Imp
"6 acceso col contatore spento"; Giu; Imp; Serv; $env:YLF_SET=''; Via; Start-Sleep 7; "  al riavvio, contatore tornato:"; S; Ferma; Giu
