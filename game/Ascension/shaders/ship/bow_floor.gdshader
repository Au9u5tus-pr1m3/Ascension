shader_type spatial;
render_mode blend_premul_alpha, depth_draw_never, cull_disabled, specular_disabled, shadows_disabled, fog_disabled;
// The dark glass underfoot. Space shows through it, dimmed; the room stands on its head in it, faint at your feet and clear further off.
// "mirror" is the bridge seen by a second camera below the floor (BowMirror.cs), upside down.
uniform vec3 tint : source_color = vec3(0.55, 0.66, 0.74);
uniform float dim = 0.50;
uniform float near_mirror = 0.30;
uniform float far_mirror = 0.92;
uniform float gain = 1.25;
uniform float mirror_on : hint_range(0.0, 1.0) = 0.0;
uniform sampler2D mirror : filter_linear_mipmap, repeat_disable, hint_default_black;
uniform sampler2D tex_masks : hint_default_black, filter_linear_mipmap_anisotropic, repeat_enable;
varying vec3 lp;
void vertex() { lp = VERTEX; }
void fragment() {
	float nv = clamp(abs(dot(NORMAL, VIEW)), 0.0, 1.0); float f = pow(1.0 - nv, 2.6);
	vec4 a = texture(tex_masks, lp.xz * 0.23); vec4 b = texture(tex_masks, lp.xz * 1.3 + 0.4);
	float smudge = smoothstep(0.50, 0.92, a.r) * 0.6 + b.g * 0.4;
	// every pane is laid a hair out of true, so reflections step a little at the joints
	vec2 uv = vec2(SCREEN_UV.x, 1.0 - SCREEN_UV.y) + (vec2(COLOR.b, fract(COLOR.b * 7.31)) - 0.5) * vec2(0.0036, 0.0050) + (vec2(a.r, a.b) - 0.5) * 0.0012;
	float px = 0.0007 + 0.0010 * smudge; vec3 m = textureLod(mirror, uv, 0.0).rgb * 0.40 + textureLod(mirror, uv + vec2(px, px * 1.6), 0.0).rgb * 0.15 + textureLod(mirror, uv + vec2(-px, px * 1.6), 0.0).rgb * 0.15 + textureLod(mirror, uv + vec2(0.0, -px * 2.4), 0.0).rgb * 0.15 + textureLod(mirror, uv + vec2(0.0, px * 4.0), 0.0).rgb * 0.15;
	// before the mirror camera has drawn anything its picture is whatever was in memory; one bad number here would whiten the whole room through the reflection probe
	if (mirror_on < 0.001 || any(isnan(m)) || any(isinf(m))) m = vec3(0.0); m = min(m, vec3(24.0));
	float k = mix(near_mirror, far_mirror, f) * mix(1.0, 0.72, smudge);
	// towards the nose the floor clears, so from the chair there is no line where floor meets front glass
	float front = smoothstep(-27.8, -20.0, lp.z);
	ALBEDO = vec3(0.0); METALLIC = 0.0; SPECULAR = 0.5 * (1.0 - mirror_on); ROUGHNESS = 0.06 + smudge * 0.10;
	EMISSION = m * mix(tint * 1.25, vec3(1.0), 0.6) * k * gain * mirror_on + tint * 0.0016 * (0.4 + smudge);
	EMISSION *= front;
	ALPHA = clamp(dim + (0.94 - dim) * f * f * 0.75 + smudge * 0.05, 0.0, 0.97) * front;
}
