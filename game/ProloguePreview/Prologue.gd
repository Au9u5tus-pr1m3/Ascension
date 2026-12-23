extends Control
## Opening through Prologue 4. One master clock for the shader, edit and audio.
const BLACK := 0.8
const DRY := 120.4
const END := 132.4
const TITLE := "EARTH · 2052"
const SHOTS := [
    # In, out, image, treatment, lens travel, pan X/Y, optional first/last pose.
    # Over the shoulder, reflections, then a hand left empty.
    [12.80, 15.08, "move_steam", 6, .048, .043, -.009, 0., 3.],
    [15.08, 17.95, "anim_argument", 1, .05, .032, -.013, 0., 5.],
    [17.95, 19.47, "anim_answer", 1, .026, .017, -.01, 0., 2.],
    [19.47, 21.56, "move_window", 6, .062, .039, -.008, 0., 3.],
    [21.56, 23.78, "cine_thread", 6, -.082, -.044, .014],
    [23.78, 26.23, "move_sway", 6, -.049, .007, .008, 0., 3.],
    [26.23, 27.58, "anim_smile", 1, -.026, .014, -.012, 0., 4.],
    [27.58, 30.66, "anim_plea", 1, .052, .021, 0., 0., 6.],
    [30.66, 32.76, "move_vow", 6, .056, -.024, -.012, 0., 3.],
    [32.76, 34.02, "anim_reach", 1, .028, -.015, 0., 5., 8.],
    [34.02, 35.20, "anim_drape", 6, -.023, 0., 0., 4., 8.],
    # Keep the last commercial voice over the protest.
    [35.2, 36.55, "platform", 2, .062, -.031, -.019],
    [36.55, 37.79, "stage", 2, .037, .014, -.015],
    [37.79, 40.19, "anim_walk", 2, .097, 0., -.01, 0., 6.],
    [40.19, 41.52, "anim_lenses", 2, -.061, -.02, 0., 0., 4.],
    [41.52, 44.92, "anim_turn", 2, .074, 0., .01, 0., 4.],
    [44.92, 46.09, "anim_walk", 2, -.108, 0., 0., 6., 8.],
    [46.09, 49.96, "move_podium", 2, .089, .047, .019, 0., 3.],
    [49.96, 51.12, "anim_lenses", 2, .07, .015, 0., 4., 8.],
    [51.12, 52.68, "control", 7, .077, .036, .02],
    [52.68, 56.08, "anim_turn", 2, .125, 0., -.016, 4., 8.],
    # The pitch for the merge continues uninterrupted over the street.
    [56.08, 56.49, "anim_rush", 2, .036, -.022, .007, 0., 5.],
    [56.49, 58.66, "move_voice", 2, .042, .027, -.012, 1.05, 3.],
    [58.66, 59.40, "street", 2, -.038, -.022, .005],
    [59.40, 61.67, "line", 2, -.082, .026, 0.],
    [61.67, 64.33, "anim_queue", 2, .04, -.013, 0., 0., 8.],
    [64.33, 64.87, "anim_rush", 2, .032, -.019, .008, 5., 8.],
    [64.87, 66.62, "anim_riot", 2, .052, -.025, .005, 0., 8.],
    [66.62, 68.52, "move_barricade", 2, .068, .016, -.009, 0., 3.],
    [68.52, 69.61, "anim_surge", 2, -.049, -.027, .003, 3., 8.],
    [69.61, 71.14, "move_streetfire", 2, -.032, -.023, -.006, 0., 3.],
    [71.14, 72.34, "alley", 2, -.083, .016, -.006],
    # Camera follows data cables into cooling pipes and out to the coast.
    [74.20, 76.00, "cine_aisle", 3, .086, -.042, .006],
    [76.00, 78.63, "move_walk", 3, .076, -.033, .008, 0., 3.],
    [78.63, 81.02, "cine_pilot", 3, .045, .031, .009],
    [81.02, 82.66, "cine_cables", 3, .039, -.032, -.012],
    [82.66, 85.79, "cine_switchyard", 3, -.071, .042, -.013],
    [85.79, 87.42, "grid", 4, -.049, -.029, -.012],
    [87.42, 90.71, "move_smog", 4, .051, -.029, -.017, 0., 3.],
    [90.71, 92.36, "cine_drain", 4, .043, .022, .013],
    [92.36, 94.04, "move_spill", 4, .046, -.019, .016, 0., 3.],
    [94.04, 97.17, "move_reef", 4, .061, .029, -.012, 0., 3.],
    [97.17, 99.05, "move_tide", 4, .034, -.028, -.022, 0., 3.],
    [99.05, 100.63, "move_shore", 4, -.047, .012, -.016, 0., 3.],
    [100.63, 102.31, "line", 5, .137, .032, -.013],
    [102.31, 104.02, "cine_clinic", 5, .047, .046, -.013],
    [104.02, 105.71, "move_nurse", 5, .031, .043, -.003, 0., 3.],
    [105.71, 108.97, "move_ward", 5, .091, .034, -.014, 0., 3.],
    [108.97, 110.46, "cine_forest", 4, -.045, .026, -.013],
    [110.46, 112.30, "move_wildfire", 4, .031, .028, -.009, 0., 3.],
    [112.30, 117.14, "move_squall", 4, -.055, -.017, .007, 0., 3.],
    [117.14, DRY, "cine_flats", 4, -.142, -.018, -.011]
]
# A few shots have their own light and lens cues, keyed by the source image.
const PRACTICALS := {
    "move_voice": 18, "move_barricade": 19, "move_streetfire": 20,
    "move_smog": 21, "move_spill": 22,
    "cine_pilot": 1, "cine_cables": 2, "cine_switchyard": 3, "move_reef": 4,
    "move_tide": 5, "move_shore": 23, "cine_forest": 6, "move_squall": 7, "move_wildfire": 24, "cine_flats": 8,
    "cine_drain": 9, "cine_aisle": 16, "move_walk": 10, "move_steam": 11, "move_window": 12,
    "move_vow": 13, "cine_thread": 14, "move_sway": 15, "move_nurse": 17
}
const FLICKER := [36.68,37.2,37.48,38.33,39.22,39.56,40.51,41.01,41.48,42.76,43.57,44.51,45.82,46.12,47.96,49.48,50.14,52.77,54.53]
const TEARS := [35.2,56.08,58.91,64.33,72.11]
const CLEAR := [[15.32,17.87],[19.63,21.07],[24.03,25.92],[26.23,26.79],[28.71,32.38]]
# At 24 fps each memory break lasts a few frames, between the key lines.
const BREAKS := [[15.03,.16,.47],[18.39,.21,.59],[23.68,.14,.59],[32.67,.24,.74]]
const FAILURES := [[130.65,.118,.37],[131.28,.197,.66],[131.80,.196,.86],[132.045,.315,1.]]
@onready var interference: ColorRect = $Signal
@onready var earth: ColorRect = $Earth
@onready var shot: ColorRect = $Shot
@onready var sound: AudioStreamPlayer = $Sound
var clock := 0.0
var elapsed := 0.0
var short_cut := false
var subtitles := false
var paused := false
var recording := false
var plates := {}
var cues: Array
var type := SystemFont.new()
var sans := SystemFont.new()
var heavy := SystemFont.new()

