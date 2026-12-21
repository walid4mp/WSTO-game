#!/usr/bin/env bash
# Compile-checks the Unity C# sources WITHOUT a licensed Unity Editor, using the reference
# assemblies and Roslyn compiler shipped inside a Unity Editor install (for example extracted
# from the public unityci/editor Docker image). It catches C# compile errors only; it does not
# run the game. Usage:
#   UNITY_DATA=/path/to/Editor/Data tools/verify/compile_check.sh
set -euo pipefail

: "${UNITY_DATA:?Set UNITY_DATA to <Unity install>/Editor/Data}"
ROOT="$(cd "$(dirname "$0")/../.." && pwd)"
PROJ="$ROOT/CrazyBirdParty/Assets/WSTO/Scripts"
OUT="${OUT_DIR:-$ROOT/tools/verify/.out}"
mkdir -p "$OUT"

DOTNET="$UNITY_DATA/NetCoreRuntime/dotnet"
CSC=("$DOTNET" "$UNITY_DATA/DotNetSdkRoslyn/csc.dll" -nologo -langversion:9.0 -nostdlib -noconfig -warn:4 -nowarn:1701,1702,0649,0414)
NETSTD="$UNITY_DATA/NetStandard/ref/2.1.0/netstandard.dll"
PKG="$UNITY_DATA/Resources/PackageManager/BuiltInPackages"

ENGINE_REFS=()
for f in "$UNITY_DATA"/Managed/UnityEngine/UnityEngine*.dll; do ENGINE_REFS+=("-r:$f"); done
EDITOR_REFS=("-r:$UNITY_DATA/Managed/UnityEngine/UnityEditor.dll" "-r:$UNITY_DATA/Managed/UnityEngine/UnityEditor.CoreModule.dll")
COMMON_DEFS="UNITY_2022_3_OR_NEWER;UNITY_2021_1_OR_NEWER;UNITY_2020_1_OR_NEWER;UNITY_5_3_OR_NEWER;CSHARP_7_3_OR_NEWER;NET_STANDARD_2_1"

# 1) uGUI (built-in package source) -> UnityEngine.UI.dll
if [ ! -f "$OUT/UnityEngine.UI.dll" ]; then
  echo "== building UnityEngine.UI.dll from package source"
  mapfile -t UI_SRC < <(find "$PKG/com.unity.ugui/Runtime" -name '*.cs')
  "${CSC[@]}" -target:library -out:"$OUT/UnityEngine.UI.dll" -r:"$NETSTD" "${ENGINE_REFS[@]}" \
    -define:"$COMMON_DEFS;PACKAGE_PHYSICS;PACKAGE_PHYSICS2D;PACKAGE_ANIMATION;PACKAGE_TILEMAP" -nowarn:0618,0672,0067,0108,0109 "${UI_SRC[@]}" >/dev/null
fi

# 2) Minimal URP API stub so editor code guarded by WSTO_URP can be type-checked.
cat > "$OUT/urp_stub.cs" <<'EOF'
namespace UnityEngine.Rendering.Universal {
  public enum ShadowResolution { _256 = 256, _512 = 512, _1024 = 1024, _2048 = 2048, _4096 = 4096 }
  public enum LightRenderingMode { Disabled = 0, PerVertex = 2, PerPixel = 1 }
  public class PostProcessData : UnityEngine.ScriptableObject {}
  public abstract class ScriptableRendererData : UnityEngine.ScriptableObject {}
  public class UniversalRendererData : ScriptableRendererData { public PostProcessData postProcessData; }
  public class UniversalRenderPipelineAsset : UnityEngine.Rendering.RenderPipelineAsset {
    public static readonly string packagePath = "Packages/com.unity.render-pipelines.universal";
    public static UniversalRenderPipelineAsset Create(ScriptableRendererData rendererData = null) => null;
    protected override UnityEngine.Rendering.RenderPipeline CreatePipeline() => null;
    public bool supportsHDR { get; set; } public int msaaSampleCount { get; set; } public float renderScale { get; set; }
    public float shadowDistance { get; set; } public int shadowCascadeCount { get; set; } public bool supportsCameraDepthTexture { get; set; }
    public bool supportsCameraOpaqueTexture { get; set; } public int mainLightShadowmapResolution { get; set; }
    public LightRenderingMode additionalLightsRenderingMode { get; set; }
  }
}
namespace UnityEngine.Rendering {
  public static class ResourceReloader { public static (bool hasChange, bool assetDatabaseNotReady) TryReloadAllNullIn(object container, string basePath) => (false, false); }
}
EOF
"${CSC[@]}" -target:library -out:"$OUT/URPStub.dll" -r:"$NETSTD" "${ENGINE_REFS[@]}" "$OUT/urp_stub.cs" >/dev/null

# 3) WSTO.Logic (no engine references, like the asmdef)
echo "== WSTO.Logic"
mapfile -t LOGIC_SRC < <(find "$PROJ/Logic" -name '*.cs')
"${CSC[@]}" -target:library -out:"$OUT/WSTO.Logic.dll" -r:"$NETSTD" "${LOGIC_SRC[@]}"

# 4) WSTO.Runtime, once as an Android player build and once as the editor sees it
mapfile -t RT_SRC < <(find "$PROJ/Runtime" -name '*.cs')
RT_REFS=(-r:"$NETSTD" "${ENGINE_REFS[@]}" -r:"$OUT/UnityEngine.UI.dll" -r:"$OUT/WSTO.Logic.dll" -r:"$OUT/URPStub.dll")
echo "== WSTO.Runtime (Android player defines)"
"${CSC[@]}" -target:library -out:"$OUT/WSTO.Runtime.player.dll" "${RT_REFS[@]}" -define:"$COMMON_DEFS;UNITY_ANDROID;WSTO_URP" "${RT_SRC[@]}"
echo "== WSTO.Runtime (editor defines)"
"${CSC[@]}" -target:library -out:"$OUT/WSTO.Runtime.dll" "${RT_REFS[@]}" "${EDITOR_REFS[@]}" -define:"$COMMON_DEFS;UNITY_EDITOR;UNITY_ANDROID;WSTO_URP" "${RT_SRC[@]}"

# 5) WSTO.Editor
echo "== WSTO.Editor"
mapfile -t ED_SRC < <(find "$PROJ/Editor" -name '*.cs')
"${CSC[@]}" -target:library -out:"$OUT/WSTO.Editor.dll" "${RT_REFS[@]}" "${EDITOR_REFS[@]}" -r:"$OUT/WSTO.Runtime.dll" \
  -define:"$COMMON_DEFS;UNITY_EDITOR;UNITY_ANDROID;WSTO_URP" "${ED_SRC[@]}"

echo "ALL ASSEMBLIES COMPILED"
