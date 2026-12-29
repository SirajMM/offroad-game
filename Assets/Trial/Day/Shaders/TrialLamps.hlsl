#ifndef TRIAL_LAMPS_INCLUDED
#define TRIAL_LAMPS_INCLUDED
// Trial: the two headlights of the truck, worked out in each shader instead of as lights of Unity: the same on grass, trees and ground that are drawn by the thousand, and without another variant of
// any shader. No shadows. With the lamps off (_LampWay.w = 0) nothing is worked out.
float4 _LampAt[2];  // where they are
float4 _LampWay;    // where they look, w: how strong
float4 _LampRight;  // to the right of that, level
float4 _LampColour;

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
            half wide = exp(-off.x * off.x * 3.2), under = smoothstep(0.012, -0.030, off.y) * exp(-max(0, -off.y) * 4.5);
            half full = exp(-dot(off * float2(1, 1.6), off * float2(1, 1.6)) * 26); // full beam: narrow and far
            half beam = (wide * under + full * 0.75 + wide * exp(-off.y * off.y * 9) * 0.05) * step(0.02, ahead);
            // Rough things send some light back even where the lamp only brushes them.
            sum += beam * (saturate(-dot(n, way)) * 0.85 + 0.15) / (far2 + 6);
        }
    }
    return sum * _LampColour.rgb * _LampWay.w;
}
#endif
