using System;
using System.Collections.Generic;
using Offroad.Core;
using UnityEngine;

namespace Offroad.Trial
{
    [Flags]
    public enum GroundPart
    {
        None = 0, Cover = 1, Mud = 2, Air = 4, Rocks = 8, Firs = 16, Land = 32,
        /// <summary>What covers the ground beside the road: undergrowth, dead wood, roots, moss, litter, stones.</summary>
        Floor = 64,
        /// <summary>Spruces of several kinds and ages in the place of the firs.</summary>
        Trees = 128,
        /// <summary>Edge, tracks, loose stones and water of the roads. Needs the new land and shows it.</summary>
        Road = 256,
        /// <summary>Less light below trees and at the foot of things, and damp air between the trees. Needs the new land and shows it.</summary>
        Shade = 512,
        /// <summary>Huts, trunks, drums, crates and boards of the loading places.</summary>
        Places = 1024,
        All = 2047
    }

    /// <summary>
    /// Trial, never merged: a richer look of ground and forest, laid over the finished scene from outside. Each part can be shown alone.
    /// Nothing starts by itself; without <see cref="Begin"/> the game is the one of today. It reads the simulation and never writes to it.
    /// </summary>
    [DefaultExecutionOrder(1000)] // after the camera has moved
    public class GroundLook : MonoBehaviour
    {
        private static readonly int AirId = Shader.PropertyToID("_TrialAir"), TruckId = Shader.PropertyToID("_TrialTruck"), TruckWayId = Shader.PropertyToID("_TrialTruckWay"), ForestId = Shader.PropertyToID("_TrialForest"), MistId = Shader.PropertyToID("_TrialMist"), WheelsId = Shader.PropertyToID("_TrialWheels");

        private TruckController _truck;
        private TrackLook _look;
        private Camera _view;
        private GroundMap _map;
        private GroundCover _cover;
        private ForestFloor _floor;
        private Grove _grove;
        private Land _hills;
        private float _mist;
        private RockShapes _rocks;
        private Stands _stands;
        private PlaceLook _places;
        private readonly List<MeshRenderer> _boulders = new List<MeshRenderer>();
        private readonly List<MudSkin> _muds = new List<MudSkin>();
        private Scatter _clods;
        private readonly List<int> _mudSeen = new List<int>();
        private readonly List<(Renderer Part, Material Today, Material New)> _land = new List<(Renderer, Material, Material)>(), _trees = new List<(Renderer, Material, Material)>();
        private readonly List<ReflectionProbe> _mirrors = new List<ReflectionProbe>();
        private Material _needles, _trunk, _depth;
        private readonly Vector4[] _wheels = new Vector4[6];
        private readonly Vector3[] _before = new Vector3[6];
        private readonly bool[] _rolling = new bool[6];
        private readonly float[] _rolled = new float[6];
        private int _mirrored;
        private float _fogDensity;
        private Color _fogColor, _haze;

        public GroundPart Shown { get; private set; }

        /// <summary>False while something near the camera is still being put in place.</summary>
        public bool Ready { get; private set; }

        public string Told { get; private set; }
        public IReadOnlyList<MudSkin> Muds => _muds;

        /// <summary>Things on the ground that are drawn now, and their triangles.</summary>
        public (int Pieces, long Triangles) Count
        {
            get
            {
                int pieces = 0;
                long triangles = 0;
                void Add(Scatter s, GroundPart part) { if (s == null || (Shown & part) == 0) return; pieces += s.Drawn; triangles += s.Triangles; }
                Add(_clods, GroundPart.Mud);
                Add(_rocks?.Debris, GroundPart.Rocks);
                Add(_floor?.Floor, GroundPart.Floor | GroundPart.Cover);
                Add(_floor?.Roads, GroundPart.Road);
                if (_grove != null && Has(GroundPart.Trees)) { pieces += _grove.Drawn; triangles += _grove.Triangles; }
                Plane[] planes = GeometryUtility.CalculateFrustumPlanes(_view);
                foreach (MeshRenderer b in _boulders)
                    if (b.enabled && GeometryUtility.TestPlanesAABB(planes, b.bounds)) { pieces++; triangles += b.GetComponent<MeshFilter>().sharedMesh.GetIndexCount(0) / 3; }
                return (pieces, triangles);
            }
        }

