#ifndef TRIAL_NEEDLES_INCLUDED
#define TRIAL_NEEDLES_INCLUDED
// What the spruces near by and the pictures of far ones have in common, so that one turns into the other without a change of colour.

// Young needles at the tips are lighter and yellower, and no two boughs have the same green. tip, tone: colours of TreeShapes.
half3 NeedleTone(half tip, half tone) { return lerp(half3(0.80, 0.88, 0.92), half3(1.42, 1.36, 1.02), tip) * lerp(half3(0.72, 0.78, 0.84), half3(1.24, 1.18, 1.00), tone); }

// 1 where a bough is seen from below, where neither sun nor sky falls on it; 0 from above. By how the surface runs over the picture; asked for before anything is clipped.
half FromBelow(float3 p, float3 view)
{
    float3 n = cross(ddx(p), ddy(p));
    n *= rsqrt(max(dot(n, n), 1e-20)) * (dot(n, view) < 0 ? -1 : 1);
    return smoothstep(-0.15, 0.35, -n.y);
}

// Inside the crown a trunk is as dark as the needles round it; as a brown line up to the top it would show through them. open: blue of the wood of TreeShapes.
half3 InCrown(half3 bark, half open) { return lerp(bark, half3(0.020, 0.024, 0.012), saturate((0.40 - open) * 5.5)); }
#endif
