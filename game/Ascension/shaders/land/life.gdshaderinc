// Shared by everything alive: how it bends, and how light comes through it. Needs air.gdshaderinc first.
varying float lit; varying vec3 pos; varying vec3 glow_through; varying float soft_;

/// Leaves right in front of the eye thin out, so nothing ever covers his sight.
bool too_near(float dist, vec2 px, float from, float to) { return dist < to && fract(52.9829189 * fract(dot(px, vec2(0.06711056, 0.00583715)) + 0.61803 * mod(floor(land_clock * 60.0), 32.0))) > ease(from, to, dist); }

float gust_at(vec2 p) { return texture(noise4, (p - land_wind.xy * land_wind.w) / 95.0).r * 0.75 + texture(noise4, (p - land_wind.xy * land_wind.w * 1.25) / 31.0).g * 0.45; }
/// Where a point of something rooted at base goes in the wind. give: 0 at the root to 1 at the tip. tall: its height in metres.
vec3 blown(vec3 v, vec3 base, float give, float tall, float beat) {
	float g = textureLod(noise4, (base.xz - land_wind.xy * land_wind.w) / 95.0, 0.0).r * 0.75 + textureLod(noise4, (base.xz - land_wind.xy * land_wind.w * 1.25) / 31.0, 0.0).g * 0.45, w = land_wind.z, slow = 1.0 / sqrt(max(tall, 0.12));
	float push = w * (0.25 + 1.15 * g), sway = sin(land_clock * 1.9 * slow + beat * 6.283 + base.x * 0.35) * (0.10 + 0.22 * w) * (0.4 + g); float a = clamp((push * 0.75 + sway) * give, -1.15, 1.15); vec3 dir = vec3(land_wind.x, 0.0, land_wind.y); float h = max(v.y - base.y, 0.0);
	vec3 o = v; o += dir * sin(a) * h * 0.85; o.y -= (1.0 - cos(a)) * h * 0.85; o += cross(dir, vec3(0.0, 1.0, 0.0)) * sin(land_clock * 2.7 * slow + beat * 11.0) * 0.05 * give * h * (0.3 + w); return o;
}
vec3 hue(float t, float gold) {
	// the one green that means life: from deep moss to gold
	vec3 a = mix(vec3(0.045, 0.082, 0.014), vec3(0.120, 0.185, 0.026), t); return mix(a, vec3(0.300, 0.265, 0.040), gold);
}
void light() {
	float nl = dot(NORMAL, LIGHT), att = ATTENUATION * (LIGHT_IS_DIRECTIONAL ? lit : 1.0), vl = max(dot(-VIEW, LIGHT), 0.0); vec3 h = normalize(VIEW + LIGHT); float nh = max(dot(NORMAL, h), 0.0), lh = max(dot(LIGHT, h), 0.0), nv = max(dot(NORMAL, VIEW), 0.05), a = max(ROUGHNESS * ROUGHNESS, 0.02);
	float front = max(nl, 0.0) * (1.0 - 0.45 * soft_) + soft_ * 0.45 * ease(-0.7, 1.0, nl); float back = max(-nl, 0.0) * 0.62 + 0.18 * soft_ + pow(vl, 5.0) * 0.85;
	DIFFUSE_LIGHT += LIGHT_COLOR / PI * att * (vec3(front) + glow_through * back / max(ALBEDO, vec3(0.02))); SPECULAR_LIGHT += LIGHT_COLOR / PI * att * max(nl, 0.0) * min(ggx(nh, a) * smith(max(nl, 0.0), nv, a) * PI, 12.0) * (0.04 + 0.96 * pow(max(1.0 - lh, 0.0), 5.0)) * SPECULAR_AMOUNT;
}