        /// <summary>What the plants are made of in the last picture.</summary>
        public string Tell() => "plants" + _floor?.Floor.Tell() + " roads" + _floor?.Roads.Tell() + " trees" + _grove?.Tell();

        public Scatter Plants => _floor?.Floor;

        public static GroundLook Begin(TruckController truck, Land land, Jobs jobs, TrackLook look)
        {
            var all = new GameObject("Trial: ground look").AddComponent<GroundLook>();
            all.Prepare(truck, land, jobs, look);
            return all;
        }

        private static Material Make(string shader)
        {
            var found = TrialParts.Find<Shader>(shader);
            if (found == null || !found.isSupported) Debug.LogError("Trial: shader " + shader + " is missing or does not work here");
            return new Material(found);
        }

        private void Prepare(TruckController truck, Land land, Jobs jobs, TrackLook look)
        {
            float start = Time.realtimeSinceStartup;
            _truck = truck;
            _look = look;
            _hills = land;
            _view = Camera.main;

            var firs = new List<LODGroup>();
            var trees = new List<Vector3>();
            foreach (LODGroup tree in FindObjectsByType<LODGroup>(FindObjectsSortMode.InstanceID))
            {
                if (tree.name != "Fir") continue;
                firs.Add(tree);
                trees.Add(new Vector3(tree.transform.position.x, tree.transform.position.z, tree.transform.localScale.x));
            }
            var stones = new List<Vector3>();
            foreach (MeshRenderer r in FindObjectsByType<MeshRenderer>(FindObjectsSortMode.InstanceID))
                if (r.name == "Rock") stones.Add(new Vector3(r.bounds.center.x, r.bounds.center.z, r.bounds.extents.x));
            _stands = new Stands(land, trees, stones);
            // Ground, shade and undergrowth go by all trees that are seen.
            var seen = new List<Vector3>(trees);
            foreach (Stands.Tree t in _stands.Trees) seen.Add(new Vector3(t.At.x, t.At.z, t.Size));
            // Huts, stacks and crates on the field: boxes that wheels and winch find as rock.
            var walls = new List<BoxCollider>();
            foreach (SurfaceZone zone in FindObjectsByType<SurfaceZone>(FindObjectsSortMode.InstanceID))
                if (zone.surface.Equals(land.Grounds.Rock) && zone.TryGetComponent(out BoxCollider box) && box.bounds.size.y > 0.5f) walls.Add(box);
            _map = new GroundMap(land, jobs, seen, walls);
            float mapped = Time.realtimeSinceStartup;
            Shader.SetGlobalTexture("_TrialMap", _map.Picture);
            Shader.SetGlobalVector("_TrialMapPlace", _map.Place);
            Shader.SetGlobalTexture("_TrialMore", _map.More);
            Shader.SetGlobalTexture("_TrialEnds", _map.Ends);
            Shader.SetGlobalTexture("_TrialSnow", _map.Snow);
            Shader.SetGlobalVector("_TrialSnowRange", GroundMap.SnowRange);
            Shader.SetGlobalVector("_TrialEndsPlace", _map.EndsPlace);
            Shader.SetGlobalTexture("_TrialBroad", GroundPictures.Broad(512));
            Shader.SetGlobalTexture("_TrialCrumbs", GroundPictures.Crumbs(512));
            float painted = Time.realtimeSinceStartup;
            SoftLight();
            Sky();

            Material plant = Make("TrialCover"), stone = Make("TrialCover"), clod = Make("TrialCover");
            stone.EnableKeyword("_STONE");
            stone.SetTexture("_Grain", look.rock.GetTexture("_AlbedoA"));
            stone.SetColor("_Tint", new Color(0.50f, 0.47f, 0.43f).gamma);
            clod.EnableKeyword("_STONE");
            clod.SetTexture("_Grain", look.mud.GetTexture("_MudAlbedo"));
            clod.SetColor("_Tint", new Color(0.86f, 0.62f, 0.43f).gamma);
            clod.SetFloat("_Smooth", 0.35f);
            // Wood, moss and the stones of the forest: the same shader, each with a picture that is there already.
            Material Textured(Material from, string picture, Color tint, float own, float mossy)
            {
                Material m = Make("TrialCover");
                m.EnableKeyword("_STONE");
                m.SetTexture("_Grain", from.GetTexture(picture));
                m.SetColor("_Tint", tint.gamma);
                m.SetFloat("_Own", own);
                m.SetFloat("_Moss", mossy);
                return m;
            }
            Material shade = Make("TrialShade");
            string floorTold = "";
            if (Scatter.Possible)
            {
                _cover = new GroundCover(land, _map, plant, stone);
                float laid = Time.realtimeSinceStartup;
                _floor = new ForestFloor(land, _map, _cover, trees, _stands, plant, Textured(look.rock, "_AlbedoA", new Color(0.40f, 0.385f, 0.35f), 0f, 0.75f), Textured(look.trunk, "_BaseMap", new Color(0.62f, 0.54f, 0.46f), 1f, 0.62f),
                    Textured(look.land, "_AlbedoB", new Color(0.55f, 0.62f, 0.25f), 1f, 1f), Textured(look.rock, "_AlbedoA", new Color(0.40f, 0.34f, 0.28f), 1f, 0f), shade);
                float planted = Time.realtimeSinceStartup;
                _grove = new Grove(firs, _stands.Trees, land, look, Make);
                floorTold = $"; shapes of the floor {(planted - laid) * 1000f:0} ms, {_floor.Safe} places for a stump between trunks; grove {(Time.realtimeSinceStartup - planted) * 1000f:0} ms: {_grove.Told}; {_stands.Told}";
            }

            // Land and field.
            Material field = Make("TrialLand"), hills = Make("TrialLand");
            foreach (Material m in new[] { field, hills }) Copy(look.land, m, "_AlbedoA", "_NormalA", "_AlbedoB", "_NormalB", "_RockAlbedo", "_RockNormal");
            hills.EnableKeyword("_LAND");
            foreach (MeshRenderer r in FindObjectsByType<MeshRenderer>(FindObjectsSortMode.InstanceID))
                if (r.sharedMaterial == look.ground && (r.name == "Ground" || r.name == "Mound")) _land.Add((r, look.ground, field));
                else if (r.sharedMaterial == look.land) _land.Add((r, look.land, hills));

            // Firs.
            _needles = Make("TrialFir");
            _needles.SetTexture("_BaseMap", look.bough.GetTexture("_BaseMap"));
            _needles.SetColor("_BaseColor", look.bough.GetColor("_BaseColor"));
            _needles.SetFloat("_Cutoff", look.bough.GetFloat("_Cutoff"));
            _trunk = Make("TrialFir");
            _trunk.EnableKeyword("_WOOD");
            _trunk.SetTexture("_BaseMap", look.trunk.GetTexture("_BaseMap"));
            _trunk.SetColor("_BaseColor", look.trunk.GetColor("_BaseColor"));
            _trunk.SetVector("_Tiling", look.trunk.GetTextureScale("_BaseMap"));
            _trunk.SetFloat("_Cull", 2f);
            _trunk.renderQueue = 2000;
            foreach (LODGroup tree in firs)
                foreach (Renderer r in tree.GetComponentsInChildren<Renderer>(true))
                    _trees.Add((r, r.sharedMaterial, r.sharedMaterial == look.trunk ? _trunk : _needles));

            // Mud.
            Material mud = Make("TrialMud"), stamp = Make("TrialPrint");
            Copy(look.mud, mud, "_AlbedoA", "_NormalA", "_AlbedoB", "_NormalB", "_MudAlbedo", "_MudNormal");
            foreach (MudField f in FindObjectsByType<MudField>(FindObjectsSortMode.InstanceID)) { _muds.Add(new MudSkin(f, mud, stamp)); _mudSeen.Add(0); }
            if (Scatter.Possible)
                _clods = new Scatter(new[]
                {
                    new Scatter.Kind { Near = GroundShapes.Stone(31, 1, 0.7f, 0.8f), Far = GroundShapes.Stone(31, 0, 0.7f, 0.6f), Swap = 7f, End = 22f, Material = clod },
                    new Scatter.Kind { Near = GroundShapes.Stone(32, 1, 0.55f, 0.8f), Far = GroundShapes.Stone(32, 0, 0.55f, 0.6f), Swap = 7f, End = 22f, Material = clod },
                }, Clods);

            // Rocks.
            Material rock = Make("TrialRock");
            Copy(look.rock, rock, "_AlbedoA", "_NormalA");
            rock.SetFloat("_SizeA", look.rock.GetFloat("_SizeA"));
            rock.SetColor("_Tint", new Color(0.35f, 0.37f, 0.42f).gamma);
            float grown = Time.realtimeSinceStartup;
            if (Scatter.Possible) _rocks = new RockShapes(land, _map, look.rock, rock, stone, plant, shade);
            var mossy = new Material(rock);
            mossy.SetFloat("_Mossy", 1f);
            mossy.SetColor("_Tint", new Color(0.30f, 0.31f, 0.33f).gamma);
            foreach (Stands.Boulder b in _stands.Boulders) _boulders.Add(RockShapes.Boulder(transform, b, land, mossy));
            _places = new PlaceLook(transform, look, Make);
            _fogDensity = RenderSettings.fogDensity;
            _fogColor = RenderSettings.fogColor;
            float end = Time.realtimeSinceStartup;
            Told = $"prepared in {(end - start) * 1000f:0} ms: map of {trees.Count} trees and {_map.Ways} ways {(mapped - start) * 1000f:0}, pictures {(painted - mapped) * 1000f:0}, rocks and places {(end - grown) * 1000f:0}; {_rocks?.Told}{floorTold}; {_places.Told}";
        }

