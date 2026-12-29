#!/bin/sh
set -eu
cd "$(dirname "$0")/.."
out=$(mktemp -d)
trap 'rm -rf "$out"' EXIT
mcs -langversion:latest -out:"$out/checks.exe" tests/Checks.cs \
  packages/dependency-graph/Editor/DependencyModel.cs \
  packages/dependency-graph/Editor/GraphLayout.cs \
  packages/marquee-text/Runtime/MarqueeEngine.cs \
  packages/marquee-text/Runtime/MarqueeEnums.cs \
  packages/safe-string-generator/Editor/Generation/IdentifierUtility.cs \
  packages/safe-string-generator/Editor/Generation/CSharpLiteral.cs
mono "$out/checks.exe"
