"""Import the owner's career sounds into the game.

Usage: python import_career_sounds.py <source dir> [<unity project dir>]

Copies every .wav/.mp3/.ogg/.opus/.flac file from <source>/UI, <source>/failing, <source>/winning and <source>/missing
(folder names matched case-insensitively) to Assets/StreamingAssets/career/sounds/<UI|failing|winning|missing>/,
keeping the file names. Existing files are overwritten; their .meta files are kept. A file replaces any
same-named file with another sound extension (and its .meta); nothing else is deleted.
Other files are listed as skipped. The game reads the sounds at runtime, so files can also be dropped
straight into the build's YARG_Data/StreamingAssets/career/sounds folders without a rebuild.

Win sounds are named venue<n>_<a>-<b>-stars (or venue<n>_<a>-star) for venue n and a..b stars.
"""
import shutil
import sys
from pathlib import Path

FOLDERS = ("UI", "failing", "winning", "missing")
EXTS = {".wav", ".mp3", ".ogg", ".opus", ".flac"}


def main(argv):
    if len(argv) < 2:
        print(__doc__)
        return 2
    source = Path(argv[1])
    project = Path(argv[2]) if len(argv) > 2 else Path(__file__).resolve().parents[2]
    dest_root = project / "Assets" / "StreamingAssets" / "career" / "sounds"
    if not source.is_dir():
        print(f"no such folder: {source}")
        return 1

    copied = skipped = 0
    for folder in FOLDERS:
        matches = [d for d in source.iterdir() if d.is_dir() and d.name.lower() == folder.lower()]
        if not matches:
            continue
        dest = dest_root / folder
        dest.mkdir(parents=True, exist_ok=True)
        for f in sorted(matches[0].iterdir()):
            if not f.is_file():
                continue
            if f.suffix.lower() not in EXTS:
                print(f"skipped {f}")
                skipped += 1
                continue
            for old in list(dest.iterdir()):
                if (old.is_file() and old.stem.lower() == f.stem.lower() and old.suffix.lower() in EXTS
                        and old.suffix.lower() != f.suffix.lower()):
                    old.unlink()
                    meta = old.with_name(old.name + ".meta")
                    if meta.exists():
                        meta.unlink()
                    print(f"removed {folder}/{old.name}")
            shutil.copyfile(f, dest / f.name)
            print(f"copied {folder}/{f.name}")
            copied += 1
    print(f"{copied} copied, {skipped} skipped")
    return 0


if __name__ == "__main__":
    sys.exit(main(sys.argv))