func _ready():
    var args := OS.get_cmdline_user_args()
    short_cut = short_cut or args.has("--short")
    subtitles = args.has("--captions")
    recording = OS.has_feature("movie")
    type.font_names = PackedStringArray(["Consolas", "Courier New"])
    sans.font_names = PackedStringArray(["Segoe UI", "Arial"])
    heavy.font_names = sans.font_names
    heavy.font_weight = 650
    cues = JSON.parse_string(FileAccess.get_file_as_string("res://film/captions.json"))
    earth.set_process_unhandled_key_input(false)
    if not short_cut:
        for item in SHOTS:
            var key: String = item[2]
            if not plates.has(key):
                plates[key] = load("res://film/%s.png" % key)
    sound.stream = load("res://film/pair.ogg" if short_cut else "res://film/prologue.ogg")
    frame_at(0.0)
    sound.play()

func _process(delta):
    if paused:
        return
    if recording or not sound.playing:
        elapsed += delta
    else:
        var play_time := sound.get_playback_position() + AudioServer.get_time_since_last_mix()
        elapsed = maxf(elapsed, play_time - AudioServer.get_output_latency())
    frame_at(elapsed + (107.6 if short_cut and elapsed >= 12.8 else 0.0))
    if clock >= END + 0.58 and not recording:
        get_tree().quit()

