shader_type canvas_item;
render_mode unshaded;

// UV centre, radius in screen heights, then geographic angles in degrees.
uniform sampler2D surface : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D clouds : filter_linear_mipmap_anisotropic, repeat_enable;
uniform vec2 center = vec2(0.320, 0.897);
uniform float radius = 0.677;
uniform sampler2D elevation : filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D bathymetry : filter_linear_mipmap_anisotropic, repeat_enable;
uniform bool desert = false;
// Negative plays live. A non-negative value locks all motion for a matching still.
uniform float preview_seconds = -1.0;
uniform float longitude = 43.0;
uniform float latitude = -30.0;
uniform float roll = 21.0;
uniform float degrees_per_second = 0.1;
uniform vec3 sunlight = vec3(0.74, 0.76, -0.025);

varying float elapsed;

void vertex() {
    elapsed = preview_seconds < 0.0 ? TIME : preview_seconds;
}

vec2 globe_uv(vec3 n) {
    float t = radians(roll);
    vec2 xy = mat2(vec2(cos(t), -sin(t)), vec2(sin(t), cos(t))) * n.xy;
    float a = radians(latitude);
    vec2 yz = mat2(vec2(cos(a), -sin(a)), vec2(sin(a), cos(a))) * vec2(xy.y, n.z);
    float lon = atan(xy.x, yz.y) + radians(longitude - elapsed * degrees_per_second);
    return vec2(0.5 + lon / TAU, 0.5 - asin(clamp(yz.x, -1.0, 1.0)) / PI);
}

vec3 hash23(vec2 p) {
    vec3 h = fract(p.xyx * vec3(0.1031, 0.1030, 0.0973));
    h += dot(h, h.yzx + 33.33);
    return fract((h.xxy + h.yzz) * h.zyx);
}

float stars(vec2 p, float size) {
    vec3 h = hash23(floor(p));
    vec2 d = (fract(p) - 0.18 - 0.64 * h.xy) * size;
    float r2 = dot(d,d) / (0.5 + 2.0 * pow(h.z, 28.0));
    return (exp(-r2) + 0.07 * exp(-r2 * 0.16)) * pow(h.z, 21.0);
}

vec3 veil(vec2 uv) {
    vec2 q = uv * vec2(16.0/9.0, 1.0);
    vec2 offset = q - vec2(1.04, -0.23);
    float glow = exp(-1.65 * dot(offset, offset));
    return vec3(0.024, 0.036, 0.055) + vec3(0.094, 0.134, 0.212) * glow;
}

vec3 space(vec2 q) {
    float lights = stars(q * 57.0, 24.0) * 0.34 + stars(q * 15.0 + 17.0, 42.0) * 0.73
        + stars(q * 5.0 + 10.0, 58.0) * 0.6;
    return vec3(0.84, 0.9, 1.0) * lights;
}

// Both cloud layers travel with the surface on a single axis.
float weather(vec2 uv) {
    float base = texture(clouds, uv).r;
    float wisps = texture(clouds, uv + vec2(-0.278, 0.168)).r;
    return base + (1.0 - base) * wisps * 0.435 * (1.0 - smoothstep(0.60, 0.78, uv.y));
}

// Cloud ridge lighting and cloud shadows follow the sun over the curved surface.
vec3 planet(vec3 n, vec3 sun) {
    float mu = dot(n, sun);
    float day = smoothstep(-0.24, 0.68, mu);
    float edge = 1.0 - n.z;
    vec3 land = texture(surface, globe_uv(n)).rgb;
    float water = 1.0 - smoothstep(0.02, 0.075, max(land.r, land.g));
    vec3 ocean = vec3(0.012, 0.103, 0.228) + land * vec3(0.17, 0.48, 0.64);
    vec3 terrain = land * vec3(0.80, 0.86, 0.76) + vec3(0.025, 0.062, 0.105);
    float forest = smoothstep(0.005, 0.065, land.g - max(land.r, land.b));
    terrain += forest * vec3(0.092, 0.165, 0.022);
    vec3 ground = mix(terrain, ocean, water);

    vec3 h = normalize(sun + vec3(0.0, 0.0, 1.0));
    float spec = max(dot(n, h), 0.0);
    ground += water * vec3(0.88, 0.95, 1.0) * (0.88 * pow(spec, 95.0) + 0.27 * pow(spec, 11.0));

    vec2 xy = n.xy / 1.002;
    vec3 cloud_n = vec3(xy, sqrt(1.0 - dot(xy,xy)));
    vec2 uv = globe_uv(cloud_n);
    vec2 step_uv = globe_uv(normalize(cloud_n + 0.00165 * sun)) - uv;
    float density = weather(uv);
    float forward = weather(uv + step_uv);
    float back = weather(uv - step_uv);
    float shadow = weather(globe_uv(normalize(n + 0.0025 * sun / max(mu,0.24))));
    float relief = clamp(0.735 + (back - forward) * 1.68, 0.24, 1.47);
    float coverage = smoothstep(0.0, 0.565, density);
    vec3 white = mix(vec3(0.663,0.76,0.91), vec3(0.92,0.96,1.0), day);
    vec3 cloud = white * (0.635 + 0.365 * density) * relief;
    vec3 albedo = mix(ground * (1.0 - 0.67 * shadow), cloud, coverage);
    float direct = smoothstep(-0.28, 0.36, mu) * (0.39 + 0.61 * max(mu,0.0));
    float scattered = smoothstep(-0.45, 0.45, mu) * 0.26;
    vec3 lit = albedo * direct + cloud * coverage * scattered;
    lit += terrain * (1.0 - water) * (1.0 - coverage) * 0.14 * smoothstep(-0.31, 0.08, mu);
    lit += vec3(0.30, 0.28, 0.22) * pow(spec, 72.0) * coverage;
    lit += vec3(0.052, 0.155, 0.275) * day * (0.35 + edge);
    lit = mix(lit, vec3(0.026, 0.37, 0.77), pow(edge, 3.0) * day);
    vec3 highlights = max(lit - 0.65, vec3(0.0));
    return min(lit, vec3(0.65)) + 0.35 * (1.0 - exp(-highlights / 0.35));
}

