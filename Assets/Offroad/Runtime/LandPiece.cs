using UnityEngine;

namespace Offroad
{
    /// <summary>
    /// The heights of one piece of the land, kept beside its mesh. A wheel asks for hundreds of heights in a step; looked up here they are the same ground
    /// that is seen and that carries everything else, without a ray for each.
    /// </summary>
    public class LandPiece : MonoBehaviour
    {
        private Vector3[] _points;
        private int[] _firstOfSquare; // where the two triangles of a square begin, -1 where the land leaves room for other ground
        private int[] _triangles;
        private float _x, _z, _step;
        private int _squares;

        public void Keep(Vector3[] points, int[] triangles, int squares, float step)
        {
            (_points, _triangles, _squares, _step) = (points, triangles, squares, step);
            Vector3 at = transform.position;
            (_x, _z) = (at.x, at.z);
            _firstOfSquare = new int[squares * squares];
            for (int i = 0; i < _firstOfSquare.Length; i++) _firstOfSquare[i] = -1;
            // The first corner of a pair is the near left one of its square.
            for (int t = 0; t < triangles.Length; t += 6) _firstOfSquare[triangles[t] / (squares + 1) * squares + triangles[t] % (squares + 1)] = t;
        }

        /// <returns>False beside the piece or where it has a hole.</returns>
        public bool Height(float x, float z, out float height)
        {
            height = 0f;
            float fx = (x - _x) / _step, fz = (z - _z) / _step;
            if (!(fx >= 0f && fz >= 0f && fx <= _squares && fz <= _squares)) return false;
            int ix = Mathf.Min((int)fx, _squares - 1), iz = Mathf.Min((int)fz, _squares - 1), t = _firstOfSquare[iz * _squares + ix];
            if (t < 0) return false;
            fx -= ix;
            fz -= iz;
            int i = iz * (_squares + 1) + ix;
            float a = _points[i].y, b = _points[i + 1].y, c = _points[i + _squares + 1].y, d = _points[i + _squares + 2].y;
            bool upward = _triangles[t + 2] == i + _squares + 2; // cut from the near left corner to the far right one
            if (upward) height = fx > fz ? a + (b - a) * fx + (d - b) * fz : a + (c - a) * fz + (d - c) * fx;
            else height = fx + fz < 1f ? a + (b - a) * fx + (c - a) * fz : d + (c - d) * (1f - fx) + (b - d) * (1f - fz);
            return true;
        }
    }
}
