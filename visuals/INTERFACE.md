# Deck 3 visual interface

## `res://visuals/scenes/ArkDeck.tscn`

The root is `Ascension.Visuals.ArkDeck` (Node2D). Run the scene to see Deck 3 framed by its preview camera. In the game, DeckView creates the same renderer directly as its child `ArkDeck` without the preview camera. It uses the existing Ark origin and 10 pixels per unit. If any map is unavailable DeckView draws the original deck instead. Only Science & Life is supported so far.

| Export | Default | Effect |
|---|---|---|
| AlertState | ArkDeck.Alert.Normal | Set to ArkDeck.Alert.RedAlert for warning lights. |
| Night | false | Dims surfaces and reduces lamp pools. |
| Damage | 0 | Scorch and repair overlay opacity from 0 to 1. |
| GroveLife | 0 | Fraction of 12 sites filled in ArkLive order. Pass count / 12f for whole sites. |

All setters request a redraw. No signals. Room signs, actors, sliding leaves, moving cars and Brain progress remain live game drawings. When wiring the states, avoid doubling the existing life, alert, repair and night effects. Keep the original effects for the fallback. The planting sites beside the tube have visual offsets for clearance.

## `res://visuals/scenes/AssetGallery.tscn`

Run the scene with F6. The AssetGallery root displays all eight textures and a composite. Keys 1–5 show normal, night, red alert, damage and full life respectively. The gallery has no exports or signals.
