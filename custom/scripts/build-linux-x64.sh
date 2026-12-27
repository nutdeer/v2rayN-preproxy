#!/usr/bin/env bash
set -euo pipefail

# Build v2rayN.Desktop single-file Linux x64 binary with .NET 8 SDK
ROOT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"
OUT_DIR="${1:-${ROOT_DIR}/publish_linux_x64}"

export DOTNET_CLI_TELEMETRY_OPTOUT=1
# ReactiveUI/Splat older NuGet author certs may trigger NU3012 on Linux .NET 8.0.4xx
export DOTNET_NUGET_SIGNATURE_VERIFICATION=false

cd "$ROOT_DIR"
git submodule update --init --recursive --depth 1

cd "$ROOT_DIR/v2rayN"
dotnet test ./ServiceLib.Tests/ServiceLib.Tests.csproj -c Release --verbosity minimal
dotnet publish ./v2rayN.Desktop/v2rayN.Desktop.csproj \
  -c Release -r linux-x64 \
  -p:SelfContained=true \
  -p:TargetFrameworks=net8.0 \
  -o "$OUT_DIR"

echo "Build complete: $OUT_DIR"
ls -lh "$OUT_DIR"
