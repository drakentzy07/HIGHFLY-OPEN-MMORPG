#!/usr/bin/env bash
set -euo pipefail
base=https://github.com/open-mmorpg/OpenMMORPG
tag=v1.7.0
expected=4318dd52253580dc58946743829e2f038b2792f09d34de342e660539c2ab539f
out=OpenMMORPG.unitypackage
tmp="$(mktemp)"
trap 'rm -f "$tmp" "$out.part"' EXIT
try_download() {
  local url="$1"
  echo "Trying official release URL: $url"
  if curl --fail --location --retry 3 --retry-delay 2 --connect-timeout 20 --max-time 600 -o "$out.part" "$url"; then
    if printf '%s  %s\n' "$expected" "$out.part" | sha256sum --check; then
      mv "$out.part" "$out"
      return 0
    fi
    echo "::warning::Downloaded package does not match the audited checksum"
  fi
  rm -f "$out.part"
  return 1
}
if try_download "$base/releases/download/$tag/OpenMMORPG-v1.7.0.unitypackage"; then exit 0; fi
if try_download "$base/releases/download/$tag/OpenMMORPG.unitypackage"; then exit 0; fi
if curl --fail --location --retry 2 --connect-timeout 20 --max-time 60 -H 'Accept: application/vnd.github+json' -o "$tmp" "https://api.github.com/repos/open-mmorpg/OpenMMORPG/releases/tags/$tag"; then
  while IFS= read -r url; do
    if try_download "$url"; then exit 0; fi
  done < <(python3 - "$tmp" <<'PY'
import json,sys
from urllib.parse import urlparse
for asset in json.load(open(sys.argv[1])).get("assets",[]):
    u=asset.get("browser_download_url","")
    p=urlparse(u)
    if p.scheme=="https" and p.netloc=="github.com" and p.path.startswith("/open-mmorpg/OpenMMORPG/releases/download/") and asset.get("name","").endswith(".unitypackage"):
        print(u)
PY
)
fi
echo "::error::Official v1.7.0 package unavailable or checksum changed. No substitute version will be built without a fresh audit."
exit 1
