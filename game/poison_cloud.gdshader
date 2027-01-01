shader_type spatial;
render_mode unshaded, depth_test_disabled, shadows_disabled;

// Green smoke made of round puffs that drift around, with a soft edge where the poison ends.

uniform vec4 thin_color : source_color = vec4(0.55, 0.9, 0.28, 1.0);
uniform vec4 thick_color : source_color = vec4(0.1, 0.36, 0.07, 1.0);

// One pixel for each cell: 1 where there is poison, and less and less around the edge.
uniform sampler2D cells : filter_linear, repeat_disable;

// How many cells wide and high it is.
uniform float size = 83.0;

// Makes each cloud look different.
uniform float variant = 0.0;

// Goes from 0 to 1 as the cloud puffs up.
uniform float grown = 1.0;

// Goes to 0 as the cloud fades away.
uniform float strength = 1.0;

vec2 random(vec2 place) {
	return fract(sin(vec2(dot(place, vec2(12.9898, 78.233)), dot(place, vec2(39.346, 11.135)))) * 43758.5453);
}

float noise(vec2 place) {
	vec2 corner = floor(place);
	vec2 part = smoothstep(0.0, 1.0, fract(place));
	float top = mix(random(corner).x, random(corner + vec2(1.0, 0.0)).x, part.x);
	float bottom = mix(random(corner + vec2(0.0, 1.0)).x, random(corner + vec2(1.0, 1.0)).x, part.x);
	return mix(top, bottom, part.y);
}

// Round puffs, like cotton: 1 in the middle of a puff and 0 far from all of them. Each one slowly moves around.
float puffs(vec2 place) {
	vec2 corner = floor(place);
	float nearest = 1.0;
	for (int y = -1; y <= 1; y++) {
		for (int x = -1; x <= 1; x++) {
			vec2 square = corner + vec2(float(x), float(y));
			vec2 middle = square + 0.5 + 0.4 * sin(TIME * 0.7 + 6.28 * random(square));
			nearest = min(nearest, distance(place, middle));
		}
	}
	return 1.0 - nearest * nearest;
}

void fragment() {
	vec2 place = UV * size + variant * 17.0;
	vec2 drift = vec2(TIME * 0.5, TIME * 0.9);

	// Bends everything a little, so that nothing is a perfect circle.
	vec2 bend = vec2(noise(place / 6.0 + drift * 0.4), noise(place / 6.0 - drift * 0.4 + 50.0)) - 0.5;
	float large = puffs((place + bend * 5.0 + drift) / 13.0);
	float small = puffs((place + bend * 4.0 - drift) / 6.0);
	float smoke = 0.6 * large + 0.4 * small;

	// The middle fills up first.
	float from_middle = length(UV - 0.5) * 2.0;
	float reached = 1.0 - smoothstep(grown * 1.3 - 0.3, grown * 1.3, from_middle);

	float amount = min(texture(cells, UV + bend * 3.0 / size).r * 1.25, 1.0);

	// Never quite nothing where there is poison, so nobody gets hurt by air that looks clean.
	float body = amount * max(smoothstep(0.0, 0.95, amount + 0.45 * (smoke - 0.65)), 0.35);

	// While it fades, first the thin parts go and then the puffs. A thin haze stays to the end, since it still hurts.
	float wisps = smoothstep(0.9 - strength, 1.3 - strength, smoke);
	float left = strength * mix(0.4, 1.0, wisps);

	ALBEDO = mix(thick_color.rgb, thin_color.rgb, smoothstep(0.35, 0.95, smoke));
	ALPHA = body * reached * left * mix(0.09, 0.2, smoke);
}
