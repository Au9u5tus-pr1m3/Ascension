extends SceneTree
## Run inside ProloguePreview, keeping its standalone cut and launcher intact.
# Keep the volunteer anonymous in the news, including on seeks and replays.
class LumenCut extends "res://Prologue.gd":
    func news():
        if clock < 41.52 or clock >= 49.96:
            super.news()
            if clock > 39.435 and clock < 41.375:
                draw_rect(Rect2(0,0,2560,1440),Color(0.015,0.026,0.04,0.52))
                for i in 64:
                    var y := fposmod(67.0*i + 2.4*floor(clock*23)*i,1440.0)
                    draw_rect(Rect2(0,y,2560,2+i%5),Color(0.55,0.68,0.8,0.14))
            return
        draw_rect(Rect2(126,92,124,52), Color(.73,.105,.093))
        draw_string(heavy,Vector2(126,129),"LIVE",HORIZONTAL_ALIGNMENT_CENTER,124,30,Color.WHITE)
        draw_rect(Rect2(250,92,284,52),Color(.023,.045,.061,.91))
        draw_string(type,Vector2(250,128),"WORLD SERVICE",HORIZONTAL_ALIGNMENT_CENTER,284,28,Color.WHITE)
        var reveal := smoothstep(41.52,41.82,clock)*(1.0-smoothstep(49.61,49.96,clock))
        draw_rect(Rect2(125,1092,1000*reveal,107),Color(.023,.045,.061,.91))
        draw_rect(Rect2(125,1092,10,107),Color(.86,.13,.1,.94))
        if reveal > .98:
            draw_string(heavy,Vector2(166,1163),"FIRST HUMAN MERGE CONFIRMED",HORIZONTAL_ALIGNMENT_LEFT,-1,48,Color(.94,.965,.99))

class SkipFilm extends Node:
    func _input(event):
        if event is InputEventKey and event.pressed and event.keycode == KEY_ESCAPE:
            get_viewport().set_input_as_handled()
            var film = get_tree().current_scene
            film.sound.stop()
            film.paused = false
            film.elapsed = film.END + 0.42

func _initialize():
    if OS.get_cmdline_user_args().has("--check"):
        create_timer(12.0).timeout.connect(func(): quit(1))
    run_film.call_deferred()

func run_film():
    var packed := load("res://Prologue.tscn") as PackedScene
    if not packed:
        quit(1)
        return
    var film = packed.instantiate()
    film.set_script(LumenCut)
    var path := (get_script().resource_path as String).get_base_dir().path_join("Signal.ogg")
    var edit := AudioStreamOggVorbis.load_from_file(path)
    if not edit or absf(edit.get_length()-133.0) > 0.05:
        push_error("Missing First Light soundtrack")
        quit(1)
        return
    root.add_child(film)
    if not film.short_cut:
        film.sound.stream = edit
        film.sound.play()
    for line in film.cues:
        if line[2].to_lower().contains("mira"):
            line[2] = "The volunteer  [signal lost]"
    current_scene = film
    film.add_child(SkipFilm.new())
    if OS.get_cmdline_user_args().has("--check"):
        await check_film(film)
    # Let the mixer release the stream during the silent black tail of the cut.
    while film.clock < film.END:
        await process_frame
    film.sound.stop()

func check_film(film):
    await process_frame
    if not film.subtitles or not film.sound.playing or film.cues.is_empty() or film.plates.is_empty() or null in film.plates.values():
        push_error("Failed to load captions, images or score")
        quit(1)
        return
    film.paused = true
    if str(film.cues).to_lower().contains("mira"):
        quit(1)
        return
    for seconds in [3.5, 19.0, 40.1, 44.7, 96.0, 126.5]:
        film.frame_at(seconds)
        await process_frame
        if OS.get_cmdline_user_args().has("--film-proof") and seconds in [40.1, 44.7]:
            await RenderingServer.frame_post_draw
            var folder := (get_script().resource_path as String).get_base_dir().path_join("../Views")
            var name := "157-interruption.png" if seconds < 41 else "158-broadcast.png"
            if root.get_texture().get_image().save_png(folder.path_join(name)) != OK:
                quit(1)
                return
        if not (film.earth.visible or film.shot.visible):
            push_error("Missing prologue frame at %s" % seconds)
            quit(1)
            return
    print("PASS prologue pictures, audio and captions. Checking automatic exit.")
    film.paused = false
    film.elapsed = 131.0
    film.sound.seek(film.elapsed)
