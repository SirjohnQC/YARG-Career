"""Zips a YARG Career player build for sharing.

Usage: python -I make_release.py <build_dir> <out_zip>

Puts everything under a top folder "YARG-Career/", leaves out Unity's debug
symbols, the build provenance file and the developer's own launcher, and adds
the portable launcher and HOW TO PLAY from tools/release.
"""
import os
import sys
import zipfile

TOP = "YARG-Career"
SKIP_DIR_SUFFIX = "_BurstDebugInformation_DoNotShip"
SKIP_FILES = {"YARG.provenance.json", "Play Career.bat"}
RELEASE_DIR = os.path.join(os.path.dirname(os.path.abspath(__file__)), "release")


def main(build_dir, out_zip):
    if not os.path.isfile(os.path.join(build_dir, "YARG.exe")):
        sys.exit(f"no YARG.exe in {build_dir}")
    count = 0
    with zipfile.ZipFile(out_zip, "w", zipfile.ZIP_DEFLATED, compresslevel=6) as z:
        for root, dirs, files in os.walk(build_dir):
            dirs[:] = sorted(d for d in dirs if not d.endswith(SKIP_DIR_SUFFIX))
            rel_root = os.path.relpath(root, build_dir)
            for name in sorted(files):
                if rel_root == "." and name in SKIP_FILES:
                    continue
                rel = os.path.normpath(os.path.join(rel_root, name))
                z.write(os.path.join(root, name), f"{TOP}/{rel}".replace("\\", "/"))
                count += 1
        for name in sorted(os.listdir(RELEASE_DIR)):
            z.write(os.path.join(RELEASE_DIR, name), f"{TOP}/{name}")
            count += 1
    print(f"wrote {out_zip}: {count} files, {os.path.getsize(out_zip) / 2**20:.0f} MiB")


if __name__ == "__main__":
    if len(sys.argv) != 3:
        sys.exit(__doc__)
    main(sys.argv[1], sys.argv[2])
