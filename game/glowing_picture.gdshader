shader_type spatial;
render_mode unshaded, depth_test_disabled, shadows_disabled;

// Shows a picture with a soft glow around its shape, so dark weapons can be seen in dark caves.

uniform sampler2D picture : source_color, filter_linear, repeat_disable;
uniform vec4 glow_color : source_color = vec4(1.0, 0.9, 0.55, 1.0);

// How far the glow reaches, in pixels of the picture.
uniform float reach = 20.0;

// The mesh is larger than the picture, so there is room for the glow around it.
uniform vec2 room = vec2(1.2, 1.5);

const int RINGS = 5;
const int DIRECTIONS = 16;

vec4 pixel_at(vec2 place) {
	bool is_inside = all(greaterThanEqual(place, vec2(0.0))) && all(lessThanEqual(place, vec2(1.0)));
	return is_inside ? textureLod(picture, place, 0.0) : vec4(0.0);
}

void fragment() {
	vec2 place = (UV - 0.5) * room + 0.5;
	vec2 pixel = 1.0 / vec2(textureSize(picture, 0));
	float glow = 0.0;
	for (int ring = 1; ring <= RINGS; ring++) {
		float distance_share = float(ring) / float(RINGS);
		float strength = 1.0 - 0.85 * distance_share;
		for (int i = 0; i < DIRECTIONS; i++) {
			float angle = TAU * float(i) / float(DIRECTIONS);
			vec2 offset = vec2(cos(angle), sin(angle)) * reach * distance_share * pixel;
			glow = max(glow, pixel_at(place + offset).a * strength);
		}
	}

	vec4 weapon = pixel_at(place);
	ALBEDO = mix(glow_color.rgb, weapon.rgb, weapon.a);
	ALPHA = max(weapon.a, glow * glow_color.a);
}
