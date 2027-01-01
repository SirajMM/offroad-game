#ifndef TRIAL_GROUND_INCLUDED
#define TRIAL_GROUND_INCLUDED
#include "TrialLight.hlsl"
#include "../../Day/Shaders/TrialRain.hlsl"
#if defined(_LAND)
#include "Assets/Offroad/Shaders/OffroadRuts.hlsl"
#endif

TEXTURE2D(_AlbedoA); SAMPLER(sampler_AlbedoA);
TEXTURE2D(_NormalA); SAMPLER(sampler_NormalA);
TEXTURE2D(_AlbedoB); TEXTURE2D(_NormalB);
TEXTURE2D(_RockAlbedo); TEXTURE2D(_RockNormal);
TEXTURE2D(_TrialMap); SAMPLER(sampler_TrialMap);
TEXTURE2D(_TrialBroad); SAMPLER(sampler_TrialBroad);
TEXTURE2D(_TrialMore); // where water stays on the roads (r), how much of the sky trees hide (g)
TEXTURE2D(_TrialCrumbs); SAMPLER(sampler_TrialCrumbs); // slope (r, g), height (b), cracks (a) of crumbled mud
float4 _TrialMapPlace;
TEXTURE2D(_TrialEnds); SAMPLER(sampler_TrialEnds); // the outer metres of the field, as the mesh of the land has it: road (r), distance from its middle (g), kind (b), how near the edge is (a)
float4 _TrialEndsPlace;
TEXTURE2D(_TrialSnow); // from which height on the simulation has snow, over the whole land; no smaller copies
float4 _TrialSnowRange; // m: lowest, and how much further up the highest

struct Corner
{
    float4 positionOS : POSITION;
    float3 normalOS : NORMAL;
    float2 uv : TEXCOORD0;
    half4 color : COLOR;
};

struct Seen
{
    float4 positionCS : SV_POSITION;
    float3 positionWS : TEXCOORD0; // not centroid: how fast it changes chooses the size of the pictures that are read
    // centroid: with MSAA a point at the edge of a triangle is else read beside it, where a flat one gives anything, up to 30,000 times the sun
    centroid float3 normalWS : TEXCOORD1;
    float2 uv : TEXCOORD2;
    centroid half4 color : TEXCOORD3;
    centroid half4 air : TEXCOORD4;
};

struct Ground
{
    half3 albedo;
    half3 normal;
    half open;   // share of the sky it sees
    half wet;    // 0 dull, 1 a film of water
    half pool;   // 0 a film, 1 water that stands
    half sun;    // what trees let through of the sun where the picture has no shadows any more
};

Seen See(Corner i)
{
    Seen o;
    o.positionWS = TransformObjectToWorld(i.positionOS.xyz);
    o.positionCS = TransformWorldToHClip(o.positionWS);
    o.normalWS = TransformObjectToWorldNormal(i.normalOS);
    o.uv = i.uv;
    o.color = i.color;
    o.air = AirOrFog(o.positionWS, o.positionCS.z);
    return o;
}

// Photos hold little contrast; what lies deep between stones is darker than they show.
half3 Deepen(half3 c, half middle) { return c * lerp(0.5, 1.18, saturate(c.g / middle * 0.62)); }

// The side of the ground that a photo is laid on, by its two edges: from above, or upright along one of four ways, so that none is stretched by more than 1.5.
struct Side { half3 right, up; };
float2 OnSide(float3 v, Side side) { return float2(dot(v, side.right), dot(v, side.up)); }
half3 FromSide(half2 slope, Side side) { return side.right * slope.x + side.up * slope.y; }

// face: the way the surface itself faces, not the smooth one that light goes by. Where a bank turns up within a metre the two are up to 40 degrees apart, and by the smooth one a photo laid from above ran down the bank in streaks.
Side SideOf(half3 face, half2 uneven)
{
    Side side;
    half level = length(face.xz);
    side.right = half3(1, 0, 0);
    side.up = half3(0, 0, 1);
    // The line between two sides wanders, so that it is not seen as a line.
    if (face.y + uneven.x < level)
    {
        half2 way = abs(face.xz) + half2(uneven.y, 0) * level;
        half more = max(way.x, way.y), less = min(way.x, way.y);
        side.up = half3(0, 1, 0);
        side.right = less > more * 0.414 ? half3(0.7071, 0, face.x * face.z > 0 ? -0.7071 : 0.7071) : way.x > way.y ? half3(0, 0, 1) : half3(1, 0, 0);
    }
    return side;
}