float grain(vec2 p) {
    vec2 i = floor(p);
    vec2 f = smoothstep(vec2(0.0), vec2(1.0), fract(p));
    return mix(mix(hash23(i).x, hash23(i + vec2(1,0)).x, f.x),
               mix(hash23(i + vec2(0,1)).x, hash23(i + vec2(1,1)).x, f.x), f.y) - 0.5;
}

// GEBCO maps are scaled independently for elevations and depths.
float height_km(vec2 uv) {
    return texture(elevation, uv).r * 6.4 + (texture(bathymetry, uv).r - 1.0) * 8.0;
}

vec3 dry_earth(vec3 n, vec3 sun) {
    vec2 uv = globe_uv(n);
    float mu = dot(n, sun);
    float h = height_km(uv);
    float depth = max(-h, 0.0);
    float basin = smoothstep(0.003, 0.086, depth);
    float coast = texture(surface, uv).r;
    vec2 q = uv * vec2(360.0,180.0);
    float dust = grain(q * 0.43) + 0.52 * grain(q * 1.8) + 0.25 * grain(q * 6.0) + 0.14 * grain(q * 18.0);
    // The deepest ocean floor is now a continuous mineral plain. Salt
    // gathers in low, flat areas, with no reflective surface at any depth.
    float deposits = smoothstep(3.35, 5.95, depth + 0.76 * dust);
    float outcrops = grain(q * 0.14) + 0.42 * grain(q * 1.27);
    float salt = deposits * smoothstep(-0.42, 0.56, outcrops + 0.23 * dust);

    // Rust on the continents and exposed sediment along the old coasts.
    vec3 rock = mix(vec3(0.48,0.203,0.085), vec3(0.97,0.685,0.38),
        clamp(0.12 + coast * 0.89 + dust * 0.34, 0.0, 1.0));
    vec3 silt = mix(vec3(0.91,0.764,0.555), vec3(0.628,0.413,0.254),
        smoothstep(0.15, 4.65, depth)) + dust * vec3(0.18,0.178,0.152);
    vec3 land = mix(rock, silt, basin);
    // Wind-scoured fields break up the broad, flat areas between ridges.
    float wind = q.x * 1.85 + q.y + 1.1 * grain(q * 0.71) + outcrops;
    float ridges = abs(sin(wind * 6.3 + 2.6 * grain(q * 1.41)));
    float fields = smoothstep(-0.03,0.42,grain(q * 0.34)) * (1.0 - smoothstep(1.0,3.0,h));
    land *= 1.0 + (ridges - 0.6) * fields * 0.16;
    land = mix(land, vec3(0.95,0.818,0.634) + dust * 0.115, salt * 0.85);

    // Sample the relief towards and away from the sun, including former ocean ridges.
    float facing = height_km(globe_uv(normalize(n + sun * 0.00088)));
    float away = height_km(globe_uv(normalize(n - sun * 0.00088)));
    float slope = (away - facing) * 0.895;
    float shade = clamp(1.0 + slope, 0.37, 1.44);
    land *= shade;
    float direct = smoothstep(-0.28,0.36,mu) * (0.33 + 0.67 * max(mu,0.0));
    vec3 lit = land * direct * 1.105;
    float air = smoothstep(-0.24, 0.68, mu) * (0.13 + 0.87 * pow(1.0 - n.z, 2.0));
    lit = mix(lit, vec3(0.74,0.536,0.34), 0.46 * air);
    return lit;
}

void fragment() {
    vec2 p = (UV - center) * vec2(16.0/9.0, -1.0) / radius;
    float r = length(p);
    vec3 sun = normalize(sunlight);
    float side = smoothstep(-0.23, 0.98, dot(p / max(r, 0.001), sun.xy));
    float dist = abs(1.0-r);
    vec3 sky = veil(UV);
    vec3 color = sky + space(UV * vec2(16.0/9.0,1.0));
    float pixel = fwidth(r);
    if (r < 1.0) {
        vec3 n = vec3(p, sqrt(max(0.0, 1.0 - r*r)));
        float fill = 0.86 - 0.47 * smoothstep(-0.15, 0.75, dot(n,sun));
        vec3 globe = desert ? dry_earth(n, sun) : planet(n, sun);
        color = mix(color, globe + sky * fill, smoothstep(0.0, pixel, dist));
    }
    // Broad blue scatter and a narrow cyan line along the sun-facing horizon.
    vec3 halo = vec3(0.067, 0.189, 0.36) * exp(-dist * 12.0);
    halo += vec3(0.01, 0.134, 0.30) * exp(-dist * 65.0);
    halo += vec3(0.136, 0.515, 0.37) * exp(-dist * 168.0);
    if (desert) {
        halo = vec3(0.24, 0.148, 0.078) * exp(-dist * 223.0)
             + vec3(0.078, 0.041, 0.017) * exp(-dist * 41.0);
    }
    color += halo * side;
    color += (hash23(floor(FRAGCOORD.xy)).x - 0.5) / 255.0;
    COLOR = vec4(color, 1.0);
}
