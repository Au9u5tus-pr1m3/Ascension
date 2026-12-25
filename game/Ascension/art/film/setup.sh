#!/bin/bash
# Puts the scripts of the film where they expect to lie: /home/claude/work/{sand,nets,film,sound,voice}, with /home/claude/gpt for Astra's version.
# The theatre also runs from any folder, on Praj's PC too: only theatre/ and phylo/, side by side, are needed there.
set -e; H="$(cd "$(dirname "$0")" && pwd)"; R="$(cd "$H/../../../.." && pwd)"; W=/home/claude/work; mkdir -p $W/{sand,nets,film,sound,voice,keys} /home/claude/gpt
cp "$H"/theatre/*.py "$H"/theatre/grains.c "$H"/theatre/human.npz $W/sand/; cp -r "$H"/phylo $W/; cp "$H"/scenes/*.py $W/nets/; cp "$H"/sound/*.py $W/sound/; cp "$H"/final.py $W/film/; cp "$H"/voice/*.py $W/voice/
# Astra's pictures and sound kit are only on her branch
cd "$R"; git fetch -q --depth 1 origin codex/helios-first-light && git archive FETCH_HEAD game/ProloguePreview | tar -x -C /home/claude/gpt
mkdir -p $W/sound/game/ProloguePreview; cp -r /home/claude/gpt/game/ProloguePreview/edit $W/sound/game/ProloguePreview/
[ -d "$W/sound/Audio Ascension" ] || echo "Praj's recordings are only on his PC: put the folder 'Audio Ascension' into $W/sound"
# the mix of the fifth build: everything outside the narration still comes from it
git show 87a0e8d:game/Ascension/assets/audio/prologue/prologue.ogg > $W/sound/fifth.ogg && ffmpeg -y -loglevel error -i $W/sound/fifth.ogg -c:a pcm_f32le $W/sound/mine.wav || echo "the fifth build's mix is missing: git fetch --unshallow"
echo "scripts are in $W. Weights to fetch into $W/nets: see docs/build/FILM.md"
