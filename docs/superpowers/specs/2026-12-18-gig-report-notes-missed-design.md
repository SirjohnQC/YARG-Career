# Gig report: notes missed (short design)

**Why:** the owner wants to see how many notes were missed at the end of a career song
instead of working it out from "hit / total".

**Goal:** a `Notes missed` row on the career gig report, directly under `Notes`, showing
`BaseStats.NotesMissed`. It always shows, even at 0.

**Non-goals:** YARG's Quickplay score card is unchanged (it already shows "-N", hidden at 0).

**Constraint:** the rows must still fit above the fail meter (meter top at y=750). With five
rows (guitar), the spacing drops from 70 to 62: rows at 430..678, the last one ending at 724.

**Approaches:**
- A row of its own (picked): quickest to read, needs tighter spacing.
- Inline in the Notes row (`450 / 500 · 50 missed  90%`): no layout change, but a crowded line.

**Where:** `Assets/Script/Career/Menus/GarageDays/GigReport.cs`, `BuildStats`.
