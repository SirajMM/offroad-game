#ifndef TRIAL_TRUCK_INCLUDED
#define TRIAL_TRUCK_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
#include "../../Day/Shaders/TrialLamps.hlsl"
#include "TrialCab.hlsl"
#include "TrialMirror.hlsl"

struct Attributes
{
    float3 positionOS : POSITION;
    float3 normalOS : NORMAL;
    half4 color : COLOR;          // colour as a square root, smoothness
    float2 metres : TEXCOORD0;    // place on the surface
    float2 atlas : TEXCOORD1;     // place in the baked picture
    half4 stuff : TEXCOORD2;      // metal, layer of the fine structure, kind of coat, glow
    half4 shade : TEXCOORD3;      // open to the sky, worn, dirty: for parts that are not in the picture
};

struct Varyings
{
    float4 positionCS : SV_POSITION;
    float3 positionWS : TEXCOORD0;
    centroid half3 normalWS : TEXCOORD1;
    float4 uv : TEXCOORD2;
    float3 positionOS : TEXCOORD3;
    centroid half3 normalOS : TEXCOORD4;
    centroid half4 color : TEXCOORD5;
    nointerpolation half4 stuff : TEXCOORD6;
    centroid half4 shade : TEXCOORD7;      // fog in the last
};

CBUFFER_START(UnityPerMaterial)
half4 _Paint, _MudTint, _DustTint;
half _Dirt, _Wheel, _Glow, _Age;
float _MudLine, _Caked, _DirtLow, _DirtRange;
CBUFFER_END

Varyings Vert(Attributes i)
{
    Varyings o = (Varyings)0;
    o.positionWS = TransformObjectToWorld(i.positionOS);
    o.positionCS = TransformWorldToHClip(o.positionWS);
    o.normalWS = TransformObjectToWorldNormal(i.normalOS);
    o.positionOS = i.positionOS;
    o.normalOS = i.normalOS;
    o.uv = float4(i.metres, i.atlas);
    o.color = half4(i.color.rgb * i.color.rgb, i.color.a);
    o.stuff = i.stuff;
    o.shade = half4(i.shade.rgb, ComputeFogFactor(o.positionCS.z));
    return o;
}

// Turns a slope on the surface into the world, from how the surface runs over the screen.
half3 Bumped(half3 normal, float3 position, float2 uv, half2 slope)
{
    float3 px = ddx(position), py = ddy(position);
    float2 ux = ddx(uv), uy = ddy(uv);
    float3 a = cross(py, normal), b = cross(normal, px), t = a * ux.x + b * uy.x, s = a * ux.y + b * uy.y;
    float least = rsqrt(max(max(dot(t, t), dot(s, s)), 1e-20));
    return normalize(normal + (half3)(t * (least * slope.x) + s * (least * slope.y)));
}

// The same for something that lies on the surface, by how high it stands, m: its edge catches the light and throws a small shade.
half3 Raised(half3 normal, float3 position, float high)
{
    float3 px = ddx(position), py = ddy(position), a = cross(py, normal), b = cross(normal, px);
    float area = dot(px, a);
    float3 slope = (a * ddx(high) + b * ddy(high)) * (area < 0 ? -1 : 1) / max(abs(area), 1e-12);
    slope *= min(1, 1.6 * rsqrt(max(dot(slope, slope), 1e-6))); // never steeper than about 60 degrees, or single points glitter
    slope *= clamp(1.25 - 110 * sqrt(max(dot(px, px), dot(py, py))), 0.15, 1); // from further off, where a point of the picture is as large as a clot, it would only flicker
    return normalize(normal - (half3)slope);
}

// Where the wheels throw what they pick up: on the panels behind and above each of them. 0 to 1.
half Thrown(float3 p)
{
    half3 behind = 1 - saturate(abs(p.zzz - float3(2.25, -1.75, -3.05)) * half3(0.95, 1.1, 1.1));
    return max(behind.x, max(behind.y, behind.z)) * saturate(1.25 - max(0, p.y - 0.1) * 0.95);
}

// around: soft light that falls on it, before occlusion
half4 Shaded(Varyings i, half3 albedo, half3 normal, half smoothness, half metallic, half3 around, half occlusion, half3 emission, half alpha)
{
    InputData input = (InputData)0;
    input.positionWS = i.positionWS;
    input.positionCS = i.positionCS;
    input.normalWS = normal;
    input.viewDirectionWS = GetWorldSpaceNormalizeViewDir(i.positionWS);
    input.shadowCoord = TransformWorldToShadowCoord(i.positionWS);
    input.fogCoord = i.shade.w;
    input.bakedGI = around;
    input.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS);
    input.shadowMask = half4(1, 1, 1, 1);

    SurfaceData surface = (SurfaceData)0;
    surface.albedo = albedo;
    surface.smoothness = smoothness;
    surface.metallic = metallic;
    surface.occlusion = occlusion;
    surface.normalTS = half3(0, 0, 1);
    surface.alpha = alpha;
    half4 color = UniversalFragmentPBR(input, surface);
    // The sun in a rivet or a door handle is a single point of up to 700, and the glow made a white ball of it. White paint in the sun has 3.
    color.rgb = min(color.rgb, 8) + emission;
    color.rgb += albedo * (1 - metallic) * LampLight(i.positionWS, normal);
    return color;
}
#endif