// How fast place and lane change from one point of the picture to the next. A chip works that out from the point beside it, and one that did not take the same branch holds there whatever was left
// from before: no number, or one far too large, which the glow then makes into a white ball. So it is asked for before any branch that each point takes for itself, AND used there: what is needed in
// the branch only, the compiler moves into it, wherever it is written.
struct Steps { float3 x, y; float2 lane; };
Steps StepsAt(float3 p)
{
    Steps s;
    s.x = ddx(p);
    s.y = ddy(p);
    s.lane = 0;
    return s;
}

// A shader that calls GroundAt in such a branch defines GROUND_IN_BRANCH: nothing in it then asks for the point beside.
#if defined(GROUND_IN_BRANCH)
#define READ_MAP(picture) SAMPLE_TEXTURE2D_GRAD(picture, sampler_TrialMap, (p.xz - _TrialMapPlace.xy) * _TrialMapPlace.zw, px.xz * _TrialMapPlace.zw, py.xz * _TrialMapPlace.zw)
#else
#define READ_MAP(picture) SAMPLE_TEXTURE2D(picture, sampler_TrialMap, (p.xz - _TrialMapPlace.xy) * _TrialMapPlace.zw)
#endif

// lane: metres to the middle of a road that the map of the field does not know, 9 where there is none.
Ground GroundAt(Seen i, Steps steps, float sizeA, float sizeB, half3 tint, float lane)
{
    float3 p = i.positionWS, n = normalize(i.normalWS);
    float away = distance(p, _WorldSpaceCameraPos);
    float3 px = steps.x, py = steps.y;
    half4 map = READ_MAP(_TrialMap);
    // Along a wall x and z change against each other or together: the one is taken that changes, or the picture would be drawn out into stripes.
    half other = n.x * n.z > 0 ? -1 : 1;
    bool wall_ = abs(n.y) <= 0.5;
    half4 broad = SAMPLE_TEXTURE2D_GRAD(_TrialBroad, sampler_TrialBroad, (wall_ ? float2(p.x + p.z * other, p.y) : p.xz) / 21, (wall_ ? float2(px.x + px.z * other, px.y) : px.xz) / 21, (wall_ ? float2(py.x + py.z * other, py.y) : py.xz) / 21);
    half2 slope = broad.rg * 2 - 1;
    Side side_;
    side_.right = half3(1, 0, 0);
    side_.up = half3(0, 0, 1);
    #if defined(_LAND)
    float3 face = cross(py, px);
    face *= rsqrt(max(dot(face, face), 1e-24)) * (face.y < 0 ? -1 : 1);
    side_ = SideOf(face, half2(broad.b - 0.42, broad.a - 0.45) * 0.22);
    #endif
    half far = smoothstep(14, 60, away);
    half2 more = 0;
    half4 fine = half4(0.5, 0.5, 0.42, 0.5);
    UNITY_BRANCH
    if (dot(_TrialForest.xyz, 1) > 0.5)
    {
        more = READ_MAP(_TrialMore).rg;
        fine = SAMPLE_TEXTURE2D_GRAD(_TrialBroad, sampler_TrialBroad, OnSide(p, side_) / 4.3 + 0.37, OnSide(px, side_) / 4.3, OnSide(py, side_) / 4.3);
    }

    half pressed = 0;
    #if defined(_LAND)
    // The ruts of the simulation, as deep as the wheels sank. Everything below is laid on their bottom.
    half2 rutSlope;
    half rut = Rut(p, (fine.rb - half2(0.5, 0.42)) + (broad.gb - half2(0.5, 0.42)), rutSlope);
    pressed = smoothstep(0.15, 0.75, rut * 34 + (fine.b - 0.42) * 0.8);

    // Vertex colours: road, distance from its middle, kind of ground (in quarters).
    half road = i.color.r;
    // No line where the road ends: it breaks up into lumps and tufts over a good metre.
    if (_TrialForest.x > 0.5) road = smoothstep(0.24, 0.80, road + ((fine.b - 0.42) * 0.85 + (broad.b - 0.42) * 0.5) * (1 - abs(road * 2 - 1) * 0.6));
    float side = abs(i.color.g - 0.5) * 8;
    half kind = i.color.b * 4, onLand = 1, carried = 1;
    #else
    float side = min((1 - map.b) * 4, lane);
    half road = smoothstep(2.9, 1.7, side + (broad.b - 0.4) + (fine.b - 0.42) * 1.6 * _TrialForest.x), kind = 1, onLand = 0, carried = 0;
    half trod = more.r; // pressed by trucks that turn and load there
    road = max(road, step(lane, 8.5));
    // At its edge the field is painted as the land behind it, from the same values, and the earth of a road is carried some metres onto it. Else each road would end in a line.
    float2 endAt = (p.xz - _TrialEndsPlace.xy) * _TrialEndsPlace.zw;
    UNITY_BRANCH
    if (_TrialForest.x > 0.5 && all(abs(endAt - 0.5) < 0.5) && n.y > 0.9)
    {
        half4 end = SAMPLE_TEXTURE2D_LOD(_TrialEnds, sampler_TrialEnds, endAt, 0);
        onLand = saturate(end.a * 1.7);
        half mixed = (fine.b - 0.42) * 0.85 + (broad.b - 0.42) * 0.5;
        half begins = smoothstep(0.24, 0.80, end.r + mixed * (1 - abs(end.r * 2 - 1) * 0.6));
        carried = smoothstep(0.10, 0.90, end.a * 1.08 + mixed * 0.75 * saturate((1 - end.a) * 4));
        side = lerp(side, abs(end.g - 0.5) * 8, onLand);
        road = lerp(road, begins, onLand);
        kind = end.b * 4;
        trod *= 1 - onLand * smoothstep(0.02, 0.3, end.r);
    }
    #endif
    half rocky = saturate(1 - abs(kind - 2)) * road * carried, sandy = saturate(1 - abs(kind - 3)) * road * carried, soaked = saturate(kind - 3) * road * carried;
    half wheels = smoothstep(0.66, 0.24, abs(side - 1.05 + (broad.b - 0.4) * 0.12)) * road;
    // Not every truck takes the same line, and the ground gives way unevenly. Colour only: the shape of the road is that of the simulation.
    if (_TrialForest.x > 0.5) wheels = lerp(wheels, smoothstep(0.74, 0.14, abs(side - 1.05 + (broad.b - 0.42) * 0.40) + (fine.b - 0.42) * 0.30) * road, onLand);
    // Wet earth: soaked in the tracks and hollows, dry on the crown, and uneven at 20 m, 2 m and 40 cm. One more picture is read, on such roads only.
    half soak = 0, film = 0;
    float2 turned = float2(p.x * 0.8 - p.z * 0.6, p.x * 0.6 + p.z * 0.8) / 2.3;
    float2 tx = float2(px.x * 0.8 - px.z * 0.6, px.x * 0.6 + px.z * 0.8) / 2.3, ty = float2(py.x * 0.8 - py.z * 0.6, py.x * 0.6 + py.z * 0.8) / 2.3;
    half4 mud = half4(0.5, 0.5, 0.42, 0.6);
    UNITY_BRANCH
    if (_TrialForest.x > 0.5 && soaked > 0.02)
    {
        mud = SAMPLE_TEXTURE2D_GRAD(_TrialCrumbs, sampler_TrialCrumbs, turned, tx, ty);
        soak = soaked * saturate(0.24 + 0.66 * wheels + 0.8 * more.r + (map.a - 0.5) * 0.8 + (0.42 - broad.b) * 0.6 + (0.42 - fine.b) * 0.5);
        film = smoothstep(0.42, 0.95, soak + (0.42 - mud.b) * 0.6);
    }

    // Two photos, and for most of the ground only one of them is read.
    half patchy = (broad.b - 0.42) * (1 - road * 0.75); // wheels even a road out, so that its tracks stay plain to see
    half pick = smoothstep(0.36, 0.60, map.a * 0.75 + patchy * 0.55 + 0.10 * road - soaked * 0.25 - map.g * 0.3 - soak * 0.22);
    #if !defined(_LAND)
    pick *= smoothstep(0.55, 0.9, n.y); // the sides of the built hills are bare earth
    #endif
    #if defined(_LAND)
    // On banks the photo with stones in it, and it alone: blended in, both would be read. The earth that is laid over it hides where it begins.
    if (_TrialForest.x > 0.5 && kind > 3.5 && n.y + (broad.b - 0.42) * 0.08 < 0.90) pick = 1;
    float2 plane = OnSide(p, side_);
    #else
    // The built hills are blocks with flat sides: each side gets the photo from its own direction.
    float2 plane = abs(n.y) > 0.7 ? p.xz : abs(n.x) > abs(n.z) ? p.zy : p.xy;
    half upright = saturate((n.y - 0.6) * 4);
    #endif
    #if defined(_LAND)
    float2 planeX = OnSide(px, side_), planeY = OnSide(py, side_);
    #elif defined(GROUND_IN_BRANCH)
    float2 planeX = abs(n.y) > 0.7 ? px.xz : abs(n.x) > abs(n.z) ? px.zy : px.xy, planeY = abs(n.y) > 0.7 ? py.xz : abs(n.x) > abs(n.z) ? py.zy : py.xy;
    #else
    float2 planeX = ddx(plane), planeY = ddy(plane);
    #endif
    float2 uvA = plane / sizeA, uvB = plane / sizeB, ax = planeX / sizeA, ay = planeY / sizeA, bx = planeX / sizeB, by = planeY / sizeB;
    half3 albedo = 0;
    half2 bump = 0;
    UNITY_BRANCH
    if (pick < 0.97)
    {
        albedo = Deepen(SAMPLE_TEXTURE2D_GRAD(_AlbedoB, sampler_AlbedoA, uvB, bx, by).rgb, 0.10);
        bump = UnpackNormal(SAMPLE_TEXTURE2D_GRAD(_NormalB, sampler_NormalA, uvB, bx, by)).xy * 1.5;
    }
    UNITY_BRANCH
    if (pick > 0.03)
    {
        half3 gravel = Deepen(SAMPLE_TEXTURE2D_GRAD(_AlbedoA, sampler_AlbedoA, uvA, ax, ay).rgb * half3(0.80, 0.80, 0.82), 0.17);
        half2 stones = UnpackNormal(SAMPLE_TEXTURE2D_GRAD(_NormalA, sampler_NormalA, uvA, ax, ay)).xy * 1.5;
        // The taller stones of the one stand out of the other first.
        half rise = saturate((pick - 0.5) * 3 + 0.5 + (dot(stones, stones) * 0.5 + gravel.g * 2 - 0.4) * (1 - abs(pick * 2 - 1)));
        rise = pick >= 0.97 ? 1 : rise;
        albedo = lerp(albedo, gravel, rise);
        bump = lerp(bump, stones, rise);
    }
    albedo *= tint * (0.60 + 0.72 * lerp(map.a, 0.5, road * 0.6)) * (0.98 + 0.52 * patchy);

    albedo = lerp(dot(albedo, half3(0.3, 0.6, 0.1)), albedo, 0.58);
    half grit = albedo.g; // the photos alone, before anything grows on them

    // Moss and short growth between the tufts; further off the ground takes on their colour, where they are no longer drawn.
    half free = 1 - saturate(road * 1.3 - saturate(1 - side / 0.55) * 0.8 * (1 - rocky - sandy));
    half grown = saturate(map.r * 1.5 - 0.15 + (broad.b - 0.45) * 0.9 + 0.55 * road * saturate(1 - side / 0.55) * (1 - rocky - sandy)) * free * (1 - pressed);
    #if !defined(_LAND)
    grown *= upright;
    #endif
    half3 floorColor = lerp(albedo, albedo.g * half3(0.62, 0.69, 0.36), 0.65) * 0.62;
    half3 tufts = lerp(half3(0.058, 0.067, 0.027), half3(0.114, 0.101, 0.057), saturate(broad.a * 1.1 + map.a - 0.75)) * (0.62 + 0.62 * broad.b);
    // From afar a meadow is clumps with shade between them, not one smooth colour.
    tufts *= lerp(1, (0.30 + 1.45 * fine.b) * lerp(half3(0.86, 0.90, 0.95), half3(1.05, 1, 0.9), fine.a), _TrialForest.z);
    slope += (fine.rg * 2 - 1) * (_TrialForest.z * far * 0.6);
    if (_TrialForest.x > 0.5) albedo *= lerp(1, half3(0.52, 0.46, 0.39), saturate(map.r * 1.8) * free * (1 - grown) * onLand); // where things grow there is no pale sand between them
    albedo = lerp(albedo, lerp(floorColor, tufts, smoothstep(9, 34, away)), grown);
    // Needles that have fallen from the firs.
    half litter = saturate(map.g * 1.6 - 0.2 + (broad.b - 0.4) * 0.6) * free;
    albedo = lerp(albedo, (0.45 + 5 * albedo.g) * half3(0.105, 0.060, 0.030), litter * 0.75);

    // Under trees: brown litter, with moss in cushions where it stays damp.
    half woods = saturate(more.g * 2.4 - 0.12) * free * _TrialForest.z * smoothstep(0.55, 0.8, n.y);
    half mossy = smoothstep(0.32, 0.58, fine.b * 0.7 + broad.b * 0.45 - map.g * 0.18);
    half3 floorMix = lerp((0.40 + 4.6 * albedo.g) * half3(0.066, 0.043, 0.026), (0.30 + 7 * albedo.g) * half3(0.050, 0.070, 0.020), mossy);
    albedo = lerp(albedo, floorMix, woods * 0.85);

    albedo *= lerp(1, lerp(0.74, lerp(0.56, 0.80, step(0.001, soak)), onLand), wheels) * lerp(1, 0.70, soaked);
    // Wet earth is darker and warmer, and its small lumps stand out where no wheel has pressed them flat.
    albedo *= lerp(1, half3(0.50, 0.45, 0.40), soak) * lerp(1, 0.55 + 0.75 * mud.b, soaked * 0.8);
    bump = bump * lerp(1, 0.40, soak) + (mud.rg * 2 - 1) * (soaked * lerp(0.75, 0.25, wheels) * (1 - far));
    // Tracks are pressed in a little. Light only: the shape is that of the simulation.
    #if defined(GROUND_IN_BRANCH)
    float2 gs = lane <= (1 - map.b) * 4 ? steps.lane * (1 - onLand) : 0; // only in a lane of its own
    #else
    float2 gs = float2(ddx(side), ddy(side));
    #endif
    float2 gx = px.xz, gy = py.xz;
    float area = gx.x * gy.y - gx.y * gy.x;
    float2 across = float2(gs.x * gy.y - gs.y * gx.y, gs.y * gx.x - gs.x * gy.x) / (abs(area) < 1e-9 ? 1e-9 : area);
    across /= max(1, length(across));
    bump -= across * (wheels * (1 - wheels) * 4 * sign(side - 1.05) * 0.30 * soaked * _TrialForest.x);
    albedo = lerp(albedo, (0.26 + albedo.g * 1.3) * half3(0.92, 0.72, 0.47) * lerp(1, 0.84, wheels) * (0.8 + 0.4 * broad.b), sandy * 0.9);
    #if defined(_LAND)
    bump *= lerp(1, 0.55, pressed);
    albedo *= lerp(1, lerp(half3(0.52, 0.48, 0.44), 0.74, sandy), pressed);
    #else
    // Pressed ground is darker and finer, and where it stays damp it is as dark as the roads that begin beside it.
    half damped = trod * smoothstep(0.30, 0.62, fine.b * 0.55 + broad.b * 0.50 + trod * 0.12);
    albedo *= lerp(1, half3(0.80, 0.76, 0.70), trod) * lerp(1, half3(0.62, 0.57, 0.52), damped);
    bump *= 1 - 0.45 * trod;
    #endif
    bump *= lerp(1, 0.6, wheels) * lerp(1, 0.55, grown);
    half3 normal = n + FromSide(bump, side_) + half3(slope.x, 0, slope.y) * lerp(0.22, 0.85, far) * (1 - road * 0.8);

    half hollow = 1;
    #if defined(_LAND)
    half bare = max(smoothstep(0.82, 0.68, n.y + (broad.a - 0.45) * 0.22 + slope.y * 0.06), rocky * 0.8 * smoothstep(0.25, 0.55, broad.a + 0.2));
    // Banks along a road of wet earth are earth themselves. It is one or the other, never both, so that no point reads the pictures of two.
    bool earthy = _TrialForest.x > 0.5 && kind - 3 + (fine.b - 0.42) * 0.7 > 0.5;
    half cliff = bare; // where rock was read before, three pictures at least
    // Road and bank meet where the ground turns up, not along the line of the plan.
    if (earthy) bare = smoothstep(0.965, 0.86, n.y + (fine.b - 0.42) * 0.12 + (broad.b - 0.42) * 0.10) * (1 - smoothstep(0.45, 0.8, road) * smoothstep(0.86, 0.95, n.y));
    #else
    const bool earthy = false; // the field has no banks; the rock of a road goes on a little
    half bare = rocky * 0.8 * smoothstep(0.25, 0.55, broad.a + 0.2), cliff = 0;
    #endif
    UNITY_BRANCH
    if (earthy && bare > 0.01)
    {
        // Crumbs of a hand's width, and turned against them lumps and stones up to a third of a metre.
        float2 crumbAt = plane / 0.75, lumpAt = float2(plane.x * 0.8 - plane.y * 0.6, plane.x * 0.6 + plane.y * 0.8) / 2.3;
        float2 lx = float2(planeX.x * 0.8 - planeX.y * 0.6, planeX.x * 0.6 + planeX.y * 0.8) / 2.3, ly = float2(planeY.x * 0.8 - planeY.y * 0.6, planeY.x * 0.6 + planeY.y * 0.8) / 2.3;
        half4 crumb = SAMPLE_TEXTURE2D_GRAD(_TrialCrumbs, sampler_TrialCrumbs, crumbAt, planeX / 0.75 * 0.65, planeY / 0.75 * 0.65), lump = half4(0.5, 0.5, 0.42, 0.75);
        // Lumps on steep ground only: a gentle slope reads one picture more than it did, a steep one fewer.
        UNITY_BRANCH
        if (cliff > 0.01) lump = lerp(lump, SAMPLE_TEXTURE2D_GRAD(_TrialCrumbs, sampler_TrialCrumbs, lumpAt, lx * 0.65, ly * 0.65), saturate(cliff * 4));
        half2 big = lump.rg * 2 - 1;
        big = half2(big.x * 0.8 + big.y * 0.6, -big.x * 0.6 + big.y * 0.8);
        // Dark and full of humus below the turf, browner where the bank is cut, soaked at its foot. The highest lumps are stones that rain has washed out.
        half cutIn = saturate((0.84 - n.y) * 4 + (broad.b - 0.42) * 0.9);
        half3 earth = lerp(half3(0.050, 0.038, 0.027), half3(0.098, 0.071, 0.047), cutIn) * (0.66 + 0.70 * fine.b) * (0.30 + 1.15 * crumb.b) * (0.22 + 6.2 * grit);
        half stony = smoothstep(0.66, 0.72, lump.b + (fine.a - 0.5) * 0.16 + (grit - 0.12) * 0.5) * saturate(0.35 + cutIn);
        earth = lerp(earth, half3(0.088, 0.082, 0.073) * (0.25 + 5.6 * grit), stony * 0.9);
        half green = smoothstep(0.50, 0.66, fine.b * 0.50 + broad.b * 0.36 + crumb.b * 0.42 + (n.y - 0.75) * 0.60 + more.g * 0.12 - 0.07 - 0.12 * saturate(road)) * (1 - 0.65 * stony);
        earth = lerp(earth, lerp(half3(0.034, 0.042, 0.017), half3(0.052, 0.056, 0.027), crumb.b) * (0.15 + 1.20 * crumb.b) * (0.50 + 4.2 * grit), green * 0.85);
        half foot = smoothstep(0.02, 0.45, road + (crumb.b - 0.42) * 0.3);
        earth *= lerp(1, 0.82, foot) * lerp(0.55, 1, lump.a);
        hollow = lerp(1, lerp(0.62, 1, crumb.a) * lerp(0.72, 1, lump.a), bare);
        half close = 1 - 0.7 * far;
        half3 broken = n + FromSide((crumb.rg * 2 - 1) * lerp(1.25, 0.35, stony) * close + big * lerp(0.85, 1.05, stony) + bump * 0.9, side_);
        // Turf ends in lumps, not in a soft line.
        half shown = smoothstep(0.30, 0.62, bare + (crumb.b - 0.42) * 0.55);
        albedo = lerp(albedo, earth, shown);
        normal = lerp(normal, broken, shown);
        soaked *= 1 - shown;
    }
    else if (bare > 0.01)
    {
        #if defined(_LAND)
        half3 w = abs(face);
        #else
        half3 w = abs(n);
        #endif
        w = w * w * w;
        w *= w;
        w /= w.x + w.y + w.z;
        float3 q = p / 3.4, qx = px / 3.4, qy = py / 3.4;
        half3 stone = 0, knock = 0;
        UNITY_BRANCH if (w.x > 0.04)
        {
            stone += SAMPLE_TEXTURE2D_GRAD(_RockAlbedo, sampler_AlbedoA, q.zy, qx.zy, qy.zy).rgb * w.x;
            half2 b = UnpackNormal(SAMPLE_TEXTURE2D_GRAD(_RockNormal, sampler_NormalA, q.zy, qx.zy, qy.zy)).xy;
            knock += half3(0, b.y, b.x) * w.x;
        }
        UNITY_BRANCH if (w.y > 0.04)
        {
            stone += SAMPLE_TEXTURE2D_GRAD(_RockAlbedo, sampler_AlbedoA, q.xz, qx.xz, qy.xz).rgb * w.y;
            half2 b = UnpackNormal(SAMPLE_TEXTURE2D_GRAD(_RockNormal, sampler_NormalA, q.xz, qx.xz, qy.xz)).xy;
            knock += half3(b.x, 0, b.y) * w.y;
        }
        UNITY_BRANCH if (w.z > 0.04)
        {
            stone += SAMPLE_TEXTURE2D_GRAD(_RockAlbedo, sampler_AlbedoA, q.xy, qx.xy, qy.xy).rgb * w.z;
            half2 b = UnpackNormal(SAMPLE_TEXTURE2D_GRAD(_RockNormal, sampler_NormalA, q.xy, qx.xy, qy.xy)).xy;
            knock += half3(b.x, b.y, 0) * w.z;
        }
        // Layers, all tilted by the same geology, broken into blocks.
        float2 wall = float2((p.x + p.z * other) * 0.7 / 24, (p.y + p.x * 0.10 + p.z * 0.06 + slope.x * 0.5) / 11);
        half4 layers = SAMPLE_TEXTURE2D_GRAD(_TrialBroad, sampler_TrialBroad, wall, float2((px.x + px.z * other) * 0.7 / 24, px.y / 11), float2((py.x + py.z * other) * 0.7 / 24, py.y / 11));
        half3 along = Along(n);
        stone = Deepen(stone, 0.42) * half3(0.40, 0.365, 0.33) * (0.42 + 0.95 * layers.a) * (0.8 + 0.4 * broad.b);
        // Dust and a little growth lie on the ledges.
        half ledge = saturate((layers.g - 0.56) * 5) * saturate(n.y * 1.6);
        stone = lerp(stone, albedo * 1.1, ledge * 0.55);
        half3 cut = n + knock * 1.5 + along * ((layers.r * 2 - 1) * 1.1) + half3(0, (layers.g * 2 - 1) * 1.1, 0);
        albedo = lerp(albedo, stone * lerp(1, 0.8, wheels), bare);
        normal = lerp(normal, cut, bare);
    }

    #if defined(_LAND)
    // Snow from where the wheels have it (Land.SnowFrom), frayed at the edge, off steep faces, packed grey where wheels go. Less frayed on a road: that climbs so little that a hand's breadth of height is metres.
    half snow = 0;
    UNITY_BRANCH
    if (p.y > _TrialSnowRange.x - 2)
    {
        float from = _TrialSnowRange.x + _TrialSnowRange.y * SAMPLE_TEXTURE2D_LOD(_TrialSnow, sampler_TrialMap, (p.xz - _TrialMapPlace.xy) * _TrialMapPlace.zw, 0).r;
        snow = smoothstep(-0.6, 0.6, (p.y - from) * lerp(1, 5, road) + (broad.b - 0.42) * 1.2 + (fine.b - 0.42) * lerp(0.8, 3.2, road)) * smoothstep(0.62, 0.80, n.y + (broad.a - 0.5) * 0.2);
    }
    albedo = lerp(albedo, lerp(half3(0.72, 0.76, 0.82), half3(0.40, 0.41, 0.43), wheels), snow * lerp(1, 0.85, wheels));
    normal = lerp(normal, lerp(n, normal, 0.35), snow);
    // Snow in a rut is dirty and pressed grey, and its walls stay sharp.
    albedo *= lerp(1, half3(0.62, 0.60, 0.58), snow * pressed);
    normal += half3(rutSlope.x, 0, rutSlope.y) * snow;
    #endif

    Ground g;
    g.albedo = albedo;
    g.normal = SafeNormalize(normal);
    g.open = lerp(1, 0.62 + 0.38 * broad.b * 1.6, 0.6) * lerp(1, 0.8, grown * (1 - far));
    g.open *= hollow;
    g.wet = soaked * wheels * 0.30 * saturate(broad.b * 2 - 0.3);
    g.pool = 0;
    #if !defined(_LAND)
    if (_TrialForest.x > 0.5) g.wet = max(g.wet, damped * 0.20);
    road *= 1 - saturate(trod * 40); // the rule for hollows is one for roads
    #endif
    // Damp earth in the hollows that the road really has, and water where they are deeper than about 5 cm; it stays level.
    half damp = smoothstep(0.03, 0.40, more.r + (fine.b - 0.42) * 0.12) * road * _TrialForest.x;
    if (_TrialForest.x > 0.5) g.wet = max(damp * 0.22 * (0.4 + 0.6 * wheels), film * (0.35 + 0.30 * mud.a));
    #if !defined(_LAND)
    half rut = 0, snow = 0;
    road *= carried;
    UNITY_BRANCH
    if (carried > 0.01)
    #endif
    {
    // It is clear at its edge, where one sees the dark bottom, and brown further in; round it lies a soaked rim. It never climbs a slope.
    half level = more.r + (0.42 - fine.b) * 0.22 + (0.42 - mud.b) * 0.10 - 0.02 + saturate(rut * 5) * soaked * 0.55, flat = smoothstep(0.90, 0.975, n.y) * road * _TrialForest.x * (1 - snow);
    half water = smoothstep(0.44, 0.49, level) * flat, deep = smoothstep(0.46, 0.85, level), rim = smoothstep(0.16, 0.44, level) * flat;
    g.albedo *= lerp(1, 0.60, damp) * lerp(1, 0.62, rim);
    g.albedo = lerp(g.albedo, lerp(g.albedo * 0.55, half3(0.028, 0.022, 0.014) * (0.8 + 0.5 * broad.b), deep * 0.9), water);
    g.normal = normalize(lerp(g.normal, n, rim * 0.65));
    g.normal = normalize(lerp(g.normal, half3(slope.x * 0.012, 1, slope.y * 0.012), water));
    g.wet = lerp(max(g.wet, rim * 0.55), 1, water);
    g.pool = max(water, 0.2 * max(film, rim));
    }
    // Rain: darker earth with a film on it, and rings where drops meet water.
    if (_TrialRain > 0)
    {
        half falls = _TrialRain;
        #if defined(_LAND)
        falls *= 1 - snow;
        #endif
        g.albedo *= lerp(1, 0.68, falls * (1 - g.wet));
        g.wet = max(g.wet, falls * (0.30 + 0.25 * saturate(broad.b * 2 - 0.5)));
        if (g.pool > 0.5) g.normal = normalize(g.normal + half3(Rings(p.xz), 0).xzy * falls);
    }
    // Trees keep the light of the sky from the ground; where no shadows are drawn any more, that of the sun as well.
    half hidden = more.g * _TrialForest.y;
    g.open *= 1 - 0.36 * hidden;
    g.sun = 1 - 0.62 * hidden * smoothstep(34, 60, away);
    return g;
}

