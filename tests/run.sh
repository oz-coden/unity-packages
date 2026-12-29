#!/bin/sh
set -eu
cd "$(dirname "$0")/.."
out=$(mktemp -d)
trap 'rm -rf "$out"' EXIT
mkdir -p "$out/Assets/LinkedOutput" "$out/Other"
ln -s "$out/Other" "$out/Assets/Link"
touch "$out/Other/Example.cs"
ln -s "$out/Other/Example.cs" "$out/Assets/LinkedOutput/Tags.g.cs"

set --
for source in packages/safe-string-generator/Editor/Generation/*.cs; do
  case "$source" in
    */GeneratorCoordinator.cs) continue ;;
  esac
  set -- "$@" "$source"
done
mcs -langversion:latest -out:"$out/checks.exe" tests/*.cs \
  packages/dependency-graph/Editor/ScriptIndex.cs \
  packages/dependency-graph/Editor/DependencyModel.cs \
  packages/dependency-graph/Editor/GraphLayout.cs \
  packages/marquee-text/Runtime/MarqueeEngine.cs \
  packages/marquee-text/Runtime/MarqueeEnums.cs "$@"
mono "$out/checks.exe" "$out"

awk '/^```csharp$/{example=1;next} /^```$/{if(example) exit} example' \
  packages/safe-string-generator/README.md > "$out/Example.cs"
test -s "$out/Example.cs"
mcs -target:library -out:"$out/Example.dll" "$out/Example.cs" "$out/Assets/Generated/"*.g.cs
echo "Passed: compiled the Safe String Generator README example against generated code."
