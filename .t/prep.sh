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
