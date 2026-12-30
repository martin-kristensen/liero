shader_type spatial;
render_mode unshaded, blend_add, depth_test_disabled, shadows_disabled;

// A round energy shield: a bright edge that shimmers, and almost nothing in the middle.

uniform vec4 color : source_color = vec4(0.2, 0.5, 1.0, 1.0);

// How much of the shield is left, from 0 to 1.
uniform float strength = 1.0;

// Goes to 1 when it is hit, and back to 0.
uniform float flash = 0.0;

void fragment() {
	vec2 place = UV * 2.0 - 1.0;
	float from_middle = length(place);
	float angle = atan(place.y, place.x);

	float inside = 1.0 - smoothstep(0.88, 1.0, from_middle);
	float edge = pow(min(from_middle / 0.9, 1.0), 5.0) * inside;
	float shimmer = 0.85 + 0.15 * sin(angle * 5.0 + TIME * 3.0) * sin(angle * 3.0 - TIME * 2.0);
	float glow = edge * shimmer + 0.1 * inside;

	ALBEDO = mix(color.rgb, vec3(0.8, 0.95, 1.0), flash * 0.7);
	ALPHA = clamp(glow * (0.3 + 0.7 * strength) + flash * 0.35 * inside, 0.0, 1.0);
}