// What a mirror of water or a wet face shows: the hills all round are dark, only higher up is there sky.
half3 Mirror(half3 view, half3 n, half rough)
{
    half3 way = reflect(-view, n);
    half3 sky = GlossyEnvironmentReflection(way, rough, 1);
    // Tree tops stand along that line: seen in still water only, worked out from the direction.
    float round_ = way.x / (abs(way.x) + abs(way.z) + 0.001) + (way.z > 0 ? 2 : 0);
    half tops = abs(frac(round_ * 13) * 2 - 1) * 0.15 + abs(frac(round_ * 31 + 0.3) * 2 - 1) * 0.10;
    half still = saturate(2.2 - rough * 5);
    half open = smoothstep(lerp(0.02, 0.10 + tops, still), lerp(0.34 + rough * 0.3, 0.17 + tops, still), way.y);
    return lerp(half3(0.050, 0.055, 0.040), sky, open);
}

half4 Lit(Seen i, Ground g)
{
    #if !defined(_LAND)
    if (_TrialAir.w > 0.5) i.air = AirAt(i.positionWS); // its triangles are too large to do this at their corners
    #endif
    half3 sun = _MainLightColor.rgb * (SunAt(i.positionWS) * g.sun);
    half facing = saturate(dot(g.normal, _MainLightPosition.xyz)), open = g.open * UnderTruck(i.positionWS);
    half3 result = g.albedo * (sun * facing + (SoftLight(g.normal, i.positionWS) * 1.35 + 0.03) * open);
    UNITY_BRANCH
    if (g.wet > 0.02)
    {
        half3 view = GetWorldSpaceNormalizeViewDir(i.positionWS), middle = normalize(view + _MainLightPosition.xyz);
        half edge = lerp(0.018, 0.03, g.pool) + lerp(0.36, 0.95, g.pool) * pow(1 - saturate(dot(g.normal, view)), 5);
        // A film on mud is broken by grains and never as bright as the sky; only standing water is.
        result = result * (1 - edge * g.wet) + min(Mirror(view, g.normal, lerp(0.45, 0.05, g.pool)), lerp(1.0, 4, g.pool * g.pool)) * edge * g.wet * lerp(open, 1, g.pool * 0.6);
        half shine = saturate(dot(g.normal, middle));
        shine *= shine; shine *= shine; shine *= shine; shine *= shine; shine *= shine; // to the 32nd
        half small = shine * shine * shine; small *= small; small *= small;
        shine = lerp(shine, small * 3, g.pool); // still water shows a small bright sun
        half whole = g.pool * g.pool; // no bright line where water ends
        whole *= whole * whole;
        result += sun * (shine * g.wet * lerp(0.02, 0.45, whole));
    }
    return half4(result * i.air.a + i.air.rgb, 1);
}
#endif