        private static void Copy(Material from, Material to, params string[] pictures)
        {
            foreach (string p in pictures) to.SetTexture(p, from.GetTexture(p));
            if (to.HasProperty("_Tint") && from.HasProperty("_Tint")) to.SetColor("_Tint", from.GetColor("_Tint"));
        }

        /// <summary>Clods lie on the banks that the wheels have thrown up. No top is more than 2 cm above the simulated ground.</summary>
        private void Clods(float x0, float z0, List<(int, Piece)> found)
        {
            foreach (MudSkin mud in _muds)
            {
                Bounds b = mud.Bounds;
                if (x0 > b.max.x || x0 + Scatter.Side < b.min.x || z0 > b.max.z || z0 + Scatter.Side < b.min.z) continue;
                const float step = 0.125f;
                for (int iz = 0; iz < 32; iz++)
                for (int ix = 0; ix < 32; ix++)
                {
                    unchecked
                    {
                        uint h = (uint)((Mathf.RoundToInt(x0) * 32 + ix) * 374761393 + (Mathf.RoundToInt(z0) * 32 + iz) * 668265263);
                        float R() { h = h * 1664525u + 1013904223u; uint r = (h ^ (h >> 15)) * 2246822519u; return ((r ^ (r >> 13)) & 0xffffffu) / 16777216f; }
                        float x = x0 + (ix + R()) * step, z = z0 + (iz + R()) * step, pick = R();
                        if (!mud.At(x, z, out Vector3 at, out float bank, out float under) || pick > bank * 1.5f - 0.12f || under > 0f) continue;
                        float size = Mathf.Lerp(0.025f, 0.11f, Mathf.Pow(R(), 2.2f)), flat = pick < 0.4f ? 0.7f : 0.55f;
                        at.y += Mathf.Min(0.012f, size * flat * 0.42f) - size * flat * 0.5f;
                        found.Add((flat > 0.6f ? 0 : 1, new Piece { At = at, Size = size, Turn = R() * 6.283f, LeanX = R() * 0.5f - 0.25f, LeanZ = R() * 0.5f - 0.25f, Look = Mathf.Floor(R() * 15.9f) + R() * 0.98f }));
                    }
                }
            }
        }

