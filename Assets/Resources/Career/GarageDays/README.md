# Garage Days career-menu assets

Decorative assets for the career "Garage Days" theme. Loaded at runtime with `Resources.Load`
from `Career/GarageDays/<name>`; the menus fall back to flat colours and YARG's font if any is missing.

| File | Source |
|---|---|
| `polaroid_garage.png` | Supplied by the project owner (generated in an image model from a prompt written for this project; no people, logos or text), resized 1254→1024 px. |
| `paper.png` | Procedural (Python/Pillow): tileable cream paper grain with fibres. |
| `paper_torn_edge.png` | Procedural: torn paper edge strip, paper side down. |
| `tape.png` | Procedural: masking-tape piece with ragged ends. |
| `halftone.png` | Procedural: tileable 45° halftone dots, white on transparent (tinted in code). |
| `grain.png` | Procedural: tileable photocopy speckle, white on transparent (tinted in code). |
| `scribble_outline.png` | Procedural: hand-drawn marker rectangle, white (tinted in code), 9-sliced. |
| `underline.png` | Procedural: marker underline stroke, white (tinted in code). |
| `map_paper.png` | Procedural: tileable paper with a faint printed road-map grid, roads and contours (tour map). |
| `marker_stroke.png` | Procedural: red-marker stroke, white on transparent, tiles horizontally (travelled road). |
| `dash_stroke.png` | Procedural: pencil dash + gap, white on transparent, tiles horizontally (road ahead). |
| `star.png` | Procedural: hand-inked star, white on transparent. |
| `scribble_ring.png` | Procedural: hand-drawn marker circle with overshoot, white (tinted in code). Map-pin selection. |
| `pin.png` | Procedural: red push-pin with shadow. |
| `sticky_note.png` | Procedural: yellowed sticky note with a curled corner. |
| `stain.png` | Procedural: coffee-cup ring, white on transparent (tinted in code). |
| `Venues/venue_<n>.png` | One photo per career tier (n = tier number, 1 = Garage). Supplied by the project owner (generated in an image model from prompts written for this project; no people facing camera, logos or text), centre-cropped and resized to 1024 px. `venue_1` is the garage photo. A missing venue shows a hand-lettered placeholder. |
| `Venues/venue_<n>_<letter>.png` | Optional versions of a venue photo (`venue_1_a`, `venue_1_b`, ...), same source and rules. Each band gets one version per venue, picked from its save seed and fixed for that band; with no versions the plain `venue_<n>` is used. Import with `YARG.Career/tools/import_venue_photos.py <folder>`. |

All procedural textures come from `YARG.Career/tools/make_garage_textures.py` (Python 3, Pillow, NumPy):
`python make_garage_textures.py <this folder> [name ...]`.

Fonts (`Fonts/`):

- **Barlow Condensed ExtraBold Italic**, © 2017 The Barlow Project Authors, SIL Open Font License 1.1 (`OFL-BarlowCondensed.txt`).
- **Permanent Marker**, © 2010 Font Diner, Inc., Apache License 2.0 (`LICENSE-PermanentMarker.txt`).
- **Special Elite**, © 2010 Brian J. Bonislawsky DBA Astigmatic (AOETI), Apache License 2.0 (`LICENSE-SpecialElite.txt`).

All from the google/fonts repository.
