#!/usr/bin/env bash
set -euo pipefail

ROOT=$(cd "$(dirname "$0")/.." && pwd)
VERSION=$(sed -n 's/.*<SufiVersion>\([^<]*\)<\/SufiVersion>.*/\1/p' "$ROOT/versions.props" | head -n 1)
if [ -z "$VERSION" ]; then
  echo "versions.props does not name SufiVersion." >&2
  exit 1
fi

RELEASE="$ROOT/artifacts/release"
rm -rf "$RELEASE"
mkdir -p "$RELEASE"

python3 - "$ROOT" "$VERSION" "$RELEASE" <<'PY'
import hashlib, json, os, sys, zipfile

root, version, release = sys.argv[1], sys.argv[2], sys.argv[3]
rids = ("win-x64", "linux-x64", "linux-arm64")
packages = []

def add_tree(archive, source, prefix):
    for dirpath, _, filenames in os.walk(source):
        for name in filenames:
            path = os.path.join(dirpath, name)
            relative = os.path.relpath(path, source).replace("\\", "/")
            archive.write(path, f"{prefix}/{relative}")

for rid in rids:
    payload = os.path.join(root, "artifacts", "native", rid)
    host = os.path.join(payload, "host")
    migrator = os.path.join(payload, "migrator")
    edge = os.path.join(payload, "edge")
    version_file = os.path.join(payload, "version.json")
    if not (os.path.isdir(host) and os.path.isdir(migrator) and os.path.isdir(edge) and os.path.isfile(version_file)):
        raise SystemExit(f"Publish {rid} before packing the native release.")
    file_name = f"sufioss-{version}-{rid}.zip"
    zip_path = os.path.join(release, file_name)
    with zipfile.ZipFile(zip_path, "w", compression=zipfile.ZIP_DEFLATED) as archive:
        add_tree(archive, host, "host")
        add_tree(archive, migrator, "migrator")
        add_tree(archive, edge, "edge")
        archive.write(version_file, "version.json")
        if rid.startswith("linux-"):
            for info in archive.infolist():
                if info.filename in (
                    "host/SufiChain.SufiPlatform.SufiOSS.Blazor.WebApp",
                    "migrator/SufiChain.SufiPlatform.SufiOSS.DbMigrator",
                    "edge/SufiChain.SufiPlatform.SufiOSS.Edge",
                ):
                    info.external_attr = 0o755 << 16
    digest = hashlib.sha256()
    with open(zip_path, "rb") as handle:
        for chunk in iter(lambda: handle.read(1024 * 1024), b""):
            digest.update(chunk)
    packages.append({
        "rid": rid,
        "file": file_name,
        "size": os.path.getsize(zip_path),
        "sha256": digest.hexdigest(),
    })

manifest = {"version": version, "packages": packages}
with open(os.path.join(release, "sufioss-manifest.json"), "w", encoding="utf-8") as handle:
    json.dump(manifest, handle, indent=2)
    handle.write("\n")
print(f"Packed SufiOSS {version} native release in {release}")
PY
