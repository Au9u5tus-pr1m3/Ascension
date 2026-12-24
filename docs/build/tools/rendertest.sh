#!/bin/bash
export DEBIAN_FRONTEND=noninteractive
apt-get install -y -qq mesa-vulkan-drivers vulkan-tools libgl1-mesa-dri libegl1 libxkbcommon0 libxcursor1 libxinerama1 libxrandr2 libxi6 libasound2t64 libpulse0 >/dev/null 2>&1
vulkaninfo --summary 2>&1 | grep -iE 'deviceName|driverName|apiVersion' | head -4
G=$(ls /home/claude/tools/godot/*/Godot_v4.8* 2>/dev/null | grep -v Sharp | head -1); chmod +x "$G"; echo "engine: $G"; "$G" --version
mkdir -p /home/claude/rt && cd /home/claude/rt
cat > project.godot <<'P'
config_version=5
[application]
config/name="rt"
run/main_scene="res://t.tscn"
[display]
window/size/viewport_width=1280
window/size/viewport_height=720
[rendering]
renderer/rendering_method="forward_plus"
P
cat > t.gd <<'P'
extends Node3D
var n := 0
var t0 := 0
func _ready():
	var env := Environment.new(); env.background_mode = Environment.BG_COLOR; env.background_color = Color(0.01,0.01,0.02)
	env.glow_enabled = true; env.ssao_enabled = true; env.ssr_enabled = true; env.volumetric_fog_enabled = true; env.tonemap_mode = Environment.TONE_MAPPER_AGX
	var we := WorldEnvironment.new(); we.environment = env; add_child(we)
	var c := Camera3D.new(); c.position = Vector3(0,1.5,5); add_child(c)
	var l := SpotLight3D.new(); l.position = Vector3(2,4,3); l.light_energy = 12; l.shadow_enabled = true; add_child(l); l.look_at(Vector3.ZERO)
	for i in 40:
		var m := MeshInstance3D.new(); m.mesh = TorusMesh.new() if i % 2 else SphereMesh.new()
		var s := StandardMaterial3D.new(); s.metallic = 0.9; s.roughness = 0.25; s.albedo_color = Color.from_hsv(0.08, 0.4, 0.7); m.material_override = s
		m.position = Vector3((i % 8) - 3.5, i / 8 * 0.9 - 1.0, -float(i % 5)); m.scale = Vector3.ONE * 0.4; add_child(m)
	t0 = Time.get_ticks_msec()
func _process(_d):
	n += 1
	if n == 12:
		print("RENDER_MS_PER_FRAME ", (Time.get_ticks_msec() - t0) / 11.0)
		get_viewport().get_texture().get_image().save_png("/home/claude/rt/out.png"); get_tree().quit()
P
printf '[gd_scene load_steps=2 format=3]\n[ext_resource type="Script" path="res://t.gd" id="1"]\n[node name="T" type="Node3D"]\nscript = ExtResource("1")\n' > t.tscn
xvfb-run -a -s "-screen 0 1280x720x24" timeout 240 "$G" --path . --rendering-driver vulkan 2>&1 | grep -vE '^$' | tail -12
ls -la out.png
echo RENDERTEST_DONE
