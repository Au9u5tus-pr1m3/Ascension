extends ColorRect

var desert := false

func _ready():
    desert = OS.get_cmdline_user_args().has("--desert")
    material.set_shader_parameter("desert", desert)

# Preview both states at the current rotation without restarting the scene.
func _unhandled_key_input(event: InputEvent):
    if event is InputEventKey and event.pressed and not event.echo and event.keycode == KEY_SPACE:
        desert = not desert
        material.set_shader_parameter("desert", desert)
        get_viewport().set_input_as_handled()
