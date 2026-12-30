#ifndef TRIAL_LAMPS_INCLUDED
#define TRIAL_LAMPS_INCLUDED
float _TrialRain; // how hard it rains, 0 to 1
// Trial: the two headlights of the truck, worked out in each shader instead of as lights of Unity: the same on grass, trees and ground that are drawn by the thousand, and without another variant of
// any shader. No shadows. With the lamps off (_LampWay.w = 0) nothing is worked out.
float4 _LampAt[2];  // where they are
float4 _LampWay;    // where they look, w: how strong
float4 _LampRight;  // to the right of that, level
float4 _LampColour;
float4 _DialAt;     // middle of the panel with the dials, w: how strongly it is lit from behind

// Bulbs behind the dials: light comes through what is printed on them and through the needles, not through the black between.
half3 DialLight(float3 p, half3 n, half3 albedo, half3 printed, half metal)
{
    UNITY_BRANCH
    if (_DialAt.w <= 0) return 0;
    float3 d = _DialAt.xyz - p;
    float far2 = dot(d, d);
    // Switches and what is printed beside them have small lamps of their own, further from the dials.
    half through = smoothstep(0.12, 0.45, max(printed.r, printed.g)) * max(saturate(3 - far2 * 32), 0.10 * saturate(1.2 - far2)) * saturate(1 - metal * 2); // not the rings of chrome
    // What falls out of the panel onto the wheel, the knees and the dash: enough to see where the hand goes.
    half falls = 0.055 / (0.05 + far2) * saturate(1.6 - far2) * (0.25 + 0.75 * saturate(dot(n, (half3)(d * rsqrt(far2 + 1e-4)))));
    return half3(1.0, 0.80, 0.50) * ((printed * through + (albedo + 0.02) * falls * 1.3) * _DialAt.w);
}

half3 LampLight(float3 p, half3 n)
{
    half3 sum = 0;
    UNITY_BRANCH
    if (_LampWay.w > 0)
    {
        float3 up = cross(_LampWay.xyz, _LampRight.xyz);
        [unroll]
        for (int i = 0; i < 2; i++)
        {
            float3 ray = p - _LampAt[i].xyz;
            float far2 = max(dot(ray, ray), 0.25), ahead = dot(ray, _LampWay.xyz);
            float3 way = ray * rsqrt(far2);
            float2 off = float2(dot(way, _LampRight.xyz), dot(way, up)) / max(dot(way, _LampWay.xyz), 0.05);
            // Dipped beam: wide, cut off just below level, brightest right under the edge. Above it only what the glass scatters.
            half wide = exp(-off.x * off.x * 3.2), under = smoothstep(0.012, -0.030, off.y) * exp(-max(0, -off.y) * 10);
            half full = exp(-dot(off * float2(1, 1.6), off * float2(1, 1.6)) * 26); // full beam: narrow and far
            half beam = (wide * under + full * 0.75 + wide * exp(-off.y * off.y * 9) * 0.05) * step(0.02, ahead);
            // Rough things send some light back even where the lamp only brushes them.
            sum += beam * (saturate(-dot(n, way)) * 0.85 + 0.15) / (far2 + 6);
        }
    }
    return sum * _LampColour.rgb * _LampWay.w;
}
#endif
