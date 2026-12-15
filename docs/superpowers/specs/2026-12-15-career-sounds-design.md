# Career sounds: design (short)

## Intent
The owner finds YARG's stock sounds a poor fit for the Garage Days career. They supplied their own sounds for
menu movement, confirming, failing a gig and passing a gig. Career mode plays those instead. Everything
outside career mode stays exactly as it is.

## Sources (owner's files)
`D:\YARG-Career\sounds\` holds three folders:
- **UI:** `guitar_strings_going_up`, `guitar_strings_going_down`, `guitar_noise_music_left`,
  `guitar_noise_music_right`, `select`, `selecting_gig` (wav).
- **failing:** `ah_man_male`, `ah_man_again_male`, `ah_man_female`, `ah_man_again_female` (mp3).
- **winning:** `venue1_2-3-stars`, `venue1_4-5star` (mp3). The owner will add 1-star ones, and later other venues.

## Goals
| Moment | Sound |
|---|---|
| Up / Down in any career menu | `guitar_strings_going_up` / `_down` |
| Left / Right (map, selectors) | `guitar_noise_music_left` / `_right` |
| Confirm a career menu item | `select` |
| Confirm Play on a setlist song | `selecting_gig` (instead of `select`) |
| Fail a career gig | `ah_man_<voice>`, replacing YARG's FailSound for career gigs only |
| Fail a song this band has failed before | `ah_man_again_<voice>` |
| Pass a career gig | `venue<n>_<range>` for the venue and star count, when the results screen shows |

- **Win-sound file names:** `venue<n>_<a>-<b>-star(s)` covers stars a..b, and `venue<n>_<a>-star(s)` covers
  exactly a. "star" and "stars" are both accepted. If nothing matches the venue and the star count, nothing
  plays.
- **Voice:** male for now. The female files ship and are ready. A later band/character creator (owner's
  idea, "sometime along the way") will pick the main character's voice. That is not part of this change.
- **"Again":** decided from the band's existing story history (an earlier failed attempt at the same song).
  No new save fields.

## Non-goals and anti-goals
- Nothing changes outside career mode: YARG's fail sound, menus and volumes stay as they are.
- No change to YARG.Core (it is a submodule).
- A missing or unreadable sound file never breaks a menu or a gig. It is skipped silently, with one log line.
- Sounds must feel instant on navigation. Lag that you can hear would be a failure.

## Approaches
1. **Career sound player on YARG's audio engine (chosen).** Built on `GlobalAudioHandler.LoadCustomFile`,
   the path the setlist preview uses. Each sound is loaded once and replayed. Volume is YARG's
   SFX volume setting.
2. Add entries to YARG's `SfxSample`. Rejected: it changes the YARG.Core submodule.
3. Raw ManagedBass samples. Rejected: it bypasses YARG's volume settings, and that logic would have to be
   rebuilt.

## How (decided)
- The files ship in `Assets/StreamingAssets/career/sounds/{UI,failing,winning}`. An import script
  (`YARG.Career/tools/import_career_sounds.py`, like `import_venue_photos.py`) copies them from
  `D:\YARG-Career\sounds`. New files can also be dropped into the build's StreamingAssets without a rebuild.
- Up/Down are hooked once in `CareerMenuBase`'s navigation scheme. Left/Right are hooked in the menus that
  have them. Confirm is hooked through `GarageControl`/row confirm.
- The fail hook is a one-line career branch at YARG's `PlayVoxSample(VoxSample.FailSound)` call
  (`GameManager.cs`).
- The win sound plays when the score screen opens after a passed career gig.
- File-name parsing and range/"again" selection are pure library code with unit tests.

## Left to the builder
- Whether a rapid repeat (holding Down) restarts the sound or overlaps it. Prefer restart, so it never
  stacks into noise.
- The exact score-screen hook point.

## Also in this round (already done)
- The selected save card shows red tape instead of the dark outline that was lost on the dark backdrop
  (c7ec5744).

## Next
- Scrapbook page-flip transitions between career screens: a separate design after this one.
