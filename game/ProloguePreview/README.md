# Ascension • Prologue

[Watch the prologue](proof/Ascension_Prologue.mp4) · [Noah and Mira excerpt](proof/Noah_and_Mira.mp4) · [News excerpt](proof/Prologue_3_News.mp4) · [Narration and ending](proof/Prologue_4_Ending.mp4) · [Voice edit](proof/Noah_and_Mira_Voices.mp3) · [English subtitles](proof/prologue.srt)

Double-click **Play Prologue.bat** in the Ascension folder or press F5 in this Godot 4.8 .NET project. The sequence runs through [Prologue 4](../../docs/story/00_prologue.md) and ends on black after the year counter. Waking follows in the story and is outside this cut.

**Space** pauses or resumes, **C** toggles dialogue captions, **Left** and **Right** seek five seconds and **Esc** exits. The memory, news and closing planet contain brief signal disruptions. The press conference includes camera flashes.

| Time | Picture |
| --- | --- |
| 00:00 | Black and silence |
| 00:00.8 | Living Earth, Studio 95 and the 2052 date |
| 00:12.8 | Tea at the window, Noah and Mira, the curtain |
| 00:35.2 | 2060 broadcast, press flashes and protests |
| 01:14.2 | Server aisle, cooling system and the dying coast |
| 01:34.04 | A shoal clears the reef, a wave breaks and oil reaches the beach |
| 01:40.63 | The queue and the linking ward |
| 01:48.97 | Burned valley, stranded trawler and a dry river delta |
| 02:00.4 | Dry Earth, accelerating years and signal loss |
| 02:12.4 | Cut to black |
| 02:13 | End |

## Picture

Both Earth shots run for 12 seconds. The camera stays locked with 0.1° per second of axial rotation. The last shot starts at the same longitude with a fully exposed seabed and zero water. The supplied [95 monogram](film/95.png) is unchanged. Mark.gdshader keys out the paper and displays it in white.

The [shot list and image prompts](edit/cinematography.md) describe the current edit. The memory, news and narration all use a slow shutter in Godot. Each frame combines 13 samples of lens movement and pose changes. The renderer samples only within one shot at a time. The orbital views, logo, dates, subtitles and news graphics are separate from this exposure. The last planet still breaks up as the counter accelerates.

Mira's fingers are bare throughout. The tea glass, open palm, couple at the window, brief touch, lectern, technician, passing nurse and patient's hand each use four new exposures. Some movement uses earlier [nine-pose sequences](edit/motion.md). The [image library](edit/plates.md) and [inserts](edit/inserts.md) include retired material. The former procedural corridor, the ring close-ups and the apartment chair are absent from the scene. The last sales pitch plays over the demonstration. The bullhorn, rain on the shield, burning car, smokestacks, outfall, fish, breaker, oil slick, wildfire and dust storm use four exposures apiece. Several machine details and establishing views use a single source with moving light, atmospheric effects and camera travel. This is a stylized montage with obscured faces and no lip sync.

Edit shot timing and pose ranges in [Prologue.gd](Prologue.gd). Adjust the shutter, lighting and weather in [Footage.gdshader](film/Footage.gdshader). The [screen shader](film/Signal.gdshader) applies short signal breaks between key lines and a longer dropout across the closing planet and date.

## Sound

The mix uses 17 original voice MP3s from the Ascension project's Audio Ascension folder. Prologue 2 uses all four takes each for Noah and Mira. Prologue 3 uses both reporters, the crowd and the final voice. The five [Prologue 4 recordings](edit/prologue_4_narration.md) start at 75.27, 94.30, 99.60, 112.95 and 117.35 seconds. The recorded broadcast and narration include lines beyond the shorter written draft. The temporary voices in edit/takes are unused.

The 22.4-second memory draws from all eight [original takes](../../Audio%20Ascension/Prologue%202/). Short fragments of the surrounding argument punctuate the four lines. Even the intelligible words remain filtered and reverberant. Mira's laugh comes through. Noah's final reply stays submerged. The [isolated vocal edit](proof/Noah_and_Mira_Voices.mp3) contains the filtered voices without the score, interference or room effects. The 39-second broadcast now gives every take its own interval. [Sound cue sheet](edit/sound.md).

The first three music cues and space ambience come from Audio Ascension. The memory features a louder passage of [Two Voices](../../Audio%20Ascension/Prologue%202/mus_p2_two_voices.mp3). The crowd sings a response built from the supplied protest recording. It stays audible under the final commercial voice. [The Last Horizon](edit/The_Last_Horizon_2026-12-19T005801.mp3) carries the narration and the ending. The orchestra resolves at the cut to desert Earth and piano plays under the date. Other effects were created locally. To regenerate those effects run `python edit/design_sound.py` and `python edit/chant.py` before the mix. This overwrites the generated files in edit/effects. To substitute an effect, place a matching MP3 in the appropriate Audio Ascension/Prologue folder. Files there take priority.

Run `python edit/mix.py` with NumPy, SciPy, SoundFile and FFmpeg available to rebuild film/prologue.ogg and film/pair.ogg along with the voice-only MP3. Reimport in Godot afterward. The mix reads the original MP3s without altering them. Playback uses the bundled Ogg tracks. If timing changes, update the windows in edit/mix.py, the CLEAR and SHOTS arrays in Prologue.gd and both film/captions.json and proof/prologue.srt.

## Other previews

**Play Earth Cut.bat** shows just the [two Earth shots](proof/earth_match_cut.mp4). **Play Living Earth.bat** and **Play Desert Earth.bat** open the clean views. In these two views, Space switches states at the current angle. [Compare frames](proof/earth_comparison.jpg).

For a new offline master, run Godot from this folder with `--write-movie prologue.avi --resolution 2560x1440 --fixed-fps 24 --quit-after 3192 --disable-vsync`. Mux the English SRT as optional subtitles when encoding the AVI. Use `--script Capture.gd` or `--script Capture.gd -- --desert` to update the clean opening frames. [Credits](../CREDITS.md).
