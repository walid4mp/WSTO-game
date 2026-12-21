#!/usr/bin/env bash
# Runs the WSTO.Logic EditMode tests outside Unity with NUnitLite on the .NET runtime that ships
# inside the Unity Editor install (the Logic assembly has no UnityEngine dependency).
# Usage: UNITY_DATA=<Unity>/Editor/Data NUNIT_DIR=<dir with nunit.framework.dll + nunitlite.dll> tools/verify/run_logic_tests.sh
# NUnit 3.13.3 / NUnitLite 3.13.3 netstandard2.0 DLLs come from nuget.org.
set -euo pipefail
: "${UNITY_DATA:?Set UNITY_DATA}"; : "${NUNIT_DIR:?Set NUNIT_DIR}"
ROOT="$(cd "$(dirname "$0")/../.." && pwd)"
OUT="${OUT_DIR:-$ROOT/tools/verify/.out}/tests"; mkdir -p "$OUT"
FWV=$(ls "$UNITY_DATA/NetCoreRuntime/shared/Microsoft.NETCore.App" | sort -V | tail -1)
FW="$UNITY_DATA/NetCoreRuntime/shared/Microsoft.NETCore.App/$FWV"
cp "$NUNIT_DIR/nunit.framework.dll" "$NUNIT_DIR/nunitlite.dll" "$OUT/"
echo 'public static class TestMain { public static int Main(string[] a) => new NUnitLite.AutoRun(typeof(WSTO.Tests.ProgressionTests).Assembly).Execute(a); }' > "$OUT/Main.cs"
REFS=(); for f in "$FW"/*.dll; do case "$(basename "$f")" in Microsoft.DiaSymReader*|mscordaccore*|mscordbi*) ;; *) REFS+=("-r:$f");; esac; done
mapfile -t SRC < <(find "$ROOT/CrazyBirdParty/Assets/WSTO/Scripts/Logic" "$ROOT/CrazyBirdParty/Assets/WSTO/Tests" -name '*.cs')
"$UNITY_DATA/NetCoreRuntime/dotnet" "$UNITY_DATA/DotNetSdkRoslyn/csc.dll" -nologo -nostdlib -noconfig -langversion:9.0 -target:exe \
  -out:"$OUT/WSTOTests.dll" "${REFS[@]}" -r:"$OUT/nunit.framework.dll" -r:"$OUT/nunitlite.dll" "${SRC[@]}" "$OUT/Main.cs"
printf '{ "runtimeOptions": { "tfm": "net6.0", "framework": { "name": "Microsoft.NETCore.App", "version": "%s" } } }\n' "$FWV" > "$OUT/WSTOTests.runtimeconfig.json"
cd "$OUT" && DOTNET_ROOT="$UNITY_DATA/NetCoreRuntime" "$UNITY_DATA/NetCoreRuntime/dotnet" WSTOTests.dll --noresult
