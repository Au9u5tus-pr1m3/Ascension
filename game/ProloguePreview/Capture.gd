extends SceneTree

func _initialize():
    call_deferred("capture")

func capture():
    var args = OS.get_cmdline_user_args()
    var variant := "desert" if args.has("--desert") else "living"
    args.erase("--desert")
    var seconds := 0.0
    if not args.is_empty():
        if not args[0].is_valid_float() or args[0].to_float() < 0.0:
            push_error("Use a non-negative time in seconds after --")
            quit(1)
            return
        seconds = args[0].to_float()
    var scene = load("res://Orbit.tscn").instantiate()
    scene.material.set_shader_parameter("preview_seconds", seconds)
    root.add_child(scene)
    await process_frame
    await RenderingServer.frame_post_draw
    var frame = root.get_texture().get_image()
    var suffix := "_%ss" % str(seconds) if seconds > 0.0 else ""
    var path := "res://proof/prologue_earth_%s%s.png" % [variant, suffix]
    print("Capturing ", frame.get_size(), " at ", seconds, " seconds to ", path)
    quit(frame.save_png(path))

