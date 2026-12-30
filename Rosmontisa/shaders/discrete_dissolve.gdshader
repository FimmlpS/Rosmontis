shader_type canvas_item;

uniform sampler2D dissolveGradient1 : repeat_enable;
uniform sampler2D dissolveGradient2 : repeat_enable;
uniform sampler2D silhouette_mask : filter_linear, repeat_disable;
uniform float dissolve_amount : hint_range(0.0, 2.0) = 0.0;
uniform float band_uv = 0.0;
uniform vec2 mask_origin = vec2(0.0);
uniform vec2 mask_inv_size = vec2(1.0);
uniform vec2 body_origin = vec2(0.0);

varying vec4 modulate_color;
varying vec2 world_pos;

void vertex() {
	modulate_color = COLOR;
	world_pos = (MODEL_MATRIX * vec4(VERTEX.xy, 0.0, 1.0)).xy;
}

float hash21(vec2 p) {
	p = fract(p * vec2(123.34, 456.21));
	p += dot(p, p + 45.32);
	return fract(p.x * p.y);
}

float sample_mask(vec2 uv) {
	float inside = step(0.0, uv.x) * step(uv.x, 1.0) * step(0.0, uv.y) * step(uv.y, 1.0);
	return texture(silhouette_mask, clamp(uv, 0.0, 1.0)).a * inside;
}

float sample_noise(vec2 p) {
	vec2 uv = p / 760.0 + vec2(-TIME * 0.045, TIME * 0.018);
	float n1 = texture(dissolveGradient1, uv).r;
	float n2 = texture(dissolveGradient2, uv * 0.55 + vec2(TIME * 0.025, -TIME * 0.01)).r;
	return mix(n1, n2, 0.5);
}

float triangle_cell(vec2 p, float cell) {
	vec2 g = p / cell;
	vec2 id = floor(g);
	vec2 f = fract(g);
	vec2 tri = (f.x + f.y < 1.0) ? id : id + vec2(17.0, 31.0);
	return hash21(tri);
}

void fragment() {
	vec4 texCol = texture(TEXTURE, UV);
	vec3 outRgb = texCol.rgb;
	float outAlpha = 1.0;
	float amount = clamp(dissolve_amount, 0.0, 2.0);
	if (amount > 0.001 && band_uv > 0.00001) {
		vec2 mask_uv = (world_pos - mask_origin) * mask_inv_size;
		vec2 p = world_pos - body_origin;
		float n = sample_noise(p);
		float strength = clamp(amount * 0.75, 0.0, 1.0);
		float radius = band_uv * (0.65 + 0.7 * n);

		float outside = 0.0;
		for (int i = 0; i < 8; i++) {
			float a = float(i) * TAU / 8.0 + n * 0.8;
			vec2 dir = vec2(cos(a), sin(a));
			outside += 1.0 - step(0.35, sample_mask(mask_uv + dir * radius));
		}
		outside /= 8.0;

		float edge = smoothstep(0.05, 0.5, outside);
		float pulse = 0.5 + 0.5 * sin(TIME * 1.6 + n * TAU + p.x * 0.012 + p.y * 0.009);
		float field = edge * (0.72 + 0.28 * strength)
			+ (n - 0.5) * (0.4 * strength)
			+ (pulse - 0.5) * 0.16 * strength;
		float cut = 0.96 - 0.34 * strength;

		float keep = 1.0 - step(cut, field);
		float glass = smoothstep(cut - 0.36, cut, field) * keep;

		float facet = triangle_cell(p + vec2(TIME * 3.0, -TIME * 1.5), 22.0);
		float facet2 = triangle_cell(p + vec2(-TIME * 1.6, TIME * 0.8) + vec2(37.0), 15.0);
		float facets = mix(facet, facet2, 0.4);
		float glassAlpha = glass * (0.72 + 0.28 * facets) * (0.86 + 0.14 * sin(TIME * 2.2 + facets * TAU));

		vec3 pale = mix(texCol.rgb, vec3(0.88, 0.84, 1.0), 0.55);
		pale = mix(vec3(dot(pale, vec3(0.299, 0.587, 0.114))), pale, 0.65) * 1.12;
		outRgb = mix(texCol.rgb, pale, glassAlpha);
		outAlpha = keep * (1.0 - 0.6 * glassAlpha);
	}
	COLOR = vec4(outRgb * modulate_color.rgb, texCol.a * outAlpha * modulate_color.a);
}
