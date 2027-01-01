#!/usr/bin/env bash
set -euo pipefail

ROOT=$(cd "$(dirname "$0")/.." && pwd)
RID=${1:-}
if [ -z "$RID" ]; then
  case "$(uname -s)-$(uname -m)" in
    Linux-x86_64) RID=linux-x64 ;;
    Linux-aarch64|Linux-arm64) RID=linux-arm64 ;;
    MINGW*|MSYS*|CYGWIN*) RID=win-x64 ;;
    *) echo "Pass a runtime identifier: win-x64, linux-x64, or linux-arm64." >&2; exit 1 ;;
  esac
fi

case "$RID" in
  win-x64|linux-x64|linux-arm64) ;;
  *) echo "Unsupported runtime identifier: $RID" >&2; exit 1 ;;
esac

HOST_PROJECT="$ROOT/src/SufiChain.SufiPlatform.SufiOSS.Blazor.WebApp/SufiChain.SufiPlatform.SufiOSS.Blazor.WebApp.csproj"
MIGRATOR_PROJECT="$ROOT/src/SufiChain.SufiPlatform.SufiOSS.DbMigrator/SufiChain.SufiPlatform.SufiOSS.DbMigrator.csproj"
OUT="$ROOT/artifacts/native/$RID"
HOST_OUT="$OUT/host"
MIGRATOR_OUT="$OUT/migrator"
EDGE_OUT="$OUT/edge"
EDGE_PROJECT="$ROOT/src/SufiChain.SufiPlatform.SufiOSS.Edge/SufiChain.SufiPlatform.SufiOSS.Edge.csproj"

assert_self_contained() {
  local config=$1
  local label=$2
  if [ ! -f "$config" ]; then
    echo "The published SufiOSS $label is missing $config." >&2
    exit 1
  fi
  if ! grep -q '"includedFrameworks"' "$config"; then
    echo "The published SufiOSS $label is not self-contained." >&2
    exit 1
  fi
}

VERSION=$(sed -n 's/.*<SufiVersion>\([^<]*\)<\/SufiVersion>.*/\1/p' "$ROOT/versions.props" | head -n 1)
if [ -z "$VERSION" ]; then
  echo "versions.props does not name SufiVersion." >&2
  exit 1
fi

echo "Publishing self-contained SufiOSS host, migrator and edge for $RID..."
rm -rf "$HOST_OUT" "$MIGRATOR_OUT" "$EDGE_OUT"
mkdir -p "$HOST_OUT" "$MIGRATOR_OUT" "$EDGE_OUT"
dotnet publish "$HOST_PROJECT" -c Release -r "$RID" --self-contained true -p:PublishTrimmed=false -o "$HOST_OUT"
dotnet publish "$MIGRATOR_PROJECT" -c Release -r "$RID" --self-contained true -p:PublishTrimmed=false -o "$MIGRATOR_OUT"
dotnet publish "$EDGE_PROJECT" -c Release -r "$RID" --self-contained true -p:PublishTrimmed=false -o "$EDGE_OUT"

assert_self_contained "$HOST_OUT/SufiChain.SufiPlatform.SufiOSS.Blazor.WebApp.runtimeconfig.json" host
assert_self_contained "$MIGRATOR_OUT/SufiChain.SufiPlatform.SufiOSS.DbMigrator.runtimeconfig.json" migrator
assert_self_contained "$EDGE_OUT/SufiChain.SufiPlatform.SufiOSS.Edge.runtimeconfig.json" edge

printf '{\n  "version": "%s",\n  "rid": "%s"\n}\n' "$VERSION" "$RID" > "$OUT/version.json"

if [[ "$RID" == linux-* ]]; then
  chmod +x "$HOST_OUT/SufiChain.SufiPlatform.SufiOSS.Blazor.WebApp" \
    "$MIGRATOR_OUT/SufiChain.SufiPlatform.SufiOSS.DbMigrator" \
    "$EDGE_OUT/SufiChain.SufiPlatform.SufiOSS.Edge"
fi

HOST_RID=""
case "$(uname -s)-$(uname -m)" in
  Linux-x86_64) HOST_RID=linux-x64 ;;
  Linux-aarch64|Linux-arm64) HOST_RID=linux-arm64 ;;
  MINGW*|MSYS*|CYGWIN*) HOST_RID=win-x64 ;;
esac
if [ "$RID" = "$HOST_RID" ]; then
  rm -rf "$ROOT/artifacts/native-host" "$ROOT/artifacts/native-migrator"
  mkdir -p "$ROOT/artifacts/native-host" "$ROOT/artifacts/native-migrator"
  cp -a "$HOST_OUT/." "$ROOT/artifacts/native-host/"
  cp -a "$MIGRATOR_OUT/." "$ROOT/artifacts/native-migrator/"
fi

echo "Self-contained SufiOSS $VERSION for $RID is ready in $OUT"
