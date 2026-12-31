using System.Collections.Generic;
using UnityEngine;

namespace Offroad
{
    /// <summary>
    /// The heights of one piece of the land, kept beside its mesh. A wheel asks for hundreds of heights in a step; looked up here they are the same ground
    /// that is seen and that carries everything else, without a ray for each. Only the tyres on trial ask. So a piece copies its heights from its mesh
    /// when it is asked for the first time, and land that no such tyre comes near costs nothing.
    /// </summary>
    public class LandPiece : MonoBehaviour
    {
        private const byte Hole = 0, Upward = 1, Downward = 2; // a square: no ground, or cut from its near left corner, or from its far left one
        // For reading a mesh, so that only what stays is made anew.
        private static readonly List<Vector3> Points = new List<Vector3>();
        private static readonly List<int> Corners = new List<int>();

        private Mesh _mesh;
        private float[] _heights;
        private byte[] _cuts;
        private float _x, _z, _step;
        private int _squares;

        /// <summary>What its heights take in memory now, bytes. Nothing until a wheel asked.</summary>
        public int Held => _heights == null ? 0 : _heights.Length * 4 + _cuts.Length;

        /// <param name="mesh">A grid of squares, with their triangles in pairs.</param>
        /// <param name="step">Side of a square, m.</param>
        public void Of(Mesh mesh, int squares, float step)
        {
            (_mesh, _squares, _step) = (mesh, squares, step);
            Vector3 at = transform.position;
            (_x, _z) = (at.x, at.z);
        }

        private void Keep()
        {
            _mesh.GetVertices(Points);
            _mesh.GetTriangles(Corners, 0);
            _heights = new float[Points.Count];
            _cuts = new byte[_squares * _squares];
            for (int i = 0; i < _heights.Length; i++) _heights[i] = Points[i].y;
            // The first corner of a pair is the near left one of its square; the third is the far right one when it is cut towards that.
            for (int t = 0; t < Corners.Count; t += 6)
            {
                int i = Corners[t];
                _cuts[i / (_squares + 1) * _squares + i % (_squares + 1)] = Corners[t + 2] == i + _squares + 2 ? Upward : Downward;
            }
        }

        /// <returns>False beside the piece or where it has a hole.</returns>
        public bool Height(float x, float z, out float height)
        {
            height = 0f;
            float fx = (x - _x) / _step, fz = (z - _z) / _step;
            if (!(fx >= 0f && fz >= 0f && fx <= _squares && fz <= _squares)) return false;
            if (_heights == null) Keep();
            int ix = Mathf.Min((int)fx, _squares - 1), iz = Mathf.Min((int)fz, _squares - 1);
            byte cut = _cuts[iz * _squares + ix];
            if (cut == Hole) return false;
            fx -= ix;
            fz -= iz;
            int i = iz * (_squares + 1) + ix;
            float a = _heights[i], b = _heights[i + 1], c = _heights[i + _squares + 1], d = _heights[i + _squares + 2];
            if (cut == Upward) height = fx > fz ? a + (b - a) * fx + (d - b) * fz : a + (c - a) * fz + (d - c) * fx;
            else height = fx + fz < 1f ? a + (b - a) * fx + (c - a) * fz : d + (c - d) * (1f - fx) + (b - d) * (1f - fz);
            return true;
        }
    }
}