        /// <summary>
        /// The light of the shade: that of the scene, a good third stronger, because shade came out close to black, and what sunlit earth and grass throw back, warm, from below and from the sides. Only shaders of
        /// the trial read it; the truck and the ground of today keep the light of the scene.
        /// </summary>
        public static void SoftLight()
        {
            Light sun = RenderSettings.sun;
            // Half of what lies round a place is lit; dry earth and grass throw back about a tenth.
            Color back = sun.color.linear * (sun.intensity * Mathf.Max(0f, -sun.transform.forward.y) * 0.5f) * new Color(0.12f, 0.10f, 0.065f);
            Shader.SetGlobalVector("_TrialSky", (Vector4)(RenderSettings.ambientSkyColor.linear * 1.40f));
            Shader.SetGlobalVector("_TrialSides", (Vector4)(RenderSettings.ambientEquatorColor.linear * 1.35f + back * 0.7f));
            Shader.SetGlobalVector("_TrialGround", (Vector4)(RenderSettings.ambientGroundColor.linear * 1.2f + back));
        }

        /// <summary>The colour of the sky picture just above the horizon, all round, so that far hills fade into the very sky behind them.</summary>
        private void Sky()
        {
            Material sky = RenderSettings.skybox;
            var strip = new RenderTexture(64, 4, 0, RenderTextureFormat.ARGBHalf, RenderTextureReadWrite.Linear);
            Graphics.Blit(sky.GetTexture("_MainTex"), strip, new Vector2(1f, 5f / 180f), new Vector2(0f, 0.5f + 1.5f / 180f));
            RenderTexture.active = strip;
            var copy = new Texture2D(64, 4, TextureFormat.RGBAFloat, false, true);
            copy.ReadPixels(new Rect(0, 0, 64, 4), 0, 0);
            RenderTexture.active = null;
            Color middle = Color.clear, x = Color.clear, z = Color.clear;
            float turn = sky.GetFloat("_Rotation") * Mathf.Deg2Rad, bright = sky.GetFloat("_Exposure");
            for (int i = 0; i < 64; i++)
            for (int k = 0; k < 4; k++)
            {
                float way = (0.5f - (i + 0.5f) / 64f) * 2f * Mathf.PI + turn;
                Color c = copy.GetPixel(i, k) * (bright / 256f);
                middle += c;
                x += c * (2f * Mathf.Cos(way));
                z += c * (2f * Mathf.Sin(way));
            }
            _haze = middle;
            Shader.SetGlobalVector("_TrialHaze", middle);
            Shader.SetGlobalVector("_TrialHazeX", x);
            Shader.SetGlobalVector("_TrialHazeZ", z);
            Shader.SetGlobalVector("_TrialSunHaze", new Vector4(0.18f, 0.145f, 0.095f));
            Shader.SetGlobalVector("_TrialSunWay", -RenderSettings.sun.transform.forward);
            Shader.SetGlobalVector(AirId, Vector4.zero);
            strip.Release();
            Destroy(copy);
        }

