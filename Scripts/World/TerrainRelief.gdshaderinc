// Apply the packed height as shading relief without displacing the terrain.
vec3 terrain_relief(vec3 normal, vec3 view_position, float height, float depth) {
	vec3 dx = dFdx(view_position);
	vec3 dy = dFdy(view_position);
	vec3 tangent_x = cross(dy, normal);
	vec3 tangent_y = cross(normal, dx);
	float area = dot(dx, tangent_x);
	vec3 slope = (tangent_x * dFdx(height) + tangent_y * dFdy(height)) * sign(area) / max(abs(area), 0.000001);
	return normalize(normal - clamp(slope, vec3(-6.0), vec3(6.0)) * depth);
}
