# Voxalith asset notices

The project MIT license applies only to original project source code and build/test scripts. It does not grant rights to the files in this directory. Third-party files remain under their own terms.

## Fonts

The bundled `fonts/main.ttf`, `fonts/minecraft.ttf`, and `fonts/pixel.ttf` are identical copies identified by their internal font metadata as **Monocraft Regular 4.2**, by **Idrees Hassan**. Monocraft font software is licensed under **SIL Open Font License 1.1**. The copyright and license are included in [fonts/OFL-Monocraft.txt](fonts/OFL-Monocraft.txt). [Upstream project](https://github.com/IdreesInc/Monocraft).

## Music and sound

The 32 WAV cues are edits of 20 Freesound recordings identified as [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/) on their source pages. [SOURCES.tsv](sounds/SOURCES.tsv) maps each event filename to the original page, uploader, license, high-quality preview URL, SHA-256 of that downloaded preview, cut, rate change and processing. Variations may use different excerpts of one recording. No external audio service runs in the game.

The three background pieces **Lanterns on the Lake**, **Glasshouse**, and **Wind at the Trestle**, and the jukebox piece **Solar Arcade** are original offline scores. The project's `tools/Art/score.py` renders notes and instruments without external samples into stereo Vorbis files; the game streams them as ordinary music. The five earlier MP3s have been removed from this revision because their redistribution terms were never confirmed. Older checkouts and releases are not relicensed by this change.

## Images and textures

Icons and textures are also excluded from the MIT license. Do not assume unrestricted reuse where separate terms are not specified.