        public void Show(GroundPart parts)
        {
            Shown = parts;
            bool air = Has(GroundPart.Air), firs = Has(GroundPart.Firs);
            bool road = Has(GroundPart.Road), shade = Has(GroundPart.Shade), grove = Has(GroundPart.Trees) && _grove != null;
            foreach ((Renderer r, Material today, Material fresh) in _land) r.sharedMaterial = Has(GroundPart.Land) || road || shade ? fresh : today;
            bool ground = Has(GroundPart.Land) || road || shade;
            DrawGround(ground ? GroundLast : 2000, ground);
            Shader.SetGlobalVector(ForestId, new Vector4(road ? 1f : 0f, shade ? 1f : 0f, Has(GroundPart.Floor) ? 1f : 0f, 0f));
            _mist = shade ? 0.0052f : 0f;
            if (_floor != null) { _floor.Shades = shade; _floor.Show(Has(GroundPart.Floor), Has(GroundPart.Cover)); }
            if (_rocks != null) _rocks.Shades = shade;
            // The haze needs a shader that knows it; without the new light it draws them as today.
            foreach ((Renderer r, Material today, Material fresh) in _trees)
            {
                r.sharedMaterial = air || firs ? fresh : today;
                r.forceRenderingOff = grove; // only not drawn; their bodies stay
            }
            _needles.SetFloat("_New", firs ? 1f : 0f);
            _trunk.SetFloat("_New", firs ? 1f : 0f);
            foreach (MudSkin mud in _muds) mud.Show(Has(GroundPart.Mud));
            _rocks?.Show(Has(GroundPart.Rocks));
            _places.Show(Has(GroundPart.Places));
            foreach (MeshRenderer b in _boulders) b.enabled = grove;
            if (Has(GroundPart.Mud) && _mirrors.Count == 0) Mirrors();
            // On the floor of the valley a sixth of the light is lost in 100 m, on the hills a twentieth.
            Shader.SetGlobalVector(AirId, new Vector4(0.0019f, 0f, 1f / 45f, air ? 1f : 0f));
            // Logs, crates and huts keep Unity's own shader, whose fog knows only distance: brought as near as it gets.
            RenderSettings.fogDensity = air ? 0.0026f : _fogDensity;
            RenderSettings.fogColor = air ? _haze.gamma : _fogColor;
            Ready = false;
        }