func _unhandled_key_input(ev):
    if ev is InputEventKey and ev.pressed and not ev.echo:
        match ev.keycode:
            KEY_ESCAPE:
                get_tree().quit()
            KEY_SPACE:
                paused = not paused
                sound.stream_paused = paused
            KEY_C:
                subtitles = not subtitles
                queue_redraw()
            KEY_LEFT, KEY_RIGHT:
                var limit := 25.0 if short_cut else 132.0
                elapsed = clampf(elapsed + (5.0 if ev.keycode == KEY_RIGHT else -5.0),0.0,limit)
                sound.play(elapsed)
                sound.stream_paused = paused
                frame_at(elapsed + (107.6 if short_cut and elapsed >= 12.8 else 0.0))

func pulse(t: float, events: Array, width: float) -> float:
    var energy := 0.0
    for at in events:
        if t >= at and t < at + width:
            energy = maxf(energy, 1.0 - smoothstep(at, at + width, t))
    return energy

func frame_at(t: float):
    clock = t
    var dry := t >= DRY
    earth.visible = (t >= BLACK and t < 12.8) or (dry and t < END)
    earth.material.set_shader_parameter("desert",dry)
    # Return to the exact opening longitude on the last cut.
    var seconds := t - DRY if dry else t - BLACK
    earth.material.set_shader_parameter("preview_seconds",maxf(0.,seconds))
    signal_at(t,dry)
    $Mark.modulate.a = smoothstep(3.2,4.35,t) * (1.0-smoothstep(6.12,7.44,t))
    shot.visible = false
    if not short_cut and t >= 12.8 and t < DRY:
        for item in SHOTS:
            if t >= item[0] and t < item[1]:
                show_plate(item,t)
                break
    queue_redraw()

func signal_at(t: float, dry: bool):
    interference.visible = false
    if (not dry and (t < 12.8 or t >= 35.2)) or t >= END:
        return
    var loss := smoothstep(132.02,132.38,t) if dry else 0.0
    var intensity := loss
    for event in (FAILURES if dry else BREAKS):
        var phase: float = (t-event[0])/event[1]
        if phase >= 0.0 and phase < 1.0:
            intensity = maxf(intensity,event[2]*(1.0-smoothstep(.25,1.0,phase)))
    if intensity <= 0.0:
        return
    interference.visible = true
    var effect: ShaderMaterial = interference.material
    effect.set_shader_parameter("clock",t)
    effect.set_shader_parameter("ending",dry)
    effect.set_shader_parameter("intensity",intensity)
    effect.set_shader_parameter("loss",loss)

func show_plate(item: Array, t: float):
    var focus := 0.0
    var light := 1.0
    if item[3] in [1,6]:
        for window in CLEAR:
            focus = maxf(focus, smoothstep(window[0]-.21,window[0],t) * (1.0-smoothstep(window[1],window[1]+.45,t)))
        light = smoothstep(12.8,13.49,t) * (1.0-smoothstep(34.45,35.17,t))
        light *= (.79 + .22*focus + .041*sin(t*1.72)) if item[3] == 1 else 1.0
    var mat: ShaderMaterial = shot.material
    shot.visible = true
    var grid := 2 if String(item[2]).begins_with("move_") else (3 if item.size()==9 else 1)
    mat.set_shader_parameter("grid_size",grid)
    mat.set_shader_parameter("shot_seconds",float(item[1]-item[0]))
    mat.set_shader_parameter("span",Vector2(item[7],item[8]) if item.size() == 9 else Vector2.ZERO)
    mat.set_shader_parameter("practical",PRACTICALS.get(item[2],0))
    mat.set_shader_parameter("doorway",item[2] == "line" and item[3] == 5)
    mat.set_shader_parameter("rain",item[2] in ["line","anim_surge","anim_riot","street","move_voice","move_barricade","move_streetfire","anim_queue","anim_rush"])
    mat.set_shader_parameter("siren",item[2] in ["anim_surge","anim_riot","street","move_voice","move_barricade","move_streetfire","anim_rush","alley"])
    mat.set_shader_parameter("plate", plates[item[2]])
    mat.set_shader_parameter("seconds", t)
    var position_in_shot: float = (t-item[0])/(item[1]-item[0])
    mat.set_shader_parameter("progress",position_in_shot)
    mat.set_shader_parameter("mode", item[3])
    mat.set_shader_parameter("lens", item[4])
    mat.set_shader_parameter("drift",Vector2(item[5],item[6]))
    mat.set_shader_parameter("flash",0.32 * pulse(t,FLICKER,0.139))
    mat.set_shader_parameter("damage",pulse(t,TEARS,0.163))
    mat.set_shader_parameter("exposure",light)
    mat.set_shader_parameter("ghosts",1.0-focus)

