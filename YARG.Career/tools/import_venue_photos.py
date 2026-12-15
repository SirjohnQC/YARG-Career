"""Import venue photo versions into the career theme.

Usage: python import_venue_photos.py <source dir> [<unity project dir>]

Takes every venue_<n>_<letter>.png/.jpg/.jpeg/.webp in the source dir (n is the 1-based venue; one letter
a-z per version), centre-crops it square, resizes to 1024 and writes
Assets/Resources/Career/GarageDays/Venues/venue_<n>_<letter>.png. Each new image gets a .meta copied from
venue_1.png.meta with a fresh guid; an existing image keeps its meta (same guid) and only its pixels change.
Other files are listed as skipped. The game picks one version per venue per band from the save seed.
"""
import re
import sys
import uuid
from pathlib import Path

from PIL import Image

NAME = re.compile(r"^venue_([1-9][0-9]*)_([a-z])$", re.IGNORECASE)
EXTS = {".png", ".jpg", ".jpeg", ".webp"}
SIZE = 1024


def square(img):
    w, h = img.size
    side = min(w, h)
    left, top = (w - side) // 2, (h - side) // 2
    return img.crop((left, top, left + side, top + side)).resize((SIZE, SIZE), Image.LANCZOS)


def main(argv):
    if len(argv) < 2:
        print(__doc__)
        return 2
    src = Path(argv[1])
    project = Path(argv[2]) if len(argv) > 2 else Path(__file__).resolve().parents[2]
    dest = project / "Assets" / "Resources" / "Career" / "GarageDays" / "Venues"
    template = dest / "venue_1.png.meta"
    if not template.is_file():
        print(f"missing meta template {template}")
        return 1
    meta_text = template.read_text(encoding="utf-8")

    imported = 0
    for f in sorted(src.iterdir()):
        if not f.is_file() or f.suffix.lower() not in EXTS:
            continue
        m = NAME.match(f.stem)
        if not m:
            print(f"skipped {f.name}: name must look like venue_1_a")
            continue
        name = f"venue_{int(m.group(1))}_{m.group(2).lower()}"
        out = dest / (name + ".png")
        with Image.open(f) as img:
            square(img.convert("RGB")).save(out, optimize=True)
        meta = dest / (name + ".png.meta")
        if not meta.exists():
            meta.write_text(re.sub(r"(?m)^guid: .*$", "guid: " + uuid.uuid4().hex, meta_text, count=1),
                            encoding="utf-8", newline="\n")
        print(f"ok {f.name} -> {out.name}")
        imported += 1
    print(f"{imported} imported")
    return 0


if __name__ == "__main__":
    sys.exit(main(sys.argv))
