#!/usr/bin/env python3
"""Sign a hotupdate.json manifest with the private key kept OUTSIDE the repo.

Usage:
  LUOXIANG2_HOTUPDATE_KEY=~/.local/share/luoxiang2-signing/hotupdate-private.pem \
      python3 Tools/sign-hotupdate.py LiveUpdate/hotupdate.json

The game embeds only the matching RSA public key and rejects unsigned or
badly signed manifests fail-closed. Canonical text must stay byte-identical
to HotUpdateService.CanonicalManifestText in
Assets/_Game/Scripts/Core/HotUpdateService.cs.
"""
import base64
import json
import os
import subprocess
import sys
import tempfile


def canonical(m: dict) -> bytes:
    fields = [
        m.get("clientVersion") or "",
        str(int(m.get("contentVersion") or 0)),
        m.get("contentZipUrl") or "",
        (m.get("contentSha256") or "").strip().lower(),
        m.get("releasePageUrl") or "",
        m.get("windowsDownloadUrl") or "",
        m.get("androidDownloadUrl") or "",
        m.get("announcementId") or "",
        m.get("announcementTitle") or "",
        m.get("announcementDate") or "",
        m.get("announcementBody") or "",
    ]
    return "\n".join(fields).encode("utf-8")


def main() -> int:
    if len(sys.argv) != 2:
        print(__doc__)
        return 2
    key = os.path.expanduser(os.environ.get("LUOXIANG2_HOTUPDATE_KEY", ""))
    if not key or not os.path.isfile(key):
        print("set LUOXIANG2_HOTUPDATE_KEY to the private key file outside the repo", file=sys.stderr)
        return 1
    path = sys.argv[1]
    with open(path, encoding="utf-8") as f:
        manifest = json.load(f)
    with tempfile.NamedTemporaryFile(delete=False) as tf:
        tf.write(canonical(manifest))
        tmp = tf.name
    try:
        sig = subprocess.run(
            ["openssl", "dgst", "-sha256", "-sign", key, tmp],
            check=True, capture_output=True,
        ).stdout
    finally:
        os.unlink(tmp)
    manifest["signature"] = base64.b64encode(sig).decode("ascii")
    with open(path, "w", encoding="utf-8") as f:
        json.dump(manifest, f, ensure_ascii=False, indent=2)
        f.write("\n")
    print(f"signed {path}")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
