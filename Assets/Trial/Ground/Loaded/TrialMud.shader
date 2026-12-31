// Trial: mud. The shape comes from the simulation; crumbs, torn rims, tread marks and water are worked out between its points and move nothing
// by more than 2 cm (the clamp in Fine). _FINE is the finer surface close to the camera.
Shader "Trial/Mud"
{
    Properties
    {
        [NoScaleOffset] _AlbedoA("Gravel colour", 2D) = "gray" {}
        [NoScaleOffset] [Normal] _NormalA("Gravel normal", 2D) = "bump" {}
        [NoScaleOffset] _AlbedoB("Earth colour", 2D) = "gray" {}
        [NoScaleOffset] [Normal] _NormalB("Earth normal", 2D) = "bump" {}
        [NoScaleOffset] _MudAlbedo("Mud colour", 2D) = "gray" {}
        [NoScaleOffset] [Normal] _MudNormal("Mud normal", 2D) = "bump" {}
        [NoScaleOffset] _Shape("Height, water, bank, amount", 2D) = "black" {}
        [NoScaleOffset] _Mirror("What stands round it", Cube) = "black" {}
        [NoScaleOffset] _Print("Tread", 2D) = "black" {}
        _SizeA("Gravel size, m", Float) = 2
        _SizeB("Earth size, m", Float) = 3.15
        _MudSize("Mud size, m", Float) = 1.6
        _OnRoad("Lies in a road", Float) = 0
        _Tint("Tint", Color) = (1, 1, 1, 1)
        _Patch("Place, size of a cell", Vector) = (0, 0, 0, 0.1)
        _PatchTurn("Its right and forward", Vector) = (1, 0, 0, 1)
        _PatchCells("Cells, corner", Vector) = (1, 1, 0, 0)
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.5
            #pragma multi_compile_local _ _FINE
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog
            #define GROUND_IN_BRANCH
            #include "../Shaders/TrialGround.hlsl"

            CBUFFER_START(UnityPerMaterial)
            float _SizeA, _SizeB, _MudSize, _OnRoad;
            half4 _Tint;
            float4 _Patch, _PatchTurn, _PatchCells;
            CBUFFER_END
            float4 _Piece;
            TEXTURECUBE(_Mirror); SAMPLER(sampler_Mirror);
            TEXTURE2D(_MudAlbedo); TEXTURE2D(_MudNormal);
            TEXTURE2D(_Shape); SAMPLER(sampler_Shape);
            TEXTURE2D(_Print); SAMPLER(sampler_Print);

            // Turned against each other, so that the larger clods and the crumbs do not repeat together.
            float2 Small(float2 p) { return p / 0.8; }
            float2 Large(float2 p) { return float2(p.x * 0.8 - p.y * 0.6, p.x * 0.6 + p.y * 0.8) / 2.9; }
            half2 Unturn(half2 s) { return half2(s.x * 0.8 + s.y * 0.6, -s.x * 0.6 + s.y * 0.8); }

            #if defined(_FINE)
            float Cell(int2 c) { return LOAD_TEXTURE2D_LOD(_Shape, clamp(c, 0, int2(_PatchCells.xy) - 1), 0).r; }

            float4 Weights(float t) { return 0.5 * float4(-t + 2 * t * t - t * t * t, 2 - 5 * t * t + 3 * t * t * t, t + 4 * t * t - 3 * t * t * t, -t * t + t * t * t); }
            float4 Slopes(float t) { return 0.5 * float4(-1 + 4 * t - 3 * t * t, -10 * t + 9 * t * t, 1 + 8 * t - 9 * t * t, -2 * t + 3 * t * t); }

            // The surface as the coarse mesh has it, a rounder one through the same points, and crumbs on top: together never more than 2 cm away.
            Seen Vert(Corner i)
            {
                float2 c = min(_Piece.xy + i.positionOS.xz, _PatchCells.xy - 1);
                int2 at = min(int2(floor(c)), int2(_PatchCells.xy) - 2);
                float2 f = c - at;
                float4 wx = Weights(f.x), wz = Weights(f.y), sx = Slopes(f.x), sz = Slopes(f.y);
                float h[16];
                float round_ = 0, dx = 0, dz = 0;
                for (int z = 0; z < 4; z++)
                {
                    float4 row = float4(Cell(at + int2(-1, z - 1)), Cell(at + int2(0, z - 1)), Cell(at + int2(1, z - 1)), Cell(at + int2(2, z - 1)));
                    round_ += dot(row, wx) * wz[z];
                    dx += dot(row, sx) * wz[z];
                    dz += dot(row, wx) * sz[z];
                    h[z * 4] = row.x; h[z * 4 + 1] = row.y; h[z * 4 + 2] = row.z; h[z * 4 + 3] = row.w;
                }
                float h00 = h[5], h10 = h[6], h01 = h[9], h11 = h[10];
                float flat_ = f.x + f.y < 1 ? h00 + f.x * (h10 - h00) + f.y * (h01 - h00) : h11 + (1 - f.x) * (h01 - h11) + (1 - f.y) * (h10 - h11);
                float2 place = c * _Patch.w + _PatchCells.zw;
                float3 p = float3(_Patch.x + place.x * _PatchTurn.x + place.y * _PatchTurn.z, _Patch.y + flat_, _Patch.z + place.x * _PatchTurn.y + place.y * _PatchTurn.w);
                float2 uv = (c + 0.5) / _PatchCells.xy;
                float4 shape = SAMPLE_TEXTURE2D_LOD(_Shape, sampler_Shape, uv, 0);
                float2 slope = float2(dx, dz) / _Patch.w;
                float steep = saturate(length(slope) * 1.4), pressed = saturate(-round_ / 0.08);
                float crumbs = (SAMPLE_TEXTURE2D_LOD(_TrialCrumbs, sampler_TrialCrumbs, Large(p.xz), 2).b - 0.42) * 0.042 + (SAMPLE_TEXTURE2D_LOD(_TrialCrumbs, sampler_TrialCrumbs, Small(p.xz), 4).b - 0.42) * 0.014;
                crumbs *= lerp(0.55, 1, max(steep, shape.b)) * lerp(1, 0.25, pressed * (1 - steep)) * shape.a;
                float top = max(round_ + crumbs, shape.a > 0.5 ? shape.g : -9); // water lies level over what is lower
                // Towards the coarser pieces it becomes the same surface as theirs, so that no gap shows.
                float fade = saturate((_Piece.z - distance(p, _WorldSpaceCameraPos)) / 1.2) * saturate(min(min(c.x, c.y), min(_PatchCells.x - 1 - c.x, _PatchCells.y - 1 - c.y)) / 3);
                p.y += clamp(top - flat_, -0.02, 0.02) * fade;
                Seen o;
                o.positionWS = p;
                o.positionCS = TransformWorldToHClip(p);
                float3 n = normalize(float3(-slope.x, 1, -slope.y));
                o.normalWS = float3(n.x * _PatchTurn.x + n.z * _PatchTurn.z, n.y, n.x * _PatchTurn.y + n.z * _PatchTurn.w);
                o.uv = uv;
                o.color = 0;
                o.air = AirOrFog(p, o.positionCS.z);
                return o;
            }
            #else
            Seen Vert(Corner i)
            {
                Seen o = See(i);
                o.uv = (i.uv * (_PatchCells.xy - 1) + 0.5) / _PatchCells.xy;
                return o;
            }
            #endif

            half4 Frag(Seen i) : SV_Target
            {
                float3 p = i.positionWS;
                half3 n = normalize(i.normalWS);
                half away = distance(p, _WorldSpaceCameraPos);
                // How fast things change in the picture, see Steps: the two pictures that are always read use it here, so that it stays before the branches. The rest follows from it.
                float2 px = ddx(p.xz), py = ddy(p.xz), tx = ddx(i.uv), ty = ddy(i.uv);
                float2 mudUv = p.xz / _MudSize, mx = px / _MudSize, my = py / _MudSize, sUv = Small(p.xz), sx = Small(px), sy = Small(py), lUv = Large(p.xz), lx = Large(px), ly = Large(py);
                float4 shape = SAMPLE_TEXTURE2D_GRAD(_Shape, sampler_Shape, i.uv, tx, ty);
                half3 mud = SAMPLE_TEXTURE2D_GRAD(_MudAlbedo, sampler_AlbedoA, mudUv, mx, my).rgb;
                half amount = saturate((shape.a - 0.5) * 2.2 + (0.10 - mud.g) * 3 + 0.5) * saturate(shape.a * 6);

                Ground g = (Ground)0;
                float wide = _PatchCells.x * _Patch.w, lane = _OnRoad > 0.5 ? abs(i.uv.x - 0.5) * wide : 9;
                Steps steps;
                steps.x = float3(px.x, -dot(n.xz, px) / max(n.y, 0.1), px.y); // up and down along the surface
                steps.y = float3(py.x, -dot(n.xz, py) / max(n.y, 0.1), py.y);
                steps.lane = _OnRoad > 0.5 ? float2(tx.x, ty.x) * (i.uv.x < 0.5 ? -wide : wide) : 0;
                UNITY_BRANCH
                if (amount < 0.98) g = GroundAt(i, steps, _SizeA, _SizeB, _Tint.rgb, lane);
                // A forest road is soaked round its holes: darker, and one colour with the road before them.
                g.albedo = lerp(g.albedo, lerp(dot(g.albedo, half3(0.3, 0.6, 0.1)), g.albedo, 0.65) * half3(0.46, 0.41, 0.36), _OnRoad);
                half water = 0, wet = 0, silt = 0, large_ = 1;
                UNITY_BRANCH
                if (amount > 0.02)
                {
                    half steep = saturate((1 - n.y) * 5), pressed = saturate(-shape.r / 0.08), bank = shape.b, rutFloor = pressed * (1 - steep);
                    half4 small = SAMPLE_TEXTURE2D_GRAD(_TrialCrumbs, sampler_TrialCrumbs, sUv, sx, sy), large = SAMPLE_TEXTURE2D_GRAD(_TrialCrumbs, sampler_TrialCrumbs, lUv, lx, ly);
                    half2 photo = UnpackNormal(SAMPLE_TEXTURE2D_GRAD(_MudNormal, sampler_NormalA, mudUv, mx, my)).xy;
                    // Walls and banks are broken into clods; the floor is pressed smooth. In a road every wheel churns it.
                    half broken = saturate(0.20 + 0.55 * _OnRoad + steep * 0.9 + bank * 1.1) * (1 - rutFloor * 0.8);
                    half crumbs = (large.b - 0.42) * 0.042 + (small.b - 0.42) * 0.014;
                    crumbs *= broken;
                    half2 rough = (Unturn(large.rg * 2 - 1) * 1.15 + (small.rg * 2 - 1) * 0.75) * broken + photo * lerp(0.75, 0.40, rutFloor) * lerp(1, 0.45, _OnRoad);
                    rough *= lerp(1, 0.6, smoothstep(5, 18, away));
                    // The tread, in the direction the tyre rolled.
                    half4 print = SAMPLE_TEXTURE2D_GRAD(_Print, sampler_Print, (i.uv * _PatchCells.xy - 0.5) / (_PatchCells.xy - 1), tx, ty);
                    half2 lug = (print.rg * 2 - 1) * print.a * (1 - steep * 0.8);
                    rough += (lug.x * _PatchTurn.xy + lug.y * _PatchTurn.zw) * 2.6;
                    crumbs += (print.b - 0.5) * 0.032 * print.a * (1 - steep * 0.8); // lugs press 1.9 cm deep

                    // Water stands where the ground is lower than its level; the edge follows every crumb.
                    half depth = shape.g - (shape.r + crumbs * lerp(1, 0.6, _OnRoad));
                    water = smoothstep(0.000, 0.004, depth) * saturate(shape.a * 3 - 1.2);
                    silt = saturate(depth * lerp(28, 70, _OnRoad));
                    half damp = smoothstep(-0.035, 0.0, depth);
                    wet = saturate(0.42 + 0.45 * pressed + 0.6 * damp - bank * (0.25 + 0.5 * large.b));
                    // Skin of the clods dries first and gets light; between them it stays dark.
                    large_ = saturate(large.b * 2 - 0.4);
                    half gap = lerp(1, large.a * lerp(1, small.a, 0.6), 0.25 + 0.75 * broken);
                    half3 color = Deepen(mud, 0.09) * half3(0.86, 0.82, 0.87) * lerp(0.80, 1.22, saturate(large.b * 0.8 + bank * 0.3)) * lerp(0.52, 1, gap);
                    // Churned mud is one dark mass with lumps in it: the photo of drying mud, seen flat along the road, makes streaks.
                    color = lerp(color, half3(0.080, 0.059, 0.042) * (0.25 + 1.30 * large.b) * (0.45 + 1.1 * small.b) * lerp(0.62, 1, gap), _OnRoad * 0.82);
                    // Water and shade stay in the hollows that the lugs leave.
                    color = lerp(color, half3(0.048, 0.037, 0.028), rutFloor * 0.55); // pressed smooth, one tone
                    color *= lerp(1, 0.30 + 0.95 * print.b, print.a * (1 - steep * 0.8));
                    color *= lerp(1, 0.50, wet) * lerp(1, 0.66, _OnRoad); // in the shade of a forest it never dries
                    half3 normal = n + half3(rough.x, 0, rough.y);
                    half open = saturate(1 + min(0, shape.r) * 2.3) * lerp(0.45, 1, gap) * lerp(1, 0.75, steep * pressed);
                    g.albedo = lerp(g.albedo, color, amount);
                    g.normal = normalize(lerp(g.normal, normal, amount));
                    if (_TrialForest.y > 0.5) open *= 1 - 0.36 * SAMPLE_TEXTURE2D_LOD(_TrialMore, sampler_TrialMap, (p.xz - _TrialMapPlace.xy) * _TrialMapPlace.zw, 0).g;
                    g.open = lerp(g.open, open, amount);
                    g.wet = lerp(g.wet, wet, amount);
                    water *= amount;
                }

                half3 sun = _MainLightColor.rgb * SunAt(p), view = GetWorldSpaceNormalizeViewDir(p), toSun = _MainLightPosition.xyz, middle = normalize(view + toSun);
                half open = g.open * UnderTruck(p);
                half3 result = g.albedo * (sun * saturate(dot(g.normal, toSun)) + (SoftLight(g.normal, p) * 1.3 + 0.02) * open);
                // Wet mud shines dully, more on what is smooth.
                half film = smoothstep(0.35, 0.95, g.wet), edge = 0.03 + 0.42 * pow(1 - saturate(dot(g.normal, view)), 5);
                half shine = saturate(dot(g.normal, middle));
                shine *= shine; shine *= shine; shine *= shine; shine *= shine; shine *= shine;
                UNITY_BRANCH
                if (film > 0.02 && water < 0.98)
                {
                    half3 around = SAMPLE_TEXTURECUBE_LOD(_Mirror, sampler_Mirror, reflect(-view, normalize(lerp(n, g.normal, 0.6))), 3.5).rgb;
                    result = lerp(result, result * (1 - edge) + around * edge * open * lerp(1, 0.35, _OnRoad), film) + sun * (shine * film * lerp(0.14, 0.03, _OnRoad) * large_);
                }
                UNITY_BRANCH
                if (water > 0.01)
                {
                    // Brown water with silt in it: one looks a little way in, the rest is the surroundings on its surface.
                    half2 stir = SAMPLE_TEXTURE2D_GRAD(_TrialCrumbs, sampler_TrialCrumbs, lUv * 0.55, lx * 0.55 + 0.02, ly * 0.55 + 0.02).rg * 2 - 1;
                    half3 level = normalize(half3(stir.x * 0.05, 1, stir.y * 0.05));
                    half3 in_ = lerp(result * 0.62, half3(0.060, 0.047, 0.033) * lerp(1, 0.55, _OnRoad) * (sun * saturate(toSun.y) + SoftLight(level, p) * open), silt * 0.92);
                    in_ *= lerp(0.86 + 0.28 * large_, 1, _OnRoad);
                    half skin = 0.03 + 0.97 * pow(1 - saturate(dot(level, view)), 4);
                    half3 mirror = SAMPLE_TEXTURECUBE_LOD(_Mirror, sampler_Mirror, reflect(-view, level), 0).rgb * lerp(0.45, 1, lerp(open, 0.9, _OnRoad)); // the cracks below do not show on the water of a road
                    half glint = saturate(dot(level, middle));
                    glint = pow(glint, 600) * 6;
                    result = lerp(result, in_ * (1 - skin) + mirror * skin + sun * glint, water);
                }
                return half4(result * i.air.a + i.air.rgb, 1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
    }
}
