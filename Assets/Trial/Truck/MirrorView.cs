using System.Collections.Generic;
using Offroad.Core;
using UnityEngine;

namespace Offroad.Trial
{
    /// <summary>
    /// Trial: what the mirrors of the cab show. No second camera, which is dear and planned as a setting only: the sky that all paint reflects, and below it the outline of what really stands behind the truck,
    /// land and trees, in eight ways on each side. Coarse, but a bank beside the road is a bank in the mirror (Shaders/TrialMirror.hlsl). Reads the land and the trees that are drawn, one way in each picture, only
    /// while somebody sits in the cab.
    /// </summary>
    public static class MirrorView
    {
        public const int Ways = 8;
        /// <summary>Degrees from straight back to the side: the first way, and from one to the next. As in the shader.</summary>
        private const float First = 5f, Step = 7f;
        private const float Reach = 70f; // m, for trees
        private static readonly float[] Far = { 2f, 3.5f, 5.5f, 8f, 12f, 18f, 28f, 45f, 75f }; // m
        private static readonly int LandId = Shader.PropertyToID("_MirrorLand"), BackId = Shader.PropertyToID("_MirrorBack");
        /// <summary>Trees are asked at so many places across a way and its neighbours, 2 degrees from one to the next, and no tree counts as steeper than this: one that stands close is not a tower.</summary>
        private const int Across = 7;
        private const float Steepest = 0.6f;
        // For each way: how steeply one looks up to the edge of the land and to the trees, share of road (below 0: snow), how far away that edge is.
        // The trees are their mean height with the gaps between them, and evened out between the ways: eight ways cannot tell single trees, and as single points they looked like a curtain.
        private static readonly Vector4[] _seen = new Vector4[Ways * 2], _shown = new Vector4[Ways * 2];
        private static readonly float[] _tops = new float[Across];
        private static readonly List<Crown> _trees = new List<Crown>(64);
        private static Vector3 _asked = Vector3.positiveInfinity;
        private static float _until;
        private static Land _land;
        private static RouteGuide _guide;
        private static int _next;
        private static bool _on;

        public static void Off()
        {
            if (_on) Shader.SetGlobalVector(BackId, Vector4.zero);
            _on = false;
        }

        /// <param name="near">Whether somebody is near enough to read the mirrors.</param>
        public static void Follow(Transform truck, bool near)
        {
            if (!near) { Off(); return; }
            Vector3 at = truck.position, back = -truck.forward;
            back.y = 0f;
            if (back.sqrMagnitude < 0.01f) { Off(); return; } // on its nose
            back.Normalize();
            if (Time.unscaledTime > _until || (at - _asked).sqrMagnitude > 12f * 12f)
            {
                (_until, _asked) = (Time.unscaledTime + 4f, at);
                if (_guide == null) _guide = Object.FindFirstObjectByType<RouteGuide>();
                _land = _guide != null ? _guide.land : null;
                Crowns.Near(at, Reach, _trees);
            }
            if (_land == null) { Off(); return; }
            for (int n = 0; n < (_on ? 1 : Ways * 2); n++) { Look(truck, back, _next); _next = (_next + 1) % (Ways * 2); }
            _on = true;
            for (int n = 0; n < Ways * 2; n++)
            {
                int side = n / Ways * Ways;
                float trees = 0f;
                for (int k = -2; k <= 2; k++) trees += _seen[side + Mathf.Clamp(n - side + k, 0, Ways - 1)].y * (3 - Mathf.Abs(k)) / 9f;
                _shown[n] = new Vector4(_seen[n].x, trees, _seen[n].z, _seen[n].w);
            }
            Shader.SetGlobalVectorArray(LandId, _shown);
            Shader.SetGlobalVector(BackId, new Vector4(back.x, back.z, 1f, 0f));
        }

        private static void Look(Transform truck, Vector3 back, int number)
        {
            float side = number < Ways ? -1f : 1f, turn = (First + number % Ways * Step) * Mathf.Deg2Rad;
            Vector3 eye = truck.TransformPoint(new Vector3(side * 1.387f, 1.80f, 1.84f)), right = new Vector3(-back.z, 0f, back.x), way = back * Mathf.Cos(turn) + right * (side * Mathf.Sin(turn));
            float edge = -2f, edgeAt = 1f, road = 0f;
            foreach (float far in Far)
            {
                Vector3 p = eye + way * far;
                Place place = _land.At(p.x, p.z);
                float up = (place.Height - eye.y) / far;
                if (up > edge) (edge, edgeAt) = (up, far);
                if (far == 8f) road = place.Height > Land.SnowFrom(p.x, p.z) ? -1f : place.Road;
            }
            for (int k = 0; k < Across; k++) _tops[k] = edge;
            foreach (Crown tree in _trees)
            {
                float x = tree.Foot.x - eye.x, z = tree.Foot.z - eye.z, along = x * way.x + z * way.z, aside = x * way.z - z * way.x;
                if (along < 1.5f || Mathf.Abs(aside) > tree.Radius + along * 0.11f) continue;
                for (int k = 0; k < Across; k++)
                {
                    float off = Mathf.Abs(aside - along * 0.035f * (k - Across / 2));
                    if (off < tree.Radius) _tops[k] = Mathf.Max(_tops[k], Mathf.Min(Steepest, (tree.Foot.y + tree.High - (tree.High - tree.Low) * off / tree.Radius - eye.y) / along));
                }
            }
            float tops = 0f;
            for (int k = 0; k < Across; k++) tops += _tops[k] / Across;
            _seen[number] = new Vector4(edge, tops, road, edgeAt);
        }
    }
}
