extends Node
# counts how often a controller was pressed or pushed in 20 seconds. Nothing else is looked at.
var n := 0
var t := 0.0

func _ready() -> void:
	Engine.max_fps = 30
	print("connected: ", Input.get_connected_joypads().size())

func _input(e: InputEvent) -> void:
	if (e is InputEventJoypadButton and e.pressed) or (e is InputEventJoypadMotion and absf(e.axis_value) > 0.6):
		n += 1

func _process(d: float) -> void:
	t += d
	if t > 20.0:
		var s := "%s %s" % [Time.get_time_string_from_system(), "IN USE" if n > 0 else "quiet"]
		print(s)
		var f := FileAccess.open("res://probe.log", FileAccess.WRITE)
		f.store_line(s)
		f.close()
		get_tree().quit()
