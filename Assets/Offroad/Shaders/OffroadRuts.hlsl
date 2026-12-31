#ifndef OFFROAD_RUTS_INCLUDED
#define OFFROAD_RUTS_INCLUDED

// The ruts around the truck, written by RutPicture: depth in m, 5 cm a cell, laid out in world space and wrapped round every 51.2 m.
TEXTURE2D(_RutDepth); SAMPLER(sampler_RutDepth);
float4 _RutPlace; // middle (x, z), how far they are shown, on

float RutDepth(float2 xz) { return SAMPLE_TEXTURE2D_LOD(_RutDepth, sampler_RutDepth, (xz * 20 + 0.5) / 1024, 0).r; }

// How much of a rut is shown here, 0 to 1: nothing without the trial of ruts, and nothing far from the truck.
half RutShown(float2 xz) { return _RutPlace.w * saturate((_RutPlace.z - length(xz - _RutPlace.xy)) * 0.25); }

// How deep the ground is pressed here, m, and how it slopes there. Moves p to where the eye meets the bottom.
// crumble: -0.5 to 0.5, breaks up the edge.
half Rut(inout float3 p, half2 crumble, out half2 slope)
{
    slope = 0;
    half shown = RutShown(p.xz);
    UNITY_BRANCH
    if (shown <= 0) return 0;
    float2 whole = p.xz;
    p.xz += crumble * 0.06;
    float3 view = GetWorldSpaceNormalizeViewDir(p);
    float2 along = view.xz / max(view.y, 0.25);
    float first = RutDepth(p.xz), depth = RutDepth(p.xz - along * first * 0.5);
    float2 at = p.xz - along * depth * 0.5;
    const float c = 0.05;
    slope = half2(RutDepth(at + float2(c, 0)) - RutDepth(at - float2(c, 0)), RutDepth(at + float2(0, c)) - RutDepth(at - float2(0, c))) / (2 * c) * shown;
    p.xz = lerp(whole, at - crumble * 0.06, shown);
    return RutDepth(at) * shown;
}
#endif
