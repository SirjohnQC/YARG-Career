"""Import the manager's faces into the career theme.

Usage: python import_manager_photos.py <source dir> [<unity project dir>]

Takes every manager_<mood>.png/.jpg/.jpeg/.webp in the source dir (mood: smug, thrilled, happy, unimpressed,
angry), centre-crops it square, resizes to 1024 and writes
Assets/Resources/Career/GarageDays/Manager/manager_<mood>.png. A new image gets a .meta copied from
Venues/venue_1.png.meta with a fresh guid; an existing image keeps its meta and only its pixels change.
The story dialog shows the face that fits the moment (see YARG.Career.Story.ManagerMoods).
"""
import re
import sys
import uuid
from pathlib import Path

from PIL import Image

MOODS = ("smug", "thrilled", "happy", "unimpressed", "angry")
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
    theme = project / "Assets" / "Resources" / "Career" / "GarageDays"
    dest = theme / "Manager"
    template = theme / "Venues" / "venue_1.png.meta"
    if not template.is_file():
        print(f"missing meta template {template}")
        return 1
    dest.mkdir(parents=True, exist_ok=True)
    meta_text = template.read_text(encoding="utf-8")

    imported = 0
    for f in sorted(src.iterdir()):
        if not f.is_file() or f.suffix.lower() not in EXTS:
            continue
        stem = f.stem.lower()
        if not stem.startswith("manager_") or stem[len("manager_"):] not in MOODS:
            print(f"skipped {f.name}: name must be manager_<{'|'.join(MOODS)}>")
            continue
        out = dest / (stem + ".png")
        with Image.open(f) as img:
            square(img.convert("RGB")).save(out, optimize=True)
        meta = dest / (stem + ".png.meta")
        if not meta.exists():
            meta.write_text(re.sub(r"(?m)^guid: .*$", "guid: " + uuid.uuid4().hex, meta_text, count=1),
                            encoding="utf-8", newline="\n")
        print(f"ok {f.name} -> {out.name}")
        imported += 1
    print(f"{imported} imported")
    return 0


if __name__ == "__main__":
    sys.exit(main(sys.argv))