        /// <summary>
        /// The ground is drawn after truck, plants and trees, because a point of it costs more than one of any of them: what they cover is then not worked out.
        /// Before the dark rounds below things (2470), which are laid over it. How far away it is, is drawn before everything, so that it still hides what is behind
        /// it. Changes no picture; the test "order" compares the ways.
        /// </summary>
        public const int GroundLast = 2460;

        /// <summary>For the test that compares both ways.</summary>
        public void DrawGround(int queue, bool depthFirst = false)
        {
            // A second material on a mesh of one part draws that part again.
            if (depthFirst && _depth == null) _depth = Make("TrialGroundDepth");
            foreach ((Renderer r, Material _, Material _) in _land) r.sharedMaterials = depthFirst ? new[] { r.sharedMaterial, _depth } : new[] { r.sharedMaterial };
            foreach ((Renderer _, Material today, Material fresh) in _land) fresh.renderQueue = queue;
            foreach (MudSkin mud in _muds) mud.Queue(queue);
        }

        /// <summary>Adds the trees and boulders that are drawn round a place. False when the trees are those of today.</summary>
        internal bool Near(Vector3 place, float reach, List<Crown> into)
        {
            if (!Has(GroundPart.Trees) || _grove == null) return false;
            _grove.Near(place, reach, into);
            Plants?.Near(place, Mathf.Min(reach, 14f), into); // young firs near the truck
            foreach (Stands.Boulder b in _stands.Boulders) if (Crown.Close(b.At, place, reach)) into.Add(new Crown { Foot = b.At + Vector3.down * b.Size, Radius = b.Size * 0.75f, Low = 0f, High = b.Size * 1.8f });
            return true;
        }

        private bool Has(GroundPart part) => (Shown & part) != 0;

        /// <summary>What stands round each patch of mud, drawn once, for its water to show.</summary>
        private void Mirrors()
        {
            _mirrored = Time.frameCount;
            foreach (MudSkin mud in _muds)
            {
                var probe = new GameObject("Trial: mirror").AddComponent<ReflectionProbe>();
                probe.transform.SetParent(transform, false);
                probe.transform.position = mud.Bounds.center + Vector3.up * 1.3f;
                probe.mode = UnityEngine.Rendering.ReflectionProbeMode.Realtime;
                probe.refreshMode = UnityEngine.Rendering.ReflectionProbeRefreshMode.ViaScripting;
                probe.cullingMask = ~(1 << 2); // without the truck
                probe.resolution = 128;
                probe.farClipPlane = 600f;
                probe.importance = 10;
                probe.size = Vector3.one * 0.01f; // for this mud only, not for what else stands near
                probe.RenderProbe();
                _mirrors.Add(probe);
            }
        }

        /// <summary>Draws them anew, once, after the light has changed.</summary>
        public void MirrorsAgain()
        {
            _mirrored = Time.frameCount;
            foreach (ReflectionProbe probe in _mirrors)
            {
                probe.enabled = true;
                probe.RenderProbe();
            }
        }

        private void LateUpdate()
        {
            for (int i = 0; i < _wheels.Length && i < _truck.Wheels.Count; i++) Wheel(i);
            Draw();
        }

