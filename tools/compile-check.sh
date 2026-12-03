#!/usr/bin/env bash
# Compile the project's C# scripts with Unity's own Roslyn compiler.
# Works without the Unity Editor open. Exit code 0 means the scripts compile.
# Usage: tools/compile-check.sh [path-to-Unity.app]
set -uo pipefail

UNITY_APP="${1:-/Applications/Unity/Hub/Editor/6000.3.9f1/Unity.app}"
SCRIPTING="$UNITY_APP/Contents/Resources/Scripting"
MANAGED="$SCRIPTING/Managed"
CSC="$SCRIPTING/DotNetSdkRoslyn/csc.dll"
DOTNET="$SCRIPTING/NetCoreRuntime/dotnet"
ROOT="$(cd "$(dirname "$0")/.." && pwd)"
WORK="$(mktemp -d)"
RSP="$WORK/args.rsp"
OUT="$WORK/AssemblyCheck.dll"

for f in "$CSC" "$DOTNET"; do
  if [ ! -e "$f" ]; then
    echo "Unity compiler not found: $f" >&2
    exit 2
  fi
done

{
  echo "-target:library"
  echo "-nostdlib+"
  echo "-nullable-"
  echo "-langversion:9.0"
  echo "-out:\"$OUT\""
  # .NET base library (netstandard) that Unity compiles against.
  find "$SCRIPTING/NetStandard/ref/2.1.0" -name "*.dll" | sort | sed 's/.*/"-r:&"/'
  # Unity engine and editor reference assemblies. Quoted, because paths contain spaces.
  find "$MANAGED/UnityEngine" -maxdepth 1 -name "*.dll" | sort | sed 's/.*/"-r:&"/'
  # Assemblies Unity has already built for packages (skip the project's own build output).
  if [ -d "$ROOT/Library/ScriptAssemblies" ]; then
    find "$ROOT/Library/ScriptAssemblies" -name "*.dll" ! -name "Assembly-CSharp*.dll" \
      | sort | sed 's/.*/"-r:&"/'
  fi
  # Every project script. Unity's Samples copies are skipped.
  find "$ROOT/Assets" -name "*.cs" ! -path "*/Samples/*" | sort | sed 's/.*/"&"/'
} > "$RSP"

"$DOTNET" "$CSC" "@$RSP" > "$WORK/output.txt" 2>&1
status=$?

errors=$(grep -c "error CS" "$WORK/output.txt")
if [ "$status" -eq 0 ]; then
  echo "Compile OK: 0 errors."
else
  echo "Compile FAILED: $errors error line(s)."
  grep "error" "$WORK/output.txt" | head -40
fi
rm -rf "$WORK"
exit "$status"
