// The pitch of Loose Ball: where it is muddy, where water stands, and where there are white lines. The ground and the grass on it both ask here.
// The numbers of the pitch are Rules.Wide and Rules.Deep.
#ifndef GIANTS_PITCH
#define GIANTS_PITCH
static const float2 Half = float2(42.0, 23.5);

/// How much of the grass is gone, 0 to 1: most of it in the middle, and in front of the goals.
float Mud(float2 p)
{
    float worn = 0.16 * exp(-dot(p, p) * 0.004) + 0.17 * exp(-dot((float2(abs(p.x), p.y) - float2(38, 0)) * float2(1.2, 0.8), (float2(abs(p.x), p.y) - float2(38, 0)) * float2(1.2, 0.8)) * 0.012);
    float inside = smoothstep(3.0, -4.0, max(abs(p.x) - Half.x, abs(p.y) - Half.y));
    return smoothstep(0.60, 0.70, Clouds(p * 0.105 + 11.3) + worn - 0.10 * (1.0 - inside) + 0.05 * (Noise(p * 1.9) - 0.5));
}
/// Water in the deepest of it.
float Puddle(float2 p) { return smoothstep(0.735, 0.76, Clouds(p * 0.105 + 11.3) + 0.13 * exp(-dot(p, p) * 0.004) + 0.02 * (Noise(p * 1.3 + 4.0) - 0.5)); }

float Rim(float2 p, float2 h) { float2 q = abs(p) - h; return abs(length(max(q, 0.0)) + min(max(q.x, q.y), 0.0)); }
/// White paint, worn off here and there.
float Paint(float2 p, float soft)
{
    float2 q = float2(abs(p.x), p.y);
    float d = Rim(p, Half), in_ = max(q.x - Half.x, abs(q.y) - Half.y);
    d = min(d, max(q.x, in_)); d = min(d, abs(length(p) - 8.0)); d = min(d, length(p) - 0.45);
    d = min(d, Rim(q - float2(Half.x - 6.0, 0.0), float2(6.0, 16.0))); d = min(d, Rim(q - float2(Half.x - 2.5, 0.0), float2(2.5, 12.6)));
    d = min(d, max(abs(length(q - float2(Half.x - 9.0, 0.0)) - 6.5), q.x - Half.x + 12.0));
    return smoothstep(0.30 + soft, 0.30 - soft, d) * (0.55 + 0.45 * smoothstep(0.25, 0.60, Noise(p * 1.7 + 5.0))) * (1.0 - 0.75 * Mud(p));
}
#endif
