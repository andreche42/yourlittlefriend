#!/bin/bash
# prep.sh <8|10> <dest>: copia dell'app per quella versione, con le prove accanto
set -e
v=$1; d=$2; mkdir -p "$d/app" "$d/h"
git archive HEAD | tar -x -C "$d/app" --exclude=.t --exclude=.github
cp .t/h/* "$d/h/"
if [ "$v" = 8 ]; then git show origin/main:yourlittlefriend.csproj > "$d/app/yourlittlefriend.csproj"; fi
# mai toccare il contatore vero
sed -i 's#https://counter.yourlittlefriend.workers.dev/persone#http://localhost:9911/persone#' "$d/app/Count.cs"
grep -q localhost:9911 "$d/app/Count.cs"
echo '[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("h")]' > "$d/app/Ivt.cs"
sed -i "s/@TFM@/net$v.0-windows10.0.19041.0/" "$d/h/h.csproj"
# solo nelle prove: la ricerca della città ritenta se la rete cade, e una batteria finta quando serve
echo 'static class Rete { public static async System.Threading.Tasks.Task<string> Get(System.Net.Http.HttpClient h, string u) { for (int i = 0; ; i++) try { return await h.GetStringAsync(u); } catch when (i < 12) { await System.Threading.Tasks.Task.Delay(300); } } }' >> "$d/app/Ivt.cs"
sed -i '/geocoding-api/,/Parse/s/Http.GetStringAsync(url)/Rete.Get(Http, url)/' "$d/app/Services.cs"; grep -q 'Rete.Get' "$d/app/Services.cs"
sed -i 's/if (!GetSystemPowerStatus(out var s)) return;/if (!GetSystemPowerStatus(out var s)) return; if (System.Environment.GetEnvironmentVariable("YLF_BATT") is { } bt) { s.AC = (byte)(bt.EndsWith("+") ? 1 : 0); s.BatteryFlag = 2; s.LifePercent = byte.Parse(bt.TrimEnd((char)43)); }/' "$d/app/SystemWatch.cs"; grep -q YLF_BATT "$d/app/SystemWatch.cs"
