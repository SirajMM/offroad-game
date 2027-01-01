#ifndef TRIAL_MIRROR_INCLUDED
#define TRIAL_MIRROR_INCLUDED
// What the glass of the mirrors shows (MirrorView.cs): sky, and below it the outline of land and trees behind the truck. Ways 5 to 54 degrees from straight back, eight on each side.
float4 _MirrorLand[16]; // slope up to the edge of the land, to the mean height of the trees, share of road (below 0: snow), how far that edge is, m
float4 _MirrorBack;     // straight back, z: on
TEXTURE2D(_TrialBroad); SAMPLER(sampler_TrialBroad);

half3 MirrorSees(float3 p, float3 way)
{
    float level = max(length(way.xz), 0.01), up = way.y / level;
    float2 flat = way.xz / level;
    float aside = flat.y * _MirrorBack.x - flat.x * _MirrorBack.y; // to the right of the truck
    float at = clamp((degrees(atan2(abs(aside), dot(flat, _MirrorBack.xy))) - 5) / 7, 0, 6.999);
    int one = (int)at + (aside > 0 ? 8 : 0);
    float4 land = lerp(_MirrorLand[one], _MirrorLand[one + 1], frac(at));
    // How far away the ground is at that slope, as if it rose evenly to its edge; so it runs past while the truck drives.
    float far = clamp(2.6 / max(land.x - up, 0.02), 1.5, max(land.w, 6));
    bool above = up > land.x; // trees have patches of their own, or those of the ground would run up them as stripes
    float turn = atan2(flat.x, flat.y);
    half4 patches = SAMPLE_TEXTURE2D_LOD(_TrialBroad, sampler_TrialBroad, above ? float2(turn * 2.2, up * 1.6) : (p.xz + flat * far) / 2.6, above ? 1 : saturate(far * 0.06) * 4);
    half3 light = SampleSH(half3(0, 1, 0)) + _MainLightColor.rgb * (_MainLightPosition.y * 0.6);
    half3 ground = land.z < 0 ? half3(0.62, 0.66, 0.72) : lerp(half3(0.062, 0.068, 0.030), half3(0.085, 0.063, 0.043), saturate(land.z + patches.g - 0.5));
    ground *= light * (0.68 + 0.75 * patches.b);
    half3 haze = unity_FogColor.rgb;
    ground = lerp(ground, haze, saturate(1 - exp(-0.004 * far)));
    // One calm line, with small tops of different height, about 0.9 and 0.4 degrees wide. Not higher than what is there: without trees the line is that of the land.
    float2 tooth = turn * float2(61, 149);
    half2 high = frac(sin(floor(tooth) * float2(12.99, 78.23)) * 437.5);
    half jag = dot((1 - abs(frac(tooth) * 2 - 1)) * high, half2(0.020, 0.008)) * saturate((land.y - land.x) * 8);
    half3 trees = lerp(half3(0.022, 0.030, 0.013) * light * (0.5 + patches.a), haze, 0.12);
    half3 sees = lerp(trees, GlossyEnvironmentReflection(way, 0.05, 1), smoothstep(-0.0035, 0.0035, up - land.y - jag));
    return lerp(ground, sees, smoothstep(-0.02, 0.02, up - land.x));
}
#endif
