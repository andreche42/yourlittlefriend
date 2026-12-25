param([string]$only)
$ErrorActionPreference = 'Stop'
$root = (Get-Location).Path
$iscc = "${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe"
$dir = "$env:APPDATA\yourlittlefriend"; New-Item -ItemType Directory -Force $dir | Out-Null
$out = [System.Collections.Generic.List[string]]::new()
$out.Add("cores=$env:NUMBER_OF_PROCESSORS ram measured after ~75s, cpu = % of ONE core over 20s")

function Edit($f, $from, $to) {
  $t = [IO.File]::ReadAllText($f); if (-not $t.Contains($from)) { throw "pattern missing in $f : $from" }
  [IO.File]::WriteAllText($f, $t.Replace($from, $to))
}
function Blink($w) {
  Edit "$w\Mascot.xaml.cs" 'EyeSc.BeginAnimation(ScaleTransform.ScaleYProperty, Keys(true, (0, 1), (3000, 1), (3080, .1), (3200, 1), (3300, 1)));' '{ var bt = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(3300) }; bt.Tick += (_, _) => { if (IsVisible) EyeSc.BeginAnimation(ScaleTransform.ScaleYProperty, Keys(false, (0, 1), (80, .1), (200, 1))); }; bt.Start(); }'
  Edit "$w\Mascot.xaml.cs" 'void StartBlink() =>' 'void StartBlink()'
}
function Fps($w) {
  Edit "$w\App.xaml.cs" 'base.OnStartup(e);' 'base.OnStartup(e); System.Windows.Media.Animation.Timeline.DesiredFrameRateProperty.OverrideMetadata(typeof(System.Windows.Media.Animation.Timeline), new FrameworkPropertyMetadata(30));'
}
$variants = [ordered]@{
  base      = @{ }
  blink     = @{ patch = { param($w) Blink $w } }
  fps30     = @{ patch = { param($w) Fps $w } }
  sensors   = @{ patch = { param($w) Edit "$w\MainWindow.xaml.cs" 'watch.Start();' '' } }
  lang      = @{ args = @('-p:SatelliteResourceLanguages=it%3Ben') }
  gc        = @{ args = @('-p:ConcurrentGarbageCollection=false', '-p:TieredPGO=false') }
  r2r       = @{ args = @('-p:PublishReadyToRun=true') }
  shared    = @{ fd = $true }
  net10     = @{ patch = { param($w) Edit "$w\yourlittlefriend.csproj" 'net8.0-windows' 'net10.0-windows' } }
  combo     = @{ patch = { param($w) Blink $w; Fps $w }; args = @('-p:SatelliteResourceLanguages=it%3Ben', '-p:ConcurrentGarbageCollection=false', '-p:TieredPGO=false') }
}
function Measure-App($exe, $style) {
  '{"Onboarded":true,"LastVersion":"9.9.9","Name":"t","Language":"it","AutoUpdate":false,"Style":"' + $style + '"}' | Set-Content "$dir\settings.json"
  $sw = [Diagnostics.Stopwatch]::StartNew()
  $p = Start-Process $exe -PassThru
  $start = $null
  while ($sw.Elapsed.TotalSeconds -lt 30) { $p.Refresh(); if ($p.HasExited) { return "EXITED $($p.ExitCode)" }; if ($p.MainWindowHandle -ne 0) { $start = $sw.ElapsedMilliseconds; break }; Start-Sleep -Milliseconds 20 }
  Start-Sleep 75; $p.Refresh(); if ($p.HasExited) { return "EXITED late" }
  $c0 = $p.TotalProcessorTime.TotalMilliseconds; $t = [Diagnostics.Stopwatch]::StartNew(); Start-Sleep 20
  $p.Refresh(); $cpu = ($p.TotalProcessorTime.TotalMilliseconds - $c0) / $t.ElapsedMilliseconds * 100
  $pws = (Get-CimInstance Win32_PerfFormattedData_PerfProc_Process -Filter "IDProcess=$($p.Id)").WorkingSetPrivate / 1MB
  $r = 'win {0}ms cpu {1:n1}% ws {2:n0} privws {3:n0} commit {4:n0} threads {5}' -f $start, $cpu, ($p.WorkingSet64/1MB), $pws, ($p.PrivateMemorySize64/1MB), $p.Threads.Count
  Stop-Process $p -Force; Start-Sleep 2; $r
}
$tmp = "$env:RUNNER_TEMP\v"
foreach ($n in @('base', $only)) {
  try {
    $v = $variants[$n]; $w = "$tmp\$n"
    New-Item -ItemType Directory -Force $w | Out-Null
    git archive HEAD -o "$tmp\$n.tar"; tar -xf "$tmp\$n.tar" -C $w; Remove-Item -Recurse -Force "$w\bench"
    if ($v.patch) { & $v.patch $w }
    $a = @('publish', "$w\yourlittlefriend.csproj", '-c', 'Release', '-r', 'win-x64', '-p:PublishSingleFile=true', '-p:DebugType=none', '-o', "$w\publish", '--self-contained', $(if ($v.fd) { 'false' } else { 'true' }))
    if (-not $v.fd) { $a += '-p:IncludeNativeLibrariesForSelfExtract=true' }
    if ($v.args) { $a += $v.args }
    & dotnet @a | Out-Host; if ($LASTEXITCODE) { throw 'publish failed' }
    $pub = (Get-ChildItem "$w\publish" -Recurse -File | Measure-Object Length -Sum).Sum / 1MB
    & $iscc /Q "/DAppVersion=2.0.0" "$w\installer\yourlittlefriend.iss" | Out-Host
    $ins = (Get-ChildItem "$w\dist\*.exe")[0].Length / 1MB
    $out.Add(('{0}: disk {1:n1}MB installer {2:n1}MB | {3}' -f $n, $pub, $ins, (Measure-App "$w\publish\YourLittleFriend.exe" 'notch')))
    if ($only -in 'fps30','combo') { $out.Add("$n warm-start+bubble: " + (Measure-App "$w\publish\YourLittleFriend.exe" 'bubble')) }
    if ($n -eq 'base' -and $only -eq 'lang') {
      $a2 = $a | Where-Object { $_ -ne '-p:PublishSingleFile=true' }; $a2[$a2.IndexOf("$w\publish")] = "$w\loose"
      & dotnet @a2 | Out-Host
      $out.Add('biggest: ' + ((Get-ChildItem "$w\loose" -Recurse -File | Sort-Object Length -Desc | Select-Object -First 14 | ForEach-Object { '{0} {1:n1}' -f $_.Name, ($_.Length/1MB) }) -join ', '))
    }
  } catch { $out.Add("$n FAILED $_") }
  $out[-1] | Out-Host
}
$all = ($out -join "`n"); $all | Out-Host
Write-Output ("::notice title=bench-$only::" + $all.Replace('%', '%25').Replace("`r", '').Replace("`n", '%0A'))
