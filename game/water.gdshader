shader_type spatial;
render_mode blend_mix, depth_draw_never, cull_disabled, shadows_disabled, specular_disabled;

// One pixel for each cell of the map: white where there is water.
uniform sampler2D mask : filter_nearest, repeat_disable;
uniform vec2 cells;
uniform vec3 deep : source_color = vec3(0.08, 0.3, 0.62);
uniform vec3 shallow : source_color = vec3(0.2, 0.55, 0.85);
uniform vec3 foam : source_color = vec3(0.72, 0.92, 1.0);

bool is_water(vec2 cell) {
	return texture(mask, (cell + 0.5) / cells).r > 0.5;
}

void fragment() {
	vec2 place = UV * cells;
	vec2 cell = floor(place);
	if (!is_water(cell)) {
		discard;
	}

	// How many cells below the surface, up to a limit.
	float depth = 8.0;
	for (int i = 1; i <= 8; i++) {
		if (!is_water(cell - vec2(0.0, float(i)))) {
			depth = float(i) - 1.0;
			break;
		}
	}

	// Slow bands of light, in steps as big as the blocks of the map.
	float glint = sin(cell.x * 0.35 + cell.y * 0.9 + TIME * 1.3) * sin(cell.x * 0.21 - cell.y * 0.5 - TIME * 0.9);
	vec3 color = mix(shallow, deep, clamp(depth / 8.0, 0.0, 1.0)) + 0.05 * step(0.55, glint);
	float surface = depth < 0.5 ? 1.0 : 0.0;
	ALBEDO = mix(color, foam, surface * 0.75);
	EMISSION = ALBEDO * 0.12;
	ALPHA = mix(0.5, 0.75, surface);
	ROUGHNESS = 1.0;
}
