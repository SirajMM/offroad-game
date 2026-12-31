#ifndef TRIAL_CAB_INCLUDED
#define TRIAL_CAB_INCLUDED
// The light inside the cab, set by CabLight.cs: four panes that a point sees as large as they are from there, a patch of sun that lights what is round it, and what goes from wall to wall.
float4 _CabX, _CabY, _CabZ;                         // the world in the frame of the truck; all zero: nobody is near
float4 _CabSky, _CabSides, _CabGround;              // what is seen through a pane: up, level, down
float4 _CabRoom;                                    // w: 1 under a closed sky, 0 where the sun gives most of the light
float4 _CabRoomSun, _CabSpot, _CabSpotLight;
float4 _CabOutside[2];                              // before the panes that the sun shines on

// 1 inside: faces of the walls that look inwards, and all that stands between them.
half InCab(float3 q, half3 n)
{
    float3 box = abs(q - float3(0, 1.45, 1.20));
    if (box.x > 1.16 || box.y > 0.91 || box.z > 0.78 || dot(_CabX.xyz, _CabX.xyz) == 0) return 0;
    if (dot(float3(0, 1.45, 1.15) - q, n) > 0.08) return 1;
    // The screen leans back; what is outside of it is not inside, nor is the roof.
    return q.y > 0.62 && q.y < 2.23 && abs(q.x) < 1.03 && q.z > 0.468 && q.z < 1.895 - max(0, q.y - 1.54) * 0.33 ? 1 : 0;
}

/// open: what the bake found, lifted as in Bake.Lifted. shows: how much of the sky a glossy place mirrors.
half3 CabLight(float3 q, half3 n, half3 view, half open, out half shows)
{
    // Screen, left, right, back. All four at once.
    float4 dx = float4(0, -1.08, 1.08, 0) - q.x, dy = float4(1.875, 1.79, 1.79, 1.95) - q.y, dz = float4(1.83, 1.20, 1.20, 0.45) - q.z, r2 = dx * dx + dy * dy + dz * dz + 1e-4, one = rsqrt(r2);
    // A large pane reaches round an edge: a face turned from its middle still sees a part of it.
    float4 meets = saturate((dx * n.x + dy * n.y + dz * n.z) * one * 0.82 + 0.18);
    float4 leaves = saturate((dx * float4(0, -1, 1, 0) + dy * float4(0.305, 0, 0, 0) + dz * float4(0.952, 0, 0, -1)) * one * 0.9 + 0.1);
    static const float4 area = float4(1.16, 0.56, 0.56, 0.36);
    float4 seen = area * meets * leaves / (PI * r2 + area);
    // What lies behind a pane from here: land for the roof, sky for the floor.
    float4 up = dy * one, high = saturate(up * 1.4), low = saturate(-up * 1.4);
    half clear = saturate((open - 0.48) / 0.52);
    half3 light = (_CabSky.rgb * dot(seen, high) + _CabGround.rgb * dot(seen, low) + _CabSides.rgb * dot(seen, 1 - high - low)) * lerp(0.35, 1, clear);
    half3 room = _CabRoom.rgb;
    UNITY_BRANCH
    if (_CabSpotLight.g > 0.001)
    {
        half sun = 0.5 * (MainLightRealtimeShadow(TransformWorldToShadowCoord(_CabOutside[0].xyz)) + MainLightRealtimeShadow(TransformWorldToShadowCoord(_CabOutside[1].xyz)));
        float3 to = _CabSpot.xyz - q;
        float far2 = dot(to, to);
        light += _CabSpotLight.rgb * (sun * saturate(dot(to, n) * rsqrt(far2 + 1e-4) * 0.75 + 0.25) / (PI * far2 + 0.9)) * lerp(0.45, 1, clear);
        room += _CabRoomSun.rgb * sun;
    }
    light += room * lerp(0.45 + 0.5 * _CabRoom.w, 1, clear); // even light finds its way into corners
    // A glossy place mirrors a pane where one is, and the dim room elsewhere.
    half3 way = reflect(-view, n);
    shows = lerp(0.10, 0.85, smoothstep(0.25, 0.75, max(way.z, abs(way.x))) * smoothstep(-0.20, 0.10, way.y) * smoothstep(0.75, 0.45, way.y) * smoothstep(1.2, 1.5, q.y)) * lerp(0.4, 1, clear);
    return light;
}
#endif
