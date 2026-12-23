# Ascension • Prologue study

- [Blue Marble Next Generation, July 2004](https://science.nasa.gov/earth/earth-observatory/blue-marble-next-generation/base-map/) by Reto Stöckli, NASA Earth Observatory, Terra/MODIS. [Surface map](https://assets.science.nasa.gov/content/dam/science/esd/eo/images/bmng/bmng-base/july/world.200407.3x5400x2700.jpg).
- [Blue Marble clouds](https://visibleearth.nasa.gov/images/57747/blue-marble-clouds/77558l) by Reto Stöckli, NASA Goddard Space Flight Center, enhancements by Robert Simmon. The [mirrored TIFF](https://github.com/voltura/voltura-worlds/blob/main/assets/orbit/earth-clouds-8192.tif) was verified against SHA-256 d137775d8966ab8d443fd5126dc6e7ad72072bc1ed50555c5818d221735daf0f and converted to grayscale JPEG.

- [Topography and bathymetry](https://science.nasa.gov/earth/earth-observatory/blue-marble-next-generation/topography-bathymetry-maps/) by Jesse Allen, NASA Earth Observatory, using GEBCO data from the British Oceanographic Data Centre. The [terrain](https://assets.science.nasa.gov/content/dam/science/esd/eo/images/bmng/topography/gebco_08_rev_elev_21600x10800.tif) and [sea floor](https://assets.science.nasa.gov/content/dam/science/esd/eo/images/bmng/bathymetry/gebco_08_rev_bath_21600x10800.tif) maps were resampled to 8192 × 4096 grayscale PNGs for the desert shader. All water has disappeared in this fictional rendering. The mineral deposits and colors are artistic choices.

Both scenes are fictional. No NASA endorsement is implied.

## Prologue 1 to 4

- Praj supplied the Studio 95 monogram and the 17 voice recordings, music and space ambience. The first three tracks and the voices are in Audio Ascension. A copy of Praj’s [The Last Horizon](ProloguePreview/edit/The_Last_Horizon_2026-12-19T005801.mp3) scores the narration and the ending.
- The built-in imagegen tool produced the original [stills](ProloguePreview/edit/plates.md), [pose sequences](ProloguePreview/edit/motion.md) and [additional shots](ProloguePreview/edit/inserts.md). The [current shot list](ProloguePreview/edit/cinematography.md) includes eighteen four-frame sequences and nine single shots from the latest two rounds of art, as well as the earlier images. Godot renders the planets, camera motion, shutter trails, effects and titles.
- The [sound design](ProloguePreview/edit/sound.md), date motif and dialogue processing were created for Ascension. The inactive scratch takes in edit/takes were made with [Kokoro-82M](https://huggingface.co/hexgrad/Kokoro-82M) and [kokoro-onnx](https://github.com/thewh1teagle/kokoro-onnx). All dialogue comes from Praj's recordings. The protest chorus was built locally from the supplied crowd line.

## First Light astronomy catalogues

> **Astronomical data**
>
> This research has made use of the NASA Exoplanet Archive, which is operated
> by the California Institute of Technology, under contract with the National
> Aeronautics and Space Administration under the Exoplanet Exploration Program.
>
> Star data: HYG Database v4.1 by David Nash (astronexus.com), licensed
> CC BY-SA 4.0.
>
> Galaxy data: OpenNGC by Mattia Verga, licensed CC BY-SA 4.0.
>
> This research has made use of the NASA/IPAC Extragalactic Database (NED),
> which is funded by the National Aeronautics and Space Administration and
> operated by the California Institute of Technology.
>
> Some galaxy and cluster distances and the Sun's orbital path are approximate
> values prepared for this game.

Licence note: HYG and OpenNGC are CC BY-SA 4.0. `data/stars.json` and
`data/galaxies.json` are adapted from them, so those two data files must stay
under CC BY-SA 4.0 with the attribution above (this applies to the data files,
not the game code). If Gaia or SDSS data is added later, add "ESA/Gaia/DPAC"
and the SDSS acknowledgement.

[Catalogue manifest](HeliosStudy/FirstLight/data/manifest.json) · [Derivation, credits and distance estimates](HeliosStudy/FirstLight/tools/pipeline/README.md) · [CC BY-SA 4.0](https://creativecommons.org/licenses/by-sa/4.0/). Gate assignments and the appearance of the inverse planets are fictional.
