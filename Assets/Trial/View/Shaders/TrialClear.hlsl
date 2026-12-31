// Trial: what stands between the eye and the truck gives way in dots. The numbers come from ClearView; all 0 when it is off.
#ifndef TRIAL_CLEAR_INCLUDED
#define TRIAL_CLEAR_INCLUDED
float4 _ClearAxis; // the way of the view, long so that a point as far away as the truck has 1; w: how much gives way
float4 _ClearFrom; // front of the truck as seen from the eye, on the plane where that number is 1; w: 1 / radius kept free there
float4 _ClearLong; // from there to the rear of the truck or the trailer; w: 1 / its length squared
float4 _ClearEnds; // how far away the front and the rear are

// 0: all of it stays, 1: nothing. Everything is moved along the ray of the eye to the plane of the truck, so that the place kept free is the same at all distances.
float ClearHidden(float3 at)
{
    float3 way = at - _WorldSpaceCameraPos;
    float away = max(dot(way, _ClearAxis.xyz), 0.02);
    float3 beside = way / away - _ClearFrom.xyz;
    float along = saturate(dot(beside, _ClearLong.xyz) * _ClearLong.w);
    float off = length(beside - _ClearLong.xyz * along) * _ClearFrom.w;
    float near = away / lerp(_ClearEnds.x, _ClearEnds.y, along);
    float seen = (1 - smoothstep(0.55, 1, off)) * (1 - smoothstep(0.80, 0.97, near));
    // And whatever the eye is about to run into, or it would sit in the middle of a tree.
    return _ClearAxis.w * max(seen, 1 - smoothstep(1.5, 3.5, length(way)));
}

void ClearView(float3 at, float2 pixel)
{
    UNITY_BRANCH
    if (_ClearAxis.w > 0) clip(InterleavedGradientNoise(pixel, 0) - ClearHidden(at));
}
#endif
