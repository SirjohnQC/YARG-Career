<h1 align="center">YARG Career</h1>

<p align="center">
  <i>A Guitar Hero-style career mode for <a href="https://github.com/YARC-Official/YARG">YARG</a>:<br>
  venues, encores, fame, and a story that writes itself.</i>
</p>

<p align="center">
  <a href="https://github.com/SirjohnQC/YARG-Career/releases/latest"><b>⬇&nbsp; Download the latest release (Windows)</b></a>
</p>

<p align="center">
  <img alt="Pick your band" src="docs/images/lineup.jpg" width="49%">
  <img alt="A venue's setlist" src="docs/images/setlist.jpg" width="49%">
</p>

---

## What's in it

- **A tour, venue by venue.** Start in a garage and play your way up through eight venues. Each one has
  its own setlist, picked from your song library by difficulty, and a hidden **encore** you unlock by
  playing well.
- **Your manager tells the story.** Wins, near misses and big nights get a reaction. With
  [Ollama](https://ollama.com) installed, the lines are written live by a local AI; without it, the
  manager still talks.
- **Fame.** Every star you earn adds to your band's fame, and bigger venues want more of it. A fame page
  shows where your fame came from and which songs still have the most to give. Don't like a song? Reroll it
  with spare fame (fame beyond what the next venue needs): 50 for a spot's first reroll, then 100, 150... On Easy
  each spot gets one free reroll. To open the fame page, click the red **FAME** tag on the tour map or press Blue.
- **A gig report after every song**, with your score, stars, fame gained, and a NEW BEST stamp when you
  beat your record.
- **A scrapbook look.** Torn paper, Polaroids, tape and rubber stamps, with page-turn transitions and
  sounds to match.
- **Pick your own songs.** Choose PICK MY OWN on New Career and tick at least 15 songs; the tour is built
  from them by difficulty.
- **Up to three bands** at a time, each on its own instrument and difficulty.

## How to play

1. Download the zip from the [latest release](https://github.com/SirjohnQC/YARG-Career/releases/latest)
   and unzip it anywhere.
2. Get some songs. The easiest way is to install [YARC Launcher](https://yarg.in) and download the
   official setlist (it's free); career mode finds those songs on its own. You can also add your own
   song folders in YARG under **Settings → Songs**.
3. Double-click **`Play Career.bat`**. If Windows says *"Windows protected your PC"*, click
   **More info → Run anyway** (the game isn't code-signed).
4. In the main menu, pick **Career**, make a band and play.

Your career saves are kept in the `career-data` folder next to the game, so keep that folder when you
move or update.

## Career packs

A pack is a ready-made tour: eight venues, each with four songs and an encore. To use one, start a
New Career and change the **Songs** row to the pack you want.

Packs are plain text files kept with your songs. The first time you open New Career, the game copies its
setlist to `Career Packs/yarg-career-setlist.txt` inside your first song folder (the one set in Settings), so
you can edit it in any text editor. To make your own, copy that file anywhere in your song folders and give
it a name that starts with `yarg-career-setlist` (for example `yarg-career-setlist-metal.txt`). It shows up in
the Songs row the next time you open New Career. A setlist with the same `pack:` name as the game's replaces
it. The format is simple:

```text
pack: My Pack
by: Me
about: One line about the pack.

venue: The Garage
mood: Easy and bouncy.
Artist - Title
Artist - Title | Artist - Another Spelling Of The Title
Artist - Title
Artist - Title
encore: Artist - Title
```

Each venue has a `venue:` line, an optional `mood:` line, four song lines and one `encore:` line. Use
`|` to give a song more than one spelling, so it still matches if your copy is named a bit differently. A venue
can't list the same song twice.

If you don't own a song, its spot is locked and shows search buttons for Chorus Encore, RhythmVerse
and a web search. Install the chart later and the spot unlocks the next time you open the career.
Nothing you already earned gets locked again.

When you start a pack with songs missing, the game warns you and offers **Fill in**: other songs from your
library take the missing spots (another song by the same band if you have one, otherwise one of similar
difficulty), marked "stand-in". Install the real song later and it takes its spot back.

This repo hosts no audio and no charts. Packs only list song names.

## Built on YARG

YARG Career is an **unofficial** fork of [YARG](https://github.com/YARC-Official/YARG) (Yet Another
Rhythm Game) by YARC. It is **not affiliated with or endorsed by YARC**. All the gameplay, the engine and
the song support are theirs; this fork adds the career mode on top. Please support the original project.

YARG's own README is kept at [docs/YARG-README.md](docs/YARG-README.md).

The career logic lives in `YARG.Career/` (plain C#, unit-tested with NUnit) and the career screens in
`Assets/Script/Career/`.

## License

[LGPL-3.0](LICENSE), the same as YARG.
