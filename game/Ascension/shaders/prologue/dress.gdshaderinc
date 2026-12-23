// Parts: 0 cloth, 0.25 legs, 0.5 skin, 0.6 visor, 0.75 hair, 0.9 boots, 1 hard shell
uniform vec3 cloth : source_color = vec3(0.05, 0.05, 0.06);
uniform vec3 legs : source_color = vec3(0.03, 0.03, 0.035);
uniform vec3 skin : source_color = vec3(0.10, 0.06, 0.045);
uniform vec3 hard : source_color = vec3(0.02, 0.022, 0.026);
uniform float tint_vary = 0.6;
uniform float wet = 0.0;
uniform float lit_from_inside = 0.0;
uniform float blank = 0.0;
uniform vec3 inside_color : source_color = vec3(1.0);
uniform sampler2D noise : filter_linear_mipmap, repeat_enable;
