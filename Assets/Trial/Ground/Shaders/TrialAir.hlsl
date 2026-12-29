#ifndef TRIAL_AIR_INCLUDED
#define TRIAL_AIR_INCLUDED
// Trial: haze that is thicker in valleys and further away, in the colour the sky has just above the horizon in that direction.
// Switched off (w = 0) it is the plain fog of today.
float4 _TrialAir;    // share of light lost per metre at the height y, that height, 1 / metres over which it thins out, on
float4 _TrialHaze;   // colour of the sky near the horizon, all round
float4 _TrialHazeX, _TrialHazeZ; // how it changes towards x and z
float4 _TrialSunHaze;  // colour of the glow round the sun
float4 _TrialSunWay;   // towards the sun

// rgb: light that the air adds; a: share of what lies behind it that gets through.
half4 AirAt(float3 positionWS)
{
    float3 ray = positionWS - _WorldSpaceCameraPos;
    float far = max(length(ray), 0.01);
    float start = _TrialAir.x * exp(-(_WorldSpaceCameraPos.y - _TrialAir.y) * _TrialAir.z), rise = ray.y * _TrialAir.z;
    float mean = abs(rise) > 0.001 ? (1 - exp(-rise)) / rise : 1;
    half through = exp(-max(0, start * mean) * max(0, far - 18)); // the first metres stay clear
    float3 way = ray / far;
    half3 haze = max(0, _TrialHaze.rgb + _TrialHazeX.rgb * way.x + _TrialHazeZ.rgb * way.z);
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
