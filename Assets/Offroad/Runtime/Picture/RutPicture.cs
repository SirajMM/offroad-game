using Offroad.Core;
using UnityEngine;

namespace Offroad
{
    /// <summary>
    /// Shows the ruts that the wheels leave on the routes, around the truck. A picture of 51 m a side holds the depth of every cell and wraps round: driving on, only pieces that
    /// are new or changed are written, and the ground shader reads it by place. It only reads the ruts.
    /// </summary>
    public class RutPicture : MonoBehaviour
    {
        private const int Cells = 1024, Across = Cells / RutStore.Side; // cells and pieces along the picture
        private const int LookedAt = 128;   // pieces looked at in one frame, besides those under the wheels
        private const int MostWritten = 24; // in one frame
        private static readonly int Depth = Shader.PropertyToID("_RutDepth"), Place = Shader.PropertyToID("_RutPlace");

        public TruckController truck;
        public RutStore ruts;

        private Texture2D _picture;
        private Texture2D[] _stage;         // one for each piece written in a frame, so none is changed while it is still being copied
        private ushort[] _half, _cells;     // depth in mm as the picture keeps it
        private int[] _x, _z, _stamp;       // which piece each part of the picture shows, and how it was then
        private int _next, _written, _atX, _atZ, _hidden;

        /// <summary>For the tests: counts the pictures in which a part near the truck showed the ruts of another place. Null when nobody asks.</summary>
        public int? Wrong;

        private bool Right
        {
            get
            {
                if (_hidden > 0) return true;
                Vector3 middle = truck.transform.position;
                for (float x = -22.4f; x <= 22.4f; x += 1.6f)
                for (float z = -22.4f; z <= 22.4f; z += 1.6f)
                {
                    if (x * x + z * z > 22.4f * 22.4f) continue;
                    int px = Mathf.FloorToInt((middle.x + x) / 1.6f), pz = Mathf.FloorToInt((middle.z + z) / 1.6f), slot = (pz & (Across - 1)) * Across + (px & (Across - 1));
                    if ((_x[slot] != px || _z[slot] != pz) && _stamp[slot] != 0) return false;
                }
                return true;
            }
        }

        /// <summary>Pieces written so far, for the tests.</summary>
        public int Written { get; private set; }

        private void OnEnable()
        {
            _hidden = Across * Across;
            if (_picture == null && !Make()) { enabled = false; return; }
            Shader.SetGlobalTexture(Depth, _picture);
        }

        private void OnDisable() => Shader.SetGlobalVector(Place, Vector4.zero);

        private bool Make()
        {
            if (!SystemInfo.SupportsTextureFormat(TextureFormat.RHalf) || SystemInfo.copyTextureSupport == UnityEngine.Rendering.CopyTextureSupport.None) return false;
            _picture = new Texture2D(Cells, Cells, TextureFormat.RHalf, false, true) { name = "Ruts", wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear };
            _picture.SetPixelData(new ushort[Cells * Cells], 0);
            _picture.Apply(false, true);
            _stage = new Texture2D[MostWritten];
            for (int i = 0; i < _stage.Length; i++) _stage[i] = new Texture2D(RutStore.Side, RutStore.Side, TextureFormat.RHalf, false, true) { name = "Rut piece" };
            _cells = new ushort[RutStore.Side * RutStore.Side];
            _half = new ushort[2001];
            for (int i = 0; i < _half.Length; i++) _half[i] = Mathf.FloatToHalf(i * 0.001f);
            (_x, _z, _stamp) = (new int[Across * Across], new int[Across * Across], new int[Across * Across]);
            return true;
        }

        private void LateUpdate()
        {
            if (ruts == null || truck == null) return;
            Vector3 middle = truck.transform.position;
            const float side = RutStore.Side * 0.05f;
            int px = Mathf.FloorToInt(middle.x / side), pz = Mathf.FloorToInt(middle.z / side);
            _written = 0;
            // Set down somewhere else, all parts of the picture are of another place: hidden until each was looked at.
            if (Mathf.Abs(px - _atX) > 4 || Mathf.Abs(pz - _atZ) > 4) _hidden = Across * Across;
            else
            {
                // The parts that come in at the edge are looked at first, so that a quick truck never drives towards tracks of 51 m ago.
                for (; _atX != px; _atX += System.Math.Sign(px - _atX)) for (int z = 0; z < Across; z++) Look(px > _atX ? _atX + Across / 2 : _atX - Across / 2 - 1, pz - Across / 2 + z);
                for (; _atZ != pz; _atZ += System.Math.Sign(pz - _atZ)) for (int x = 0; x < Across; x++) Look(px - Across / 2 + x, pz > _atZ ? _atZ + Across / 2 : _atZ - Across / 2 - 1);
                if (_written >= MostWritten) _hidden = Across * Across; // more came in than one frame may write
            }
            (_atX, _atZ) = (px, pz);
            for (int i = 0; i < truck.WheelCount; i++)
            {
                if (!truck.TryGetContact(i, out Vector3 at, out _, out _)) continue;
                int x = Mathf.FloorToInt((at.x - 0.5f * side) / side), z = Mathf.FloorToInt((at.z - 0.5f * side) / side);
                for (int k = 0; k < 4; k++) Look(x + (k & 1), z + (k >> 1));
            }
            for (int n = 0; n < LookedAt && _written < MostWritten; n++)
            {
                _next = (_next + 1) % (Across * Across);
                // One part of the picture after the other, whatever piece it stands for now: counted from the truck, a piece could be passed over while it drives.
                int left = px - Across / 2, low = pz - Across / 2;
                Look(left + ((_next % Across - left) & (Across - 1)), low + ((_next / Across - low) & (Across - 1)));
                if (_written < MostWritten) _hidden--;
            }
            // Fades out before the edge, where parts of the picture may still show what is 51 m away.
            Shader.SetGlobalVector(Place, new Vector4(middle.x, middle.z, 23f, _hidden > 0 ? 0f : 1f));
            if (Wrong != null && !Right) Wrong++;
        }

        private void Look(int px, int pz)
        {
            const int mask = Across - 1;
            int slot = (pz & mask) * Across + (px & mask), stamp = ruts.Stamp(px, pz);
            bool same = _x[slot] == px && _z[slot] == pz;
            if ((same && _stamp[slot] == stamp) || _written >= MostWritten) return;
            bool empty = _stamp[slot] == 0 && stamp == 0; // whole ground before and after
            (_x[slot], _z[slot], _stamp[slot]) = (px, pz, stamp);
            if (empty) return;
            for (int z = 0, i = 0; z < RutStore.Side; z++)
            for (int x = 0; x < RutStore.Side; x++, i++) _cells[i] = stamp == 0 ? (ushort)0 : _half[Mathf.Clamp(ruts.At(px * RutStore.Side + x, pz * RutStore.Side + z), 0, 2000)];
            Texture2D stage = _stage[_written++];
            stage.SetPixelData(_cells, 0);
            stage.Apply(false);
            Graphics.CopyTexture(stage, 0, 0, 0, 0, RutStore.Side, RutStore.Side, _picture, 0, 0, (px & mask) * RutStore.Side, (pz & mask) * RutStore.Side);
            Written++;
        }

        private void OnDestroy()
        {
            if (_picture == null) return;
            Destroy(_picture);
            foreach (Texture2D stage in _stage) Destroy(stage);
        }
    }
}
