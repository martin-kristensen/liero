shader_type spatial;
render_mode blend_mix, depth_draw_never, cull_disabled, shadows_disabled, unshaded;

// One pixel for each cell of the map: white where there is lava.
uniform sampler2D mask : filter_nearest, repeat_disable;
uniform vec2 cells;
uniform vec3 hot : source_color = vec3(1.0, 0.93, 0.4);
uniform vec3 warm : source_color = vec3(1.0, 0.66, 0.1);
uniform vec3 edge : source_color = vec3(1.0, 0.97, 0.62);

bool is_lava(vec2 cell) {
	return texture(mask, (cell + 0.5) / cells).r > 0.5;
}

float random(vec2 cell) {
	return fract(sin(dot(cell, vec2(12.9898, 78.233))) * 43758.5453);
}

// Soft patches, a few cells wide.
float patches(vec2 place) {
	vec2 corner = floor(place);
	vec2 part = smoothstep(0.0, 1.0, place - corner);
	return mix(
		mix(random(corner), random(corner + vec2(1.0, 0.0)), part.x),
		mix(random(corner + vec2(0.0, 1.0)), random(corner + vec2(1.0, 1.0)), part.x), part.y);
}

void fragment() {
	vec2 cell = floor(UV * cells);
	if (!is_lava(cell)) {
		discard;
	}

	// How many cells below the surface, up to a limit.
	float depth = 6.0;
	for (int i = 1; i <= 6; i++) {
		if (!is_lava(cell - vec2(0.0, float(i)))) {
			depth = float(i) - 1.0;
			break;
		}
	}

	// Bright veins drift slowly between darker patches, in steps as big as the blocks of the map.
	float heat = patches(cell * vec2(0.14, 0.24) + vec2(TIME * 0.12, 0.0));
	heat = 0.6 * heat + 0.4 * patches(cell * 0.33 - vec2(TIME * 0.17, TIME * 0.09));
	vec3 color = mix(warm, hot, smoothstep(0.45, 0.72, heat));

	// The surface is brightest, so that thin pools can be seen too.
	color = mix(color, edge, 0.85 * (1.0 - smoothstep(0.0, 2.0, depth)));

	// Now and then a bubble comes up.
	vec2 place = floor(cell / 3.0);
	float age = fract(TIME * 0.4 + random(place));
	if (random(place + floor(TIME * 0.4 + random(place))) > 0.96 && age < 0.35) {
		color = mix(color, vec3(1.0, 1.0, 0.8), 0.8);
	}

	ALBEDO = color;
	ALPHA = 0.94;
}
