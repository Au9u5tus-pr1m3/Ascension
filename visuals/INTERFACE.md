# Deck 3 isometric preview

Run `res://visuals/scenes/IsoDeckPreview.tscn` with F6 after building the C# project. Its root is a Node3D named IsoDeckPreview. It is a standalone review scene. The game currently starts in the earlier Ark renderer.

## Controls and API

WASD or arrows walk relative to the screen. Hold Shift for fast travel. Movement switches to the close view. F toggles room framing, the wheel zooms, Q and E visit the previous and next room, and H hides the controls. Home goes to the stern platform. At a platform T jumps to the next one, wrapping at the bow. The orange ring marks the 1.8 m placeholder.

- `Visit(int i)` uses the order in deck3_walk.json, starting at zero for the Grove. Index 16 visits the transit spine.
- `SetState(int i)` selects daylight, night, alert, damage or Grove life at indices 0–4. Keyboard keys 1–5 select the corresponding index.
- `CanStand(Vector2 p)` tests a floor point in metres. `GeometryJson()` exports the room data. There are no signals or inspector settings.

Each room is a Node3D named by layout ID. Interior is the fixed mesh. Repair adds sparks and debris. Life0 through Life8 are separately visible meshes under grove, with the main tree first. IsoRoom.State selects the shader mode and switches the repair and life meshes. The shader controls practical lighting, archival scans and scorch marks. The directional light changes independently. For gameplay, bind night and alert lighting, damage and collected sites separately. The preview tests each in isolation.

## Projection

Godot Y is height. Multiply original plan (x,y) by 1.25 to obtain floor (X,Z) in metres, with +X toward the bow. Once the layout is rescaled remove that multiplication. Each room mesh uses its floor centre as origin. The orthographic camera looks down from (+1,+1,+1), yaw 45°, elevation 35.26439°. Its centre target is C. For viewport W by H and vertical camera span S, k = H/S. For world displacement (x,y,z) = P − C, pixel coordinates are

```
u = W/2 + k (x − z)/sqrt(2)
v = H/2 + k (x + z − 2y)/sqrt(6)
```

For a click on the floor use y = −C.y, a = (u − W/2) sqrt(2)/k and b = (v − H/2) sqrt(6)/k + 2y. The floor point is (C.x + (b+a)/2, C.z + (b−a)/2). Camera3D.ProjectRayOrigin and ProjectRayNormal intersecting Y=0 are equivalent. Player height is 1.8 k sqrt(2/3) pixels, or 99.2 px in the 4K walking view. See docs/iso_scale.md for per-room spans. The camera targets height 2 while walking, 3 when framed and 7 for the framed Grove.

Use a Node3D at the foot point as a sibling of the room roots, with depth testing enabled. The geometry depth buffer handles walking behind props. A billboard can use Sprite3D with alpha cutout and its bottom at floor height.

## Traversal data

`res://visuals/deck3_walk.json` stores metres in global (X,Z). Union the walk polygons with their portal rectangles. The centre of each portal is the door, and to gives its neighbour. Portals are bidirectional. Specimen prep opens into cold. Other rooms connect to spine. Subtract the exclude discs [X,Z,radius]. Bounds and exclusions include clearance for the preview figure. Add the mind-core walkway as a disc of radius 10.7 at (237.5,17.5) plus the approach rectangle [235.5,239.5] × [4,18], excluding the spine's core disc. Locks and access progression are disabled for review.

| Connection | Centre (X,Z) in metres | Destination |
|---|---|---|
| Stern, middle, bow lifts | (75,0), (250,0), (375,0) | Corresponding lifts on other decks |
| Crawlways | (150,1.95), (340,1.95) | Adjacent decks |
| Stern station | (87.5,−8.75) | Research wing |
| Research station | (268.75,−8.75) | Grove |
| Grove station | (375,−8.75) | Bow |
| Bow station | (481.25,−8.75) | Stern in preview |

Tram track extends from X=25 to X=487.5. Boarding points use station X and Z=−4. The train and rails are preview scenery. Lifts and hatches are markers for integration after approval.
