# Career page turn — design (approved 2026-12-15)

## Intent
The owner wants the career menus to feel like flipping through a scrapbook: a real page turn when moving
between career screens, forward and back. Chosen over "page turn + things on the page animate in" and over
a 3D curling page ("Turning the page between screens, this is what I'm looking for").

## Goals
- A page turn between the career screens: save cards (CareerSlotsMenu), New Career, road map (TierMapMenu),
  setlist (TierMenu).
- Forward (going deeper) turns the page right to left; Back brings the previous page over from the left.
- The page hinges on its left edge (the spine) with a shadow that darkens as it turns; ~0.35 s.
- A page-turn sound with every turn, both directions. It is also the Back sound (there is no separate Back
  sound). When a press opens a new page, the page turn replaces `select` (no stacked sounds).

## Non-goals
- No turn on story dialogs (overlays on the page), on starting a gig (loading strip covers it), or on
  entering/leaving career mode from YARG's own menus.
- No in-page entrance animations (Polaroids dropping, stamps) — maybe later.
- YARG's menus outside career are unchanged.

## Anti-goals
- Input must never wait on the animation: a press mid-turn finishes the turn instantly. Fast menu navigation
  must not get slower.
- No changes to YARG's MenuManager (it swaps menus instantly via SetActive) or to YARG.Core.

## Approaches
1. **Snapshot overlay (chosen).** Capture the leaving screen, lay the picture on top, switch the real menu
   underneath, then turn the picture away around the left edge. On Back, also capture the arriving page (one
   frame later) and turn it in over the leaving one. Works the same for every career screen; no YARG menu
   code touched.
2. Animate the live menu objects — rejected: needs MenuManager to keep the old menu alive during the switch.
3. 3D page-curl shader — rejected by the owner's choice; far more work.

## Sounds (same session)
- Down sound replaced by ElevenLabs take `back_4` (D:\YARG-Career\sounds\UI\guitar_strings_going_down.mp3;
  old .wav moved to sounds\old). The old `Assets/StreamingAssets/career/sounds/UI/guitar_strings_going_down.wav`
  (+ .meta) must be deleted when re-importing, or two files share the name.
- Page-turn takes: D:\YARG-Career\sounds\candidates\page_1..4.mp3 — owner picks one; import as UI/page_turn.

## Left to the builder
Capture method (ScreenCapture.CaptureScreenshotAsTexture at end of frame vs a RenderTexture), easing, shadow
shape, where the hook lives (CareerMenuBase push/pop wrappers), and how a confirm suppresses `select` when it
opens a new page.
