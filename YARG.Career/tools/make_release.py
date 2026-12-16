"""Zips a YARG Career player build for sharing, plus the update files.

Usage: python -I make_release.py <build_dir> <out_dir> [--prev-manifest <file>]

Writes to <out_dir>:
  YARG-Career-v<ver>.zip             the full game, under a top folder "YARG-Career/"
  YARG-Career-v<ver>-manifest.json   every file's sha256 (also inside the zip as manifest.json)
  YARG-Career-patch-<prev>-to-<ver>.zip
                                     with --prev-manifest (the previous release's manifest): only the files that
                                     changed or are new, plus removed.txt, version.txt and manifest.json

The version comes from YARG.Career/CareerVersion.cs. Leaves out Unity's debug symbols, the build provenance file
and the developer's own launcher, and adds the portable launcher, updater and HOW TO PLAY from tools/release.
Upload all of these files to the GitHub release tagged career-v<ver>: update-career.ps1 picks the patch when the
player is exactly one release behind, else the full zip.
"""
import hashlib
import json
import os
import re
import sys
import zipfile

TOP = "YARG-Career"
SKIP_DIR_SUFFIX = "_BurstDebugInformation_DoNotShip"
SKIP_FILES = {"YARG.provenance.json", "Play Career.bat"}
TOOLS = os.path.dirname(os.path.abspath(__file__))
RELEASE_DIR = os.path.join(TOOLS, "release")
VERSION_FILE = os.path.join(TOOLS, "..", "YARG.Career", "CareerVersion.cs")


def read_version():
    with open(VERSION_FILE, encoding="utf-8") as f:
        m = re.search(r'Version\s*=\s*"(\d+\.\d+\.\d+)"', f.read())
    if not m:
        sys.exit(f"no version in {VERSION_FILE}")
    return m.group(1)


def sha256(path):
    h = hashlib.sha256()
    with open(path, "rb") as f:
        for block in iter(lambda: f.read(1 << 20), b""):
            h.update(block)
    return h.hexdigest()


def collect(build_dir):
    """Package path (relative to the top folder, forward slashes) -> source file."""
    files = {}
    for root, dirs, names in os.walk(build_dir):
        dirs[:] = sorted(d for d in dirs if not d.endswith(SKIP_DIR_SUFFIX))
        rel_root = os.path.relpath(root, build_dir)
        for name in sorted(names):
            if rel_root == "." and name in SKIP_FILES:
                continue
            files[os.path.normpath(os.path.join(rel_root, name)).replace("\\", "/")] = os.path.join(root, name)
    for name in sorted(os.listdir(RELEASE_DIR)):
        files[name] = os.path.join(RELEASE_DIR, name)
    return files


def write_zip(path, files, extra):
    """files: package path -> source file; extra: package path -> text content."""
    with zipfile.ZipFile(path, "w", zipfile.ZIP_DEFLATED, compresslevel=6) as z:
        for rel in sorted(files):
            z.write(files[rel], f"{TOP}/{rel}")
        for rel, text in extra.items():
            z.writestr(f"{TOP}/{rel}", text)
    print(f"wrote {path}: {len(files) + len(extra)} files, {os.path.getsize(path) / 2**20:.1f} MiB")


def main(argv):
    args = argv[1:]
    prev_manifest = None
    if "--prev-manifest" in args:
        i = args.index("--prev-manifest")
        prev_manifest = args[i + 1]
        del args[i:i + 2]
    if len(args) != 2:
        sys.exit(__doc__)
    build_dir, out_dir = args
    if not os.path.isfile(os.path.join(build_dir, "YARG.exe")):
        sys.exit(f"no YARG.exe in {build_dir}")
    os.makedirs(out_dir, exist_ok=True)

    version = read_version()
    files = collect(build_dir)
    version_txt = version + "\n"
    hashes = {rel: sha256(src) for rel, src in sorted(files.items())}
    hashes["version.txt"] = hashlib.sha256(version_txt.encode()).hexdigest()
    manifest = json.dumps({"version": version, "files": hashes}, indent=1, sort_keys=True)

    with open(os.path.join(out_dir, f"YARG-Career-v{version}-manifest.json"), "w", encoding="utf-8") as f:
        f.write(manifest)
    extra = {"version.txt": version_txt, "manifest.json": manifest}
    write_zip(os.path.join(out_dir, f"YARG-Career-v{version}.zip"), files, extra)

    if prev_manifest:
        with open(prev_manifest, encoding="utf-8") as f:
            prev = json.load(f)
        if prev["version"] == version:
            sys.exit(f"the previous manifest is already v{version}: bump CareerVersion first")
        old = prev["files"]
        changed = {rel: src for rel, src in files.items() if old.get(rel) != hashes[rel]}
        removed = sorted(rel for rel in old if rel not in hashes)
        patch_extra = dict(extra)
        patch_extra["removed.txt"] = "".join(rel + "\n" for rel in removed)
        print(f"patch: {len(changed)} changed or new, {len(removed)} removed")
        write_zip(os.path.join(out_dir, f"YARG-Career-patch-{prev['version']}-to-{version}.zip"), changed,
                  patch_extra)


if __name__ == "__main__":
    main(sys.argv)
