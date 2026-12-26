#!/bin/sh
# Builds Poe2TempleOverlay.exe with Mono and writes update.txt, which the in-app updater reads.
# Usage: REFS=<folder with the .NET 4.5 reference assemblies> tools/release.sh <notes file>
# Set the version in src/Assets.cs first. Commit the exe and update.txt together.
set -e
notes=$(realpath "$1"); cd "$(dirname "$0")/.."; export LANG=C.UTF-8
res=""; for f in icons/*.png; do res="$res -resource:$f,$(basename "$f")"; done
mcs -noconfig -nostdlib -langversion:5 -optimize+ -target:winexe -codepage:65001 -win32icon:src/app.ico -out:Poe2TempleOverlay.exe \
  -r:"$REFS/mscorlib.dll,$REFS/System.dll,$REFS/System.Core.dll,$REFS/System.Drawing.dll,$REFS/System.Windows.Forms.dll" $res src/*.cs
version=$(sed -n 's/.*AssemblyVersion("\([0-9]*\.[0-9]*\.[0-9]*\).*/\1/p' src/Assets.cs)
{ echo "$version"; sha256sum Poe2TempleOverlay.exe | cut -d' ' -f1; cat "$notes"; } > update.txt
