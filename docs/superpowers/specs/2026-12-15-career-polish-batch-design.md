# Career polish batch: quiet lists, 5-star line, manager faces, shorter story

Approved by the owner 2026-12-15 ("other than that it looks good").

## What and why
1. **List navigation sound.** The guitar up/down run on every row of the fame page was too much. All career
   menus now play a quiet click (`UI/menu_tick.wav`) on a single Up/Down press. A held key that auto-repeats
   stays silent. The guitar files stay on disk, unused.
2. **5 stars + high score.** YARG's "High score!" voice and the venue win sound overlapped. In career, YARG's
   voice lines (high score, full combo) no longer play at all; the career clip replaces them (owner:
   "replace the YARG voice line in career"). A 5-star (or gold) pass that is also a high score plays
   one combined line, `winning/five_stars_high_score.mp3`, generated with ElevenLabs (voice Jarnathan, take A;
   take B is in `D:\YARG-Career\sounds\candidates`). Any other pass plays the venue win sound. If the
   combined clip is missing, the venue win sound plays instead. The rule is `CareerSoundNames.IsFiveStarHighScore`.
3. **New venue photos.** venue 2–4, versions a/b/c.
4. **The manager in band talk.** Story dialogs show the manager's face instead of the venue photo; the caption
   is the manager's name. Faces are the owner's five expressions
   (`Resources/Career/GarageDays/Manager/manager_<mood>.png`, imported with
   `tools/import_manager_photos.py`). Each face is picked by `ManagerMoods.For(kind, attempt)`:
   - failed song: angry
   - 5+ stars: thrilled
   - 4 stars: happy
   - 3 stars: smug
   - 2 or fewer stars: unimpressed
   - intros: smug
   - encore lead-in and show wrap-up: happy
   - fame wall: unimpressed
   - call-back: thrilled

   If the face is missing, the dialog falls back to the venue photo.
5. **Shorter AI text.** The prompt asks for one short paragraph:
   - Song reactions and the manager: 2 sentences.
   - Everything else: 3 sentences.

   `StoryLimits.Shorten` then enforces it. It folds line breaks into one paragraph and keeps the first N
   sentences, where an ellipsis doesn't end a sentence. It caps length at 240 characters (reaction),
   300 (manager) or 450 (others), cutting after a whole sentence.

## Not done
- No Ollama `num_predict` cap. The reply is JSON that also carries the summary and cast, so a token cap
  could cut the JSON and push every beat onto the template text.
- The tour-bus animation is a separate brainstorm.
