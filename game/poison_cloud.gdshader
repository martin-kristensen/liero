shader_type spatial;
render_mode unshaded, depth_test_disabled, shadows_disabled;

// Green smoke that drifts around inside the cells where there is poison.

uniform vec4 thin_color : source_color = vec4(0.45, 0.85, 0.2, 1.0);
uniform vec4 thick_color : source_color = vec4(0.12, 0.42, 0.08, 1.0);

// One pixel for each cell, white where there is poison.
uniform sampler2D cells : filter_linear, repeat_disable;

// Goes to 0 as the cloud fades away.
uniform float strength = 1.0;

float random(vec2 place) {
	return fract(sin(dot(place, vec2(12.9898, 78.233))) * 43758.5453);
}

float noise(vec2 place) {
	vec2 corner = floor(place);
	vec2 part = smoothstep(0.0, 1.0, fract(place));
	float top = mix(random(corner), random(corner + vec2(1.0, 0.0)), part.x);
	float bottom = mix(random(corner + vec2(0.0, 1.0)), random(corner + vec2(1.0, 1.0)), part.x);
	return mix(top, bottom, part.y);
}

void fragment() {
	vec2 drift = vec2(TIME * 0.25, TIME * 0.4);
	float smoke = 0.6 * noise(UV * 7.0 + drift) + 0.4 * noise(UV * 15.0 - drift * 1.6);
	ALBEDO = mix(thin_color.rgb, thick_color.rgb, smoothstep(0.3, 0.75, smoke));
	ALPHA = texture(cells, UV).r * strength * (0.05 + 0.13 * smoke);
}
