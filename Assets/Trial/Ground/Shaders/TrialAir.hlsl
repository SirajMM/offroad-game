#ifndef TRIAL_AIR_INCLUDED
#define TRIAL_AIR_INCLUDED
#include "../../Day/Shaders/TrialLamps.hlsl"
// Trial: haze that is thicker in valleys and further away, in the colour the sky has just above the horizon in that direction.
// Switched off (w = 0) it is the plain fog of today.
float4 _TrialAir;    // share of light lost per metre at the height y, that height, 1 / metres over which it thins out, on
float4 _TrialHaze;   // colour of the sky near the horizon, all round
float4 _TrialHazeX, _TrialHazeZ; // how it changes towards x and z
float4 _TrialDayHaze;  // what is left of that colour at another time of the day, w: 1 when it is not day
float4 _TrialSunHaze;  // colour of the glow round the sun
float4 _TrialSunWay;   // towards the sun
float _TrialRainMist; // light lost per metre between the drops
float4 _TrialMist;     // damp air between trees: share of light lost per metre at the height y, that height, 1 / metres over which it thins out

// rgb: light that the air adds; a: share of what lies behind it that gets through.
half4 AirAt(float3 positionWS)
{
    float3 ray = positionWS - _WorldSpaceCameraPos;
    float far = max(length(ray), 0.01);
    float start = _TrialAir.x * exp(-(_WorldSpaceCameraPos.y - _TrialAir.y) * _TrialAir.z), rise = ray.y * _TrialAir.z;
    float mean = abs(rise) > 0.001 ? (1 - exp(-rise)) / rise : 1;
    float lost = max(0, start * mean);
    if (_TrialMist.x > 0)
    {
        // Below its height it is even, so that it does not get thick in holes.
        float over = max(0, _WorldSpaceCameraPos.y - _TrialMist.y) * _TrialMist.z, up = max(ray.y, 0) * _TrialMist.z;
        lost += _TrialMist.x * exp(-over) * (up > 0.001 ? (1 - exp(-up)) / up : 1);
    }
    lost += _TrialRainMist;
    half through = exp(-lost * max(0, far - 18)); // the first metres stay clear
    float3 way = ray / far;
    half3 haze = max(0, _TrialHaze.rgb + _TrialHazeX.rgb * way.x + _TrialHazeZ.rgb * way.z);
    haze = _TrialDayHaze.w > 1.5 ? _TrialDayHaze.rgb : haze * lerp(1, _TrialDayHaze.rgb, _TrialDayHaze.w);
    half towards = saturate(dot(way, _TrialSunWay.xyz));
    towards *= towards;
    haze += _TrialSunHaze.rgb * (towards * towards);
    return half4(haze * (1 - through), through);
}

half4 AirOrFog(float3 positionWS, float clipZ)
{
    if (_TrialAir.w > 0.5) return AirAt(positionWS);
    half clear = 1;
    #if defined(FOG_LINEAR) || defined(FOG_EXP) || defined(FOG_EXP2)
    clear = ComputeFogIntensity(ComputeFogFactor(clipZ));
    #endif
    return half4(unity_FogColor.rgb * (1 - clear), clear);
}
#endif
