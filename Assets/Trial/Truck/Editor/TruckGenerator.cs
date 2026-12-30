using System;
using System.Collections.Generic;
using System.IO;
using Unity.Collections;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Offroad.Trial
{
    /// <summary>
    /// Makes the truck prototype from code: shapes, shade, textures, materials and the prefab in Assets/Trial/Truck/Resources.
    /// Run it again after changing a shape. Nothing is downloaded and nothing comes from another maker.
    /// </summary>
    public static class TruckGenerator
    {
        private const string Home = "Assets/Trial/Truck/", Made = Home + "Generated/", Prefab = Home + "Resources/Truck prototype.prefab";
        private static readonly int[] BodyPicture = { 2048, 1024, 512, 0 }, CabinPicture = { 1024, 512 };
        // Part of the height of the screen at which the next step takes over, for a view of 60 degrees and a detail bias of 1.
        // With the size below: 17 m, 56 m, 145 m, gone at 900 m.
        private static readonly float[] Steps = { 0.42f, 0.0909f, 0.0182f, 0.008f };
        // The cab inside has steps of its own: the full one only for an eye in the cab or close to a window, 3 m; the simple one to 56 m.
        private static readonly float[] CabinSteps = { 0.60f, 0.0238f };
        private const float Size = 8.4f, CabinSize = 2.2f;

        [MenuItem("Offroad/Trial/Build the truck prototype")]
        public static void Build()
        {
            var clock = System.Diagnostics.Stopwatch.StartNew();
            Directory.CreateDirectory(Made);
            Directory.CreateDirectory(Home + "Resources");
            var container = ScriptableObject.CreateInstance<TruckMeshes>();
            container.name = "Truck meshes";
            string meshPath = Made + "Truck meshes.asset";
            var old = AssetDatabase.LoadAssetAtPath<TruckMeshes>(meshPath);
            if (old == null) AssetDatabase.CreateAsset(container, meshPath); else container = old;
            // New ones each time: filled again, a mesh that moves with bones kept the weights of its old corners. The prefab is written anew anyway.
            foreach (UnityEngine.Object o in AssetDatabase.LoadAllAssetsAtPath(meshPath)) if (o is Mesh) { AssetDatabase.RemoveObjectFromAsset(o); UnityEngine.Object.DestroyImmediate(o, true); }
            Mesh Keep(Mesh mesh)
            {
                AssetDatabase.AddObjectToAsset(mesh, container);
                return mesh;
            }

            Texture2DArray detail = Detail();
            Texture2D blank = Picture("Blank", 4, Blank());
            var paint = new Color(1f, 1f, 1f);
            Material Look(string name, Texture mask, bool wheel)
            {
                Material m = Load(name, "Offroad/Trial/Truck");
                m.SetTexture("_Mask", mask);
                m.SetTexture("_Detail", detail);
                m.SetTexture("_DirtMap", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Offroad/Textures/brown_mud_03_diff_1k.jpg"));
                m.SetTexture("_DirtBump", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Offroad/Textures/brown_mud_03_nor_gl_1k.jpg"));
                m.SetColor("_Paint", paint);
                m.SetColor("_MudTint", new Color(0.95f, 0.82f, 0.65f)); // the tint today's truck has
                m.SetFloat("_Age", 0.65f);
                m.SetFloat("_Glow", 3f);
                m.SetFloat("_Wheel", wheel ? 1f : 0f);
                return m;
            }
            Material rubber = Look("Wheels", blank, true), glass = Load("Glass", "Offroad/Trial/Glass");
            glass.SetTexture("_DirtMap", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Offroad/Textures/brown_mud_03_diff_1k.jpg"));

            var root = new GameObject("Truck prototype");
            var rig = root.AddComponent<TruckRig>();
            var group = root.AddComponent<LODGroup>();
            Vector3[] rest = Plan.BoneRest();
            var bones = new Transform[Plan.Bones];
            for (int i = 0; i < bones.Length; i++) bones[i] = Child(root.transform, "Part " + i, rest[i]);
            var wheels = new Transform[6];
            for (int i = 0; i < 6; i++)
            {
                wheels[i] = Child(root.transform, "Wheel " + (i / 2 + 1) + (i % 2 == 0 ? " left" : " right"), new Vector3(i % 2 == 0 ? -Plan.HalfTrack : Plan.HalfTrack, Plan.Rest, Plan.AxleZ[i / 2]));
                wheels[i].localRotation = Quaternion.Euler(0f, i % 2 == 0 ? 180f : 0f, 0f);
            }
            Transform steering = Child(root.transform, "Steering wheel", Inside.WheelAt), engine = Child(root.transform, "Engine needle", Inside.Dial(0)), speed = Child(root.transform, "Speed needle", Inside.Dial(1)), hook = Child(root.transform, "Stowed hook", Vector3.zero), brake = Child(root.transform, "Brake needle", Inside.SmallDial(0)), pull = Child(root.transform, "Pull needle", Inside.SmallDial(1));
            steering.localRotation = Inside.WheelTilt;
            engine.localRotation = speed.localRotation = brake.localRotation = pull.localRotation = Inside.PanelTilt;
            brake.localScale = pull.localScale = Vector3.one * (Inside.SmallRadius / Inside.LargeRadius);
            // The mesh on it is made while the game runs, from what the simulation says.
            var display = new GameObject("Display", typeof(MeshFilter), typeof(MeshRenderer)).AddComponent<CabDisplay>();
            display.transform.SetParent(root.transform, false);
            display.screen = Inside.ScreenAt;
            display.screenTurn = Inside.ScreenTurn;
            display.half = Inside.ScreenHalf;
            display.panel = Inside.Panel + Inside.PanelTilt * new Vector3(0f, 0f, 0.0075f);
            display.panelTurn = Inside.PanelTilt;

            var bodies = new List<Renderer>();
            var tyres = new List<Renderer>();
            var lods = new LOD[Steps.Length];
            var cabinLods = new LOD[CabinSteps.Length];
            Transform cabin = Child(root.transform, "Cab", Vector3.zero);
            var cabinGroup = cabin.gameObject.AddComponent<LODGroup>();
            var one = Matrix4x4.identity;
            for (int level = 0; level < lods.Length; level++)
            {
                var all = new Assembly(level);
                var spare = new Sculpt(Mathf.Min(lods.Length - 1, level + 1));
                WheelShape.Build(spare);
                all.Body.Add(spare, Matrix4x4.TRS(Assembly.SpareAt, Assembly.SpareTurn, Vector3.one));
                int hidden = 0;
                // From outside one looks into the simple cab, so only what that one hides may go.
                hidden += Bake.Cull(all.Body, Bake.Tree((all.Body, one), (level == 0 ? new Assembly(1).Cabin : all.Cabin, one)), 0.45f);
                RayTree still = Bake.Tree((all.Body, one), (all.Cabin, one));
                if (all.Cabin != null) hidden += Bake.Cull(all.Cabin, still, 0.30f);
                RayTree wheelTree = Bake.Tree((all.Wheel, one));
                hidden += Bake.Cull(all.Wheel, wheelTree, 0.20f);
                if (all.Gear != null) hidden += Bake.CullByPart(all.Gear);
                still = Bake.Tree((all.Body, one), (all.Cabin, one));
                RayTree moving = Bake.Tree((all.Body, one), (all.Cabin, one), (all.Gear, one));
                Baked bodyBake = Bake.Run(all.Body, still, BodyPicture[level], true), gearBake = all.Gear == null ? null : Bake.Run(all.Gear, moving, 0), wheelBake = Bake.Run(all.Wheel, wheelTree, 0), hookBake = all.Hook == null ? null : Bake.Run(all.Hook, moving, 0);
                // The last step has no picture of its own: its shade is in its corners.
                bool pictured = bodyBake.Size > 0;
                Material look = Look("Truck " + level, pictured ? Picture("Body " + level, bodyBake.Size, bodyBake.Picture) : blank, false);
                Vector2 white = pictured ? new Vector2(2f, 2f) / bodyBake.Size : new Vector2(0.5f, 0.5f);
                var shown = new List<Renderer>();
                var cabinShown = new List<Renderer>();

                void Add(string name, Transform parent, Sculpt s, Baked bake, Vector2 clear, Material material, bool through, List<Renderer> list, Vector3[] parts = null, bool inCab = false)
                {
                    if (s == null) return;
                    Mesh mesh = Write(name + " " + level, s, bake, clear, through, parts);
                    if (mesh == null) return;
                    mesh = Keep(mesh);
                    var holder = new GameObject(mesh.name);
                    holder.transform.SetParent(parent, false);
                    Renderer renderer;
                    if (parts != null)
                    {
                        var skin = holder.AddComponent<SkinnedMeshRenderer>();
                        skin.sharedMesh = mesh;
                        skin.bones = bones;
                        skin.localBounds = new Bounds(new Vector3(0f, 0f, 0.1f), new Vector3(2.6f, 2.6f, 8.6f));
                        skin.quality = SkinQuality.Bone2;
                        skin.skinnedMotionVectors = false;
                        renderer = skin;
                    }
                    else
                    {
                        holder.AddComponent<MeshFilter>().sharedMesh = mesh;
                        renderer = holder.AddComponent<MeshRenderer>();
                    }
                    renderer.sharedMaterial = material;
                    renderer.lightProbeUsage = LightProbeUsage.Off;
                    if (through) renderer.shadowCastingMode = ShadowCastingMode.Off;
                    (inCab ? cabinShown : shown).Add(renderer);
                    list?.Add(renderer);
                }
                Add("Body", root.transform, all.Body, bodyBake, white, look, false, bodies);
                Add("Glass", root.transform, all.Body, bodyBake, white, glass, true, bodies);
                Add("Gear", root.transform, all.Gear, gearBake, white, look, false, bodies, rest);
                Add("Hook", hook, all.Hook, hookBake, white, look, false, bodies);
                Vector2 corner = new Vector2(0.5f, 0.5f);
                Mesh wheelMesh = Write("Wheel " + level, all.Wheel, wheelBake, corner, false, null);
                wheelMesh = Keep(wheelMesh);
                foreach (Transform wheel in wheels)
                {
                    var holder = new GameObject(wheelMesh.name);
                    holder.transform.SetParent(wheel, false);
                    holder.AddComponent<MeshFilter>().sharedMesh = wheelMesh;
                    var renderer = holder.AddComponent<MeshRenderer>();
                    renderer.sharedMaterial = rubber;
                    renderer.lightProbeUsage = LightProbeUsage.Off;
                    shown.Add(renderer);
                    tyres.Add(renderer);
                }
                if (all.Cabin != null)
                {
                    Baked cabinBake = Lit(Bake.Run(all.Cabin, still, CabinPicture[level]));
                    Material inside = Look("Cab inside " + level, Picture("Cab inside " + level, cabinBake.Size, cabinBake.Picture), false);
                    inside.SetFloat("_Age", 0.35f);
                    inside.SetFloat("_Glow", 1f);
                    inside.SetFloat("_DirtLow", -4f); // the wheels throw nothing in here
                    inside.SetFloat("_Dirt", 0.05f);
                    Vector2 clear = new Vector2(2f, 2f) / cabinBake.Size;
                    Add("Cab inside", cabin, all.Cabin, cabinBake, clear, inside, false, null, null, true);
                    // The wheel and the needles move, so they take their shade from where they stand.
                    foreach ((string name, Transform parent, Sculpt s) in new[] { ("Steering wheel", steering, all.SteeringWheel), ("Needle", engine, all.Needle), ("Needle", speed, all.Needle), ("Needle", brake, all.Needle), ("Needle", pull, all.Needle) })
                    {
                        Baked b = Lit(Bake.Run(s, Bake.Tree((all.Cabin, parent.worldToLocalMatrix), (all.Body, parent.worldToLocalMatrix), (s, one)), 0));
                        if (parent != steering && parent != engine) { var twin = UnityEngine.Object.Instantiate(cabinShown[cabinShown.Count - 1].gameObject, parent, false); twin.name = "Needle " + level; cabinShown.Add(twin.GetComponent<Renderer>()); continue; }
                        Add(name, parent, s, b, clear, inside, false, null, null, true);
                    }
                    if (level == 0)
                    {
                        var look0 = display.GetComponent<MeshRenderer>();
                        look0.sharedMaterial = inside;
                        look0.shadowCastingMode = ShadowCastingMode.Off;
                        look0.lightProbeUsage = LightProbeUsage.Off;
                        display.clear = clear;
                    }
                    cabinLods[level] = new LOD(CabinSteps[level], cabinShown.ToArray());
                }
                lods[level] = new LOD(Steps[level], shown.ToArray());
                Debug.Log($"TRUCK step {level}: {hidden} hidden triangles taken out, {clock.Elapsed.TotalSeconds:0} s");
            }
            group.SetLODs(lods);
            group.localReferencePoint = new Vector3(0f, 0.8f, 0.1f);
            group.size = Size;
            cabinGroup.SetLODs(cabinLods);
            cabinGroup.localReferencePoint = new Vector3(0f, 1.45f, 1.10f);
            cabinGroup.size = CabinSize;

            rig.bones = bones;
            rig.rest = rest;
            rig.links = Plan.Links.ConvertAll(l => new TruckRig.Link { bone = l.Bone, from = l.From, to = l.To, a = l.A, b = l.B, turns = l.Turns }).ToArray();
            rig.wheels = wheels;
            rig.axleBone = Plan.Axle;
            rig.knuckleBone = Plan.Knuckle;
            rig.drumBone = Plan.DrumBone;
            rig.dropBone = Plan.DropArm;
            rig.dropEnd = Plan.DropEnd;
            rig.steerArm = Plan.SteerArm;
            rig.kingPin = Plan.KingPin;
            rig.steeringWheel = steering;
            rig.engineNeedle = engine;
            rig.speedNeedle = speed;
            rig.brakeNeedle = brake;
            rig.pullNeedle = pull;
            rig.pullScale = Inside.PullEnd * 1000f;
            rig.display = display;
            rig.steeringTilt = Inside.WheelTilt;
            rig.panelTilt = Inside.PanelTilt;
            rig.sweep = Inside.Sweep;
            rig.engineScale = 3000f; // the end of the scale drawn in Inside
            rig.speedScale = 120f;
            rig.hook = hook.gameObject;
            rig.body = bodies.ToArray();
            rig.wheelLooks = tyres.ToArray();
            PrefabUtility.SaveAsPrefabAsset(root, Prefab);
            UnityEngine.Object.DestroyImmediate(root);
            EditorUtility.SetDirty(container);
            AssetDatabase.SaveAssets();
            Debug.Log($"TRUCK built in {clock.Elapsed.TotalSeconds:0} s");
        }

        /// <summary>For a start without a window.</summary>
        public static void BuildAndQuit()
        {
            try { Build(); }
            catch (Exception e) { Debug.LogException(e); Console.WriteLine("DRIVECHECK FAIL the truck was not built: " + e); EditorApplication.Exit(1); return; }
            bool broken = false;
            foreach (string name in new[] { "Offroad/Trial/Truck", "Offroad/Trial/Glass" })
            {
                // Shaders are compiled when they are first drawn; here at once, so that a mistake shows before any picture is taken.
                Shader shader = Shader.Find(name);
                var material = new Material(shader);
                for (int pass = 0; pass < material.passCount; pass++) ShaderUtil.CompilePass(material, pass, true);
                broken |= ShaderUtil.ShaderHasError(shader);
            }
            if (broken) { Console.WriteLine("DRIVECHECK FAIL a shader of the truck does not compile"); EditorApplication.Exit(1); return; }
            Console.WriteLine("DRIVECHECK PASS the truck is built");
            EditorApplication.Exit(0);
        }

        [MenuItem("Offroad/Trial/Show the truck prototype when playing")]
        private static void Switch() => EditorPrefs.SetBool(TruckPrototype.Setting, !EditorPrefs.GetBool(TruckPrototype.Setting, false));

        [MenuItem("Offroad/Trial/Show the truck prototype when playing", true)]
        private static bool Switched() { Menu.SetChecked("Offroad/Trial/Show the truck prototype when playing", EditorPrefs.GetBool(TruckPrototype.Setting, false)); return true; }

        /// <summary>Daylight in the cab goes from wall to wall. The rays only know what sees the sky at once, so the dark is lifted here.</summary>
        private static Baked Lit(Baked bake)
        {
            for (int i = 0; i < bake.Open.Length; i++) bake.Open[i] = Bake.Lifted(bake.Open[i]);
            if (bake.Picture != null)
                for (int i = 0; i < bake.Picture.Length; i++) bake.Picture[i].r = (byte)Mathf.RoundToInt(Bake.Lifted(bake.Picture[i].r / 255f) * 255f);
            return bake;
        }

        private static Transform Child(Transform parent, string name, Vector3 at)
        {
            Transform t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = at;
            return t;
        }

        private static Material Load(string name, string shader)
        {
            string path = Made + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null) AssetDatabase.CreateAsset(material = new Material(Shader.Find(shader)), path);
            material.shader = Shader.Find(shader);
            EditorUtility.SetDirty(material);
            return material;
        }

        // ---- Pictures

        private static Color32[] Blank() { var c = new Color32[16]; for (int i = 0; i < 16; i++) c[i] = new Color32(255, 0, 0, 0); return c; }

        private static string Save(string name, int width, int height, Color32[] pixels)
        {
            string path = Made + name + ".png";
            var image = new Texture2D(width, height, TextureFormat.RGBA32, false, true);
            image.SetPixels32(pixels);
            File.WriteAllBytes(path, image.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(image);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            return path;
        }

        private static void Set(string path, int size, Action<TextureImporter> more)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.sRGBTexture = false;
            importer.alphaIsTransparency = false;
            importer.mipmapEnabled = true;
            importer.maxTextureSize = size;
            importer.anisoLevel = 4;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
            foreach (string platform in new[] { "Android", "iPhone" })
                importer.SetPlatformTextureSettings(new TextureImporterPlatformSettings { name = platform, overridden = true, maxTextureSize = size, format = TextureImporterFormat.ASTC_6x6 });
            more(importer);
            importer.SaveAndReimport();
        }

        private static Texture2D Picture(string name, int size, Color32[] pixels)
        {
            string path = Save(name, size, size, pixels);
            Set(path, size, i => { i.wrapMode = TextureWrapMode.Clamp; if (size < 16) { i.mipmapEnabled = false; i.textureCompression = TextureImporterCompression.Uncompressed; } });
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        private static Texture2DArray Detail()
        {
            int width = Grain.Size * Grain.Columns, height = Grain.Size * Grain.Rows;
            string path = Save("Fine structure", width, height, Grain.Picture());
            Set(path, width, i =>
            {
                var settings = new TextureImporterSettings();
                i.ReadTextureSettings(settings);
                settings.textureShape = TextureImporterShape.Texture2DArray;
                settings.flipbookColumns = Grain.Columns;
                settings.flipbookRows = Grain.Rows;
                settings.wrapMode = TextureWrapMode.Repeat;
                i.SetTextureSettings(settings);
            });
            return AssetDatabase.LoadAssetAtPath<Texture2DArray>(path);
        }

        // ---- Meshes

        private static byte Byte(float f) => (byte)Mathf.RoundToInt(Mathf.Clamp01(f) * 255f);
        private static uint Four(float a, float b, float c, float d) => (uint)(Byte(a) | Byte(b) << 8 | Byte(c) << 16 | Byte(d) << 24);

        /// <summary>Writes the corners that are used, 48 bytes each: place 12, direction 12, four colours of 4, place on the surface 8.</summary>
        private static Mesh Write(string name, Sculpt s, Baked bake, Vector2 clear, bool through, Vector3[] parts)
        {
            var index = new Dictionary<int, int>();
            var order = new List<int>();
            var triangles = new List<int>();
            for (int t = 0; t < s.T.Count; t += 3)
            {
                if (SkinValues.SeeThrough(s.Skins[s.T[t]]) != through) continue;
                for (int k = 0; k < 3; k++)
                {
                    int c = s.T[t + k];
                    if (!index.TryGetValue(c, out int i)) { index[c] = i = order.Count; order.Add(c); }
                    triangles.Add(i);
                }
            }
            if (order.Count == 0) return null;
            var mesh = new Mesh { name = name, indexFormat = order.Count > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            var layout = new List<VertexAttributeDescriptor>
            {
                new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.Float32, 3, 0),
                new VertexAttributeDescriptor(VertexAttribute.Normal, VertexAttributeFormat.Float32, 3, 0),
                new VertexAttributeDescriptor(VertexAttribute.Color, VertexAttributeFormat.UNorm8, 4, 1),
                new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.Float32, 2, 1),
                new VertexAttributeDescriptor(VertexAttribute.TexCoord1, VertexAttributeFormat.UNorm16, 2, 1),
                new VertexAttributeDescriptor(VertexAttribute.TexCoord2, VertexAttributeFormat.UNorm8, 4, 1),
                new VertexAttributeDescriptor(VertexAttribute.TexCoord3, VertexAttributeFormat.UNorm8, 4, 1),
            };
            mesh.SetVertexBufferParams(order.Count, layout.ToArray());
            var places = new NativeArray<Vector3>(order.Count * 2, Allocator.Temp);
            var rest = new NativeArray<uint>(order.Count * 6, Allocator.Temp);
            var weights = parts != null ? new BoneWeight[order.Count] : null;
            int blind = 0;
            for (int i = 0; i < order.Count; i++)
            {
                int c = order[i];
                SkinValues v = SkinValues.Of(s.Skins[c]);
                places[i * 2] = s.P[c];
                places[i * 2 + 1] = s.N[c];
                if (!(s.N[c].sqrMagnitude > 0.9f)) blind++; // also catches what is not a number
                bool pictured = s.Charts[c] >= 0;
                Vector2 atlas = pictured ? bake.Atlas[c] : clear, metres = s.Uv[c];
                rest[i * 6] = Four(Mathf.Sqrt(v.R), Mathf.Sqrt(v.G), Mathf.Sqrt(v.B), v.Smooth);
                rest[i * 6 + 1] = BitConverter.ToUInt32(BitConverter.GetBytes(metres.x), 0);
                rest[i * 6 + 2] = BitConverter.ToUInt32(BitConverter.GetBytes(metres.y), 0);
                rest[i * 6 + 3] = (uint)Mathf.RoundToInt(Mathf.Clamp01(atlas.x) * 65535f) | (uint)Mathf.RoundToInt(Mathf.Clamp01(atlas.y) * 65535f) << 16;
                // Glass: the third number tells the windscreen, which has wipers.
                bool screen = through && s.Skins[c] == Skin.Pane && s.N[c].z > 0.7f;
                rest[i * 6 + 4] = Four(v.Metal, v.Layer / 8f, through ? (screen ? 1f : 0f) : v.Kind / 4f, v.Glow);
                rest[i * 6 + 5] = pictured ? Four(1f, 0f, 0f, 0f) : Four(bake.Open[c], bake.Wear[c], bake.Dirt[c], 0f);
                if (weights != null) weights[i] = new BoneWeight { boneIndex0 = s.BoneA[c], weight0 = 1f - s.Blend[c], boneIndex1 = s.BoneB[c], weight1 = s.Blend[c] };
            }
            if (blind > 0) throw new InvalidOperationException($"{name}: {blind} corners do not know which way they face");
            mesh.SetVertexBufferData(places, 0, 0, places.Length, 0);
            mesh.SetVertexBufferData(rest, 0, 0, rest.Length, 1);
            mesh.SetTriangles(triangles, 0);
            if (parts != null)
            {
                mesh.boneWeights = weights;
                var bind = new Matrix4x4[parts.Length];
                for (int i = 0; i < parts.Length; i++) bind[i] = Matrix4x4.Translate(-parts[i]);
                mesh.bindposes = bind;
            }
            MeshUtility.Optimize(mesh);
            mesh.RecalculateBounds();
            mesh.UploadMeshData(false);
            return mesh;
        }
    }
}