        /// <summary>Orders everything that is drawn for one picture only.</summary>
        public void Draw()
        {
            Transform t = _truck.transform;
            Shader.SetGlobalVector(TruckId, t.position);
            Shader.SetGlobalVector(TruckWayId, new Vector4(t.forward.x, t.forward.z, 3.3f, 1.2f));
            Shader.SetGlobalVectorArray(WheelsId, _wheels);

            // Damp air lies on the forest at the height of whoever looks, and is gone on the high passes.
            Vector3 eye = _view.transform.position;
            float ground = _hills.Natural(eye.x, eye.z);
            Shader.SetGlobalVector(MistId, new Vector4(_mist * Mathf.Clamp01(1.25f - ground / Land.SnowLine), ground + 5f, 1f / 12f, 0f));

            _places.Light();

            Ready = true;
            float time = Application.isMobilePlatform ? 0.0012f : 0.004f;
            if (Has(GroundPart.Mud))
            {
                for (int i = 0; i < _muds.Count; i++)
                {
                    MudSkin mud = _muds[i];
                    mud.Draw(_view);
                    if (mud.Version == _mudSeen[i]) continue;
                    _mudSeen[i] = mud.Version;
                    CellRange r = mud.Newest;
                    float cell = mud.Mud.Field.Cell;
                    var area = new Bounds(mud.Mud.transform.TransformPoint(mud.Mud.Corner.x + r.MinX * cell, 0f, mud.Mud.Corner.y + r.MinZ * cell), Vector3.zero);
                    // The other three corners. No list of them: this runs in every picture while driving in mud.
                    for (int k = 1; k < 4; k++) area.Encapsulate(mud.Mud.transform.TransformPoint(mud.Mud.Corner.x + ((k & 1) != 0 ? r.MaxX : r.MinX) * cell, 0f, mud.Mud.Corner.y + ((k & 2) != 0 ? r.MaxZ : r.MinZ) * cell));
                    _clods?.Renew(area);
                }
                Put(_clods, time);
            }
            if (Has(GroundPart.Rocks)) Put(_rocks?.Debris, time);
            if (Has(GroundPart.Floor | GroundPart.Cover)) Put(_floor?.Floor, time * 1.5f); // two layers in one
            if (Has(GroundPart.Road)) Put(_floor?.Roads, time);
            if (Has(GroundPart.Trees)) _grove?.Draw(_view);
            for (int i = 0; i < _mirrors.Count; i++)
                if (_mirrors[i].enabled)
                {
                    // It is there one or two pictures later.
                    if (_mirrors[i].realtimeTexture == null && _mirrors[i].texture == null || Time.frameCount < _mirrored + 3) { Ready = false; continue; }
                    _muds[i].Mirror(_mirrors[i].texture);
                    _mirrors[i].enabled = false;
                }
        }

        private void Put(Scatter s, float time)
        {
            if (s == null) return;
            s.Draw(_view, time);
            Ready &= s.Ready;
        }

        /// <summary>Follows one wheel: where it bends plants, and the tread it leaves in mud, whether that is shown at the moment or not.</summary>
        private void Wheel(int i)
        {
            Wheel w = _truck.Wheels[i];
            bool down = _truck.TryGetContact(i, out Vector3 point, out Vector3 forward, out bool mud);
            _wheels[i] = down ? new Vector4(point.x, point.y, point.z, 0.55f) : new Vector4(0f, -1000f, 0f, 0.01f);
            float ran = w.AngularSpeed * _truck.tyre.Radius * Time.deltaTime;
            _rolled[i] = Mathf.Repeat(_rolled[i] + ran, 217f);
            if (!down || !mud) { _rolling[i] = false; return; }
            if (!_rolling[i] || Vector3.Distance(point, _before[i]) > 3f) { _rolling[i] = true; _before[i] = point; return; }
            float moved = Vector3.Distance(point, _before[i]);
            if (moved < 0.03f) return;
            foreach (MudSkin skin in _muds)
            {
                if (skin.Bounds.SqrDistance(point) > 1f) continue;
                float slip = Mathf.Abs(w.SlipSpeed) / Mathf.Max(0.3f, Mathf.Abs(w.VelLong));
                float way = Mathf.Sign(Vector3.Dot(point - _before[i], forward));
                skin.Roll(_before[i], point, _truck.tyre.Width, _rolled[i] - moved * way, moved * way, Mathf.Clamp01(1.1f - slip * 1.2f));
                break;
            }
            _before[i] = point;
        }

        private void OnDestroy()
        {
            // What every shader reads outlives the scene, and the next one may be another map or without the new forest.
            foreach (int id in new[] { AirId, ForestId, MistId }) Shader.SetGlobalVector(id, Vector4.zero);
            _clods?.Dispose();
            _rocks?.Debris.Dispose();
            _floor?.Floor.Dispose();
            _floor?.Roads.Dispose();
            _grove?.Dispose();
            _places?.Dispose();
            foreach (MudSkin mud in _muds) mud.Dispose();
        }
    }
}
