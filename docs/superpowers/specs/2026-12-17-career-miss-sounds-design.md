# Career miss sounds (short design)

Approved by the owner 2026-12-17.

## Why
Misses in career gigs should feel like Guitar Hero: a sour clank every time. Today YARG only plays its
miss sound when a 10+ streak breaks, so most misses are silent apart from the muted track.

## Approaches
- **A (picked): career gigs get their own GH-style miss sounds.** Quickplay stays stock YARG.
- B: drop YARG's streak rule in career and keep YARG's sound. Rejected: the sound itself is most of the GH feel.
- C: replace YARG's miss sounds for the whole game. Rejected: it changes things outside career.

## Behaviour
- Only while a career gig is running (`CareerSession.Active`), never while a replay is seeking.
- **Missed note** (any streak): a random `miss_guitar_N` take, for five-fret guitar/bass, five-lane keys and pro keys.
  YARG's own `SfxSample.NoteMiss` is suppressed in career, so the two never play together.
- **Wrong strum or wrong key** (overstrum/overhit): the same clank family, replacing YARG's
  `Overstrum1..4`. It still respects `OverstrumAndOverhitSoundEffects`.
- **Drums** (missed note or overhit): a random `miss_drums_N` take (a dead stick clack).
- **Vocals:** nothing (YARG has no discrete "missed" moment for vocals).
- **Kept as is:** stem mute and camera punch.
- **Throttle:** at most one career miss sound every 0.1 s.
- **Volume:** follows YARG's SFX volume, like the other career sounds.

## Sounds
- Source: `D:\YARG-Career\sounds\missing\miss_guitar_<n>` and `miss_drums_<n>` (any extension that CareerSounds reads),
  imported by `YARG.Career/tools/import_career_sounds.py` into StreamingAssets `career/sounds/missing`.
- About 4 takes each. Claude makes the candidates with ElevenLabs (the owner's credits) into
  `sounds\candidates` and the owner picks; the owner may drop in their own files instead.
- If a family has no files, YARG's stock behaviour plays, so a missing file never means silence by accident.

## Left to the builder
- Where the hook lives (in TrackPlayer/derived players, or a small career helper they call).
- Whether a StemMixer can restart while still playing, or needs a few voices per take.
- The pure, testable parts (take choice, throttle) go in YARG.Career with unit tests.
