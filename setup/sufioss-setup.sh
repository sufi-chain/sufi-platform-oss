#!/usr/bin/env bash
set -euo pipefail
ROOT="$(cd "$(dirname "$0")/.." && pwd)"
CLI=""
for candidate in \
  "$ROOT/setup/publish/linux-x64/sufioss-setup" \
  "$ROOT/setup/publish/linux-arm64/sufioss-setup" \
  "$(command -v sufioss-setup || true)"
do
  if [[ -n "$candidate" && -x "$candidate" ]]; then
    CLI="$candidate"
    break
  fi
done

if [[ -z "$CLI" ]]; then
  echo "sufioss-setup is missing. Publish setup/SufiChain.SufiPlatform.SufiOSS.Setup.Cli first."
  exit 2
fi

if [[ -z "${DISPLAY:-}" && -z "${WAYLAND_DISPLAY:-}" ]]; then
  exec "$CLI" --shell --root "$ROOT" "$@"
fi

if [[ "${1:-}" == "--headless" || "${1:-}" == "--shell" ]]; then
  exec "$CLI" --root "$ROOT" "$@"
fi

GUI=""
for candidate in \
  "$ROOT/setup/publish/linux-x64/SufiOSS.Setup" \
  "$ROOT/setup/publish/linux-arm64/SufiOSS.Setup"
do
  if [[ -x "$candidate" ]]; then
    GUI="$candidate"
    break
  fi
done

if [[ -n "$GUI" ]]; then
  exec "$GUI"
fi

exec "$CLI" --shell --root "$ROOT" "$@"
