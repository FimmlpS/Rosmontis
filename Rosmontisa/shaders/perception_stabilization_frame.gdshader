shader_type canvas_item;

uniform float alpha_scale = 0.96;
uniform float intro_time = 99.0;
uniform float intro_length = 0.45;

float sd_round_box(vec2 p, vec2 b, float r) {
	vec2 q = abs(p) - b + vec2(r);
	return length(max(q, vec2(0.0))) + min(max(q.x, q.y), 0.0) - r;
}

void fragment() {
	vec2 p = (UV - vec2(0.5)) * vec2(380.0, 500.0);

	// One-shot CRT power-on convergence, triggered when this frame is first attached.
	float k = 0.0;
	float flicker = 1.0;
	if (intro_time < intro_length) {
		k = clamp(1.0 - intro_time / intro_length, 0.0, 1.0);
		float squeeze = mix(0.92, 1.0, 1.0 - k * k * k);
		p.y /= squeeze;
		float f = 0.5 + 0.5 * sin(intro_time * 110.0);
		flicker = 1.0 - 0.12 * k * f;
	}

	float d = sd_round_box(p, vec2(158.0, 220.0), 16.0);

	// Integer angular frequencies keep the waves continuous around the perimeter seam.
	vec2 ep = vec2(p.x / 158.0, p.y / 220.0);
	float theta = atan(ep.y, ep.x);

	float amp1 = 0.55 + 0.45 * sin(theta * 2.0 - TIME * 0.55 + 0.4);
	float amp2 = 0.55 + 0.45 * sin(theta * 3.0 + TIME * 0.45 + 2.1);
	float amp3 = 0.55 + 0.45 * sin(theta * 2.0 + TIME * 0.50 + 4.0);

	float w1 = amp1 * (1.5 * sin(theta * 8.0 - TIME * 1.25) + 0.6 * cos(theta * 5.0 + TIME * 0.70));
	float w2 = amp2 * (1.3 * sin(theta * 11.0 + TIME * 1.05 + 1.4) + 0.7 * cos(theta * 4.0 - TIME * 0.85 + 0.5));
	float w3 = amp3 * (1.6 * sin(theta * 7.0 - TIME * 0.90 + 2.6) + 0.5 * sin(theta * 13.0 + TIME * 1.20 + 0.8));

	float e1 = abs(d - w1);
	float e2 = abs(d - 3.4 - w2);
	float e3 = abs(d - 6.8 - w3);

	float l1 = 1.0 - smoothstep(0.15, 0.85, e1);
	float l2 = 1.0 - smoothstep(0.15, 0.85, e2);
	float l3 = 1.0 - smoothstep(0.15, 0.85, e3);

	float g1 = exp(-e1 * 0.75) * 0.18;
	float g2 = exp(-e2 * 0.75) * 0.15;
	float g3 = exp(-e3 * 0.75) * 0.12;

	float wave = 0.5 + 0.5 * sin(theta * 2.0 + p.x * 0.01 + TIME * 0.6);
	vec3 c1 = mix(vec3(0.62, 0.84, 1.0), vec3(0.72, 0.99, 1.0), wave);
	vec3 c2 = mix(vec3(0.68, 0.97, 1.0), vec3(0.85, 0.90, 1.0), wave);
	vec3 c3 = vec3(0.90, 0.96, 1.0);

	float scan = 0.84 + 0.16 * sin((p.y - TIME * 12.0) * 0.55);
	float core1 = l1 * 0.56 * scan + g1;
	float core2 = l2 * 0.50 * scan + g2;
	float core3 = l3 * 0.44 * scan + g3;
	float wsum = core1 + core2 + core3;
	vec3 col = (c1 * core1 + c2 * core2 + c3 * core3) / max(wsum, 0.0001);
	float alpha = wsum;

	if (intro_time < intro_length && k > 0.01) {
		float ly = p.y / 2.4;
		float line = exp(-ly * ly);
		float span = 1.0 - smoothstep(140.0, 165.0, abs(p.x));
		alpha += line * span * 0.24 * k * k;
		col = mix(col, vec3(0.92, 0.98, 1.0), 0.45 * k);
	}

	COLOR = vec4(col, clamp(alpha, 0.0, 0.85) * flicker * alpha_scale);
}