func lettering(words: String, point: Vector2, opacity: float):
    for i in words.length():
        draw_string(type, point+Vector2(i*27,0),words[i],HORIZONTAL_ALIGNMENT_LEFT,-1,37,Color(.88,.935,.98,opacity))

func news():
    if clock < 36.55:
        draw_rect(Rect2(0,0,2560,1440), Color(0.,.012,.027,.69))
        lettering("2060".left(maxi(0,1+int(floor((clock-35.4)/.085)))),Vector2(143,1308),1.)
    if clock >= 36.55 and clock < 56.08 and (clock < 51.12 or clock >= 52.68):
        draw_rect(Rect2(126,92,124,52),Color(.73,.105,.093))
        draw_string(heavy,Vector2(126,129),"LIVE",HORIZONTAL_ALIGNMENT_CENTER,124,30,Color.WHITE)
        draw_rect(Rect2(250,92,284,52),Color(.023,.045,.061,.91))
        draw_string(type,Vector2(250,128),"WORLD SERVICE",HORIZONTAL_ALIGNMENT_CENTER,284,28,Color.WHITE)
    if clock >= 41.52 and clock < 49.96:
        var pos := Vector2(125,1092)
        var reveal := smoothstep(41.52,41.82,clock) * (1.0-smoothstep(49.61,49.96,clock))
        draw_rect(Rect2(pos,Vector2(1100*reveal,107)),Color(.023,.045,.061,.91))
        draw_rect(Rect2(pos,Vector2(10,107)),Color(.86,.13,.1,.94))
        if reveal > .98:
            draw_string(heavy,pos+Vector2(41,71),"MIRA BECOMES FIRST HUMAN TO MERGE",HORIZONTAL_ALIGNMENT_LEFT,-1,48,Color(.94,.965,.99))
    if clock >= 72.11:
        var shrink := 1.-smoothstep(72.14,72.34,clock)
        draw_rect(Rect2(Vector2.ZERO,size), Color(.004,.006,.01,1.-shrink))
        var line := 1.-smoothstep(72.35,72.58,clock)
        draw_rect(Rect2(1280-1280*line,718,2560*line,5+140*shrink),Color(.79,.89,.99,line*(1.-shrink)))

func _draw():
    if clock < 2.1:
        draw_rect(Rect2(Vector2.ZERO,size),Color(0,0,0,1.-smoothstep(.8,2.1,clock)))
    if clock >= END:
        draw_rect(Rect2(Vector2.ZERO,size),Color.BLACK)
        return
    var alpha: float = $Mark.modulate.a
    if alpha > 0.0:
        var label := "STUDIO 95"
        for i in label.length():
            draw_string(heavy, Vector2(1576+28*i,686), label[i], HORIZONTAL_ALIGNMENT_CENTER,28,25,Color(.95,.97,1.,alpha))
    var baseline := Vector2(143,1308)
    if clock >= 8.2 and clock < 12.8:
        lettering(TITLE.left(1 + int((clock-8.2)/.119)),baseline,1.-smoothstep(11.15,12.08,clock))
    if clock >= 35.2 and clock < 74.2:
        news()
    if clock >= DRY+7.7:
        var count := 1+int((clock-DRY-7.7)/.09)
        lettering("EARTH · ".left(count),baseline,1.0)
        var offset := baseline+Vector2(216,0)
        var t := clock-DRY-8.61
        if t < 0.0:
            lettering("20".left(maxi(0,count-8)),offset,1.)
        else:
            var blur := smoothstep(1.1,2.85,t)
            for i in range(7):
                var year := 2060+int(5.*(exp((t-i*.004)*3.15)-1.))
                lettering(str(year),offset+Vector2(0,i*blur*2),1.-.72*blur if i==0 else blur*.19)
    if subtitles and not short_cut:
        for cue in cues:
            if clock >= cue[0] and clock < cue[1]:
                var text: String = cue[2]
                var width := sans.get_string_size(text,HORIZONTAL_ALIGNMENT_LEFT,-1,50).x
                draw_rect(Rect2(1254-width/2,1254,width+52,93),Color(0,0,0,.78))
                draw_string(sans,Vector2(0,1316),text,HORIZONTAL_ALIGNMENT_CENTER,2560,50,Color(.99,.98,.97))
                break


