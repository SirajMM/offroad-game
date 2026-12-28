using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Offroad.EditorTools
{
    /// <summary>Sets up the renderer, texture imports and materials. Safe to run again.</summary>
    public static class OffroadLook
    {
        private const string Root = "Assets/Offroad/";
        private const string Textures = Root + "Textures/";
        private const string Materials = Root + "Materials/";
        private const string Settings = Root + "Settings/";
        private const float SkyTurn = 59f;            // degrees; puts the sun to the truck's right
        private const float SunBearing = 0.5947f, SunHeight = 48.2f; // where the sun is in the sky picture

        public static TrackLook Prepare()
        {
            Directory.CreateDirectory(Materials);
            Directory.CreateDirectory(Settings);
            AssetDatabase.Refresh();
            PlayerSettings.colorSpace = ColorSpace.Linear;
            ImportTextures();
            SetPipeline();

            TrackLook look = Asset<TrackLook>(Settings + "TrackLook.asset");
            Shader ground = Shader.Find("Offroad/Ground"), lit = Shader.Find("Universal Render Pipeline/Lit"), particle = Shader.Find("Offroad/Particle");

            look.ground = GroundMaterial("Ground", ground);
            look.land = GroundMaterial("Land", ground);
            look.land.EnableKeyword("_LAND");
            look.land.SetFloat("_UseLand", 1f);
            look.land.SetTexture("_RockAlbedo", Load("rock_boulder_dry_diff_1k.jpg"));
            look.land.SetTexture("_RockNormal", Load("rock_boulder_dry_nor_gl_1k.jpg"));
            look.mud = GroundMaterial("Mud", ground);
            look.mud.EnableKeyword("_MUD");
            look.mud.SetFloat("_UseMud", 1f);
            Maps(look.mud, "brown_mud_03", "_MudAlbedo", "_MudNormal", "_MudArm");
            look.rock = Make("Rock", ground);
            look.rock.EnableKeyword("_TRIPLANAR");
            look.rock.SetFloat("_UseTriplanar", 1f);
            look.rock.SetFloat("_SizeA", 1.8f);
            look.rock.SetColor("_Tint", new Color(0.36f, 0.345f, 0.33f));
            Maps(look.rock, "rock_boulder_dry", "_AlbedoA", "_NormalA", "_ArmA");

            look.bark = BarkMaterial("Bark", lit, new Vector2(1f, 0.9f), new Color(0.85f, 0.80f, 0.75f));
            look.trunk = BarkMaterial("Trunk", lit, new Vector2(1f, 0.5f), new Color(0.60f, 0.54f, 0.48f));
            look.trunk.enableInstancing = true;
            look.cutWood = Make("Cut wood", lit);
            look.cutWood.SetColor("_BaseColor", new Color(0.36f, 0.26f, 0.16f));
            look.cutWood.SetFloat("_Smoothness", 0.15f);

            look.bough = Make("Bough", lit);
            look.bough.SetTexture("_BaseMap", Load("fir_bough.png"));
            look.bough.SetColor("_BaseColor", new Color(0.62f, 0.60f, 0.40f));
            look.bough.SetFloat("_Smoothness", 0.12f);
            look.bough.SetFloat("_AlphaClip", 1f);
            look.bough.SetFloat("_Cutoff", 0.35f);
            look.bough.SetFloat("_Cull", 0f);
            look.bough.EnableKeyword("_ALPHATEST_ON");
            look.bough.doubleSidedGI = true;
            look.bough.enableInstancing = true;
            look.bough.renderQueue = (int)RenderQueue.AlphaTest;

            look.paint = Part("Paint", new Color(0.36f, 0.085f, 0.03f), 0.72f, 0f);
            look.darkMetal = Part("Dark metal", new Color(0.035f, 0.036f, 0.038f), 0.42f, 0.35f);
            look.brightMetal = Part("Bright metal", new Color(0.55f, 0.55f, 0.54f), 0.72f, 0.95f);
            look.glass = Part("Glass", new Color(0.012f, 0.016f, 0.018f), 0.95f, 0f);
            look.planks = Part("Planks", new Color(0.20f, 0.13f, 0.075f), 0.22f, 0f);
            look.rubber = Part("Rubber", new Color(0.018f, 0.018f, 0.018f), 0.28f, 0f);
            look.tyre = Part("Tyre", new Color(0.022f, 0.021f, 0.020f), 0.26f, 0f);
            look.rim = Part("Rim", new Color(0.17f, 0.17f, 0.165f), 0.5f, 0.3f);
            foreach (Material m in new[] { look.tyre, look.rim })
            {
                // Same amount of dirt all round, because these turn.
                m.SetFloat("_DirtLow", -10f);
                m.SetFloat("_DirtRange", 60f);
            }
            look.headlight = Part("Headlight", new Color(0.80f, 0.80f, 0.76f), 0.92f, 0.1f, new Color(0.9f, 0.85f, 0.7f) * 0.7f);
            look.tailLight = Part("Tail light", new Color(0.35f, 0.01f, 0.01f), 0.8f, 0f, new Color(0.5f, 0.01f, 0.01f) * 0.6f);
            look.indicator = Part("Indicator", new Color(0.65f, 0.22f, 0.01f), 0.8f, 0f);

            look.signs = new Material[4];
            Color[] paints = { new Color(0.02f, 0.35f, 0.75f), new Color(0.80f, 0.10f, 0.05f), new Color(0.75f, 0.10f, 0.60f), new Color(0.85f, 0.45f, 0.02f) };
            for (int i = 0; i < 4; i++)
            {
                look.signs[i] = Part("Sign " + (i + 1), paints[i], 0.4f, 0f);
                look.signs[i].SetFloat("_Dirt", 0f);
            }
            look.cable = Part("Cable", new Color(0.30f, 0.30f, 0.29f), 0.6f, 0.7f);
            look.strap = Part("Strap", new Color(0.80f, 0.30f, 0.02f), 0.25f, 0f);
            foreach (Material m in new[] { look.cable, look.strap }) m.SetFloat("_Dirt", 0f);

            look.clods = Make("Clods", particle);
            look.clods.SetTexture("_MainTex", Load("clod.png"));
            look.dust = Make("Dust", particle);
            look.dust.SetTexture("_MainTex", Load("puff.png"));
            look.grading = Grading();

            EditorUtility.SetDirty(look);
            AssetDatabase.SaveAssets();
            return look;
        }

        /// <summary>Sky, sun, fog and soft light for the open scene.</summary>
        public static void LightScene()
        {
            Material sky = Make("Sky", Shader.Find("Skybox/Panoramic"));
            sky.SetTexture("_MainTex", Load("kloofendal_48d_partly_cloudy_puresky_2k.hdr"));
            sky.SetFloat("_Rotation", SkyTurn);
            sky.SetFloat("_Exposure", 1.0f);
            RenderSettings.skybox = sky;
            // Set by hand, because soft light taken from the sky picture would need baking.
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.62f, 0.72f, 0.90f).gamma; // amounts of light, so written as linear values
            RenderSettings.ambientEquatorColor = new Color(0.55f, 0.56f, 0.56f).gamma;
            RenderSettings.ambientGroundColor = new Color(0.30f, 0.24f, 0.18f).gamma;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.62f, 0.67f, 0.72f);
            RenderSettings.fogDensity = 0.0022f;

            Light sun = Object.FindFirstObjectByType<Light>();
            float bearing = (0.5f - SunBearing) * 2f * Mathf.PI + SkyTurn * Mathf.Deg2Rad, height = SunHeight * Mathf.Deg2Rad;
            var towards = new Vector3(Mathf.Cos(bearing) * Mathf.Cos(height), Mathf.Sin(height), Mathf.Sin(bearing) * Mathf.Cos(height));
            sun.transform.rotation = Quaternion.LookRotation(-towards);
            sun.color = new Color(1f, 0.95f, 0.86f);
            sun.intensity = 2.6f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 1f;
            RenderSettings.sun = sun;
            UniversalAdditionalCameraData camera = Camera.main.GetUniversalAdditionalCameraData();
            camera.renderPostProcessing = true;
        }

        private static void SetPipeline()
        {
            string dataPath = Settings + "Renderer.asset", pipelinePath = Settings + "Pipeline.asset";
            var data = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(dataPath);
            if (data == null)
            {
                data = ScriptableObject.CreateInstance<UniversalRendererData>();
                data.postProcessData = AssetDatabase.LoadAssetAtPath<PostProcessData>("Packages/com.unity.render-pipelines.universal/Runtime/Data/PostProcessData.asset");
                AssetDatabase.CreateAsset(data, dataPath);
            }
            var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(pipelinePath);
            if (pipeline == null)
            {
                pipeline = UniversalRenderPipelineAsset.Create(data);
                AssetDatabase.CreateAsset(pipeline, pipelinePath);
            }
            pipeline.supportsHDR = true;
            pipeline.msaaSampleCount = 4;
            pipeline.shadowDistance = 70f;
            pipeline.shadowCascadeCount = 2;
            pipeline.renderScale = 1f;
            var fields = new SerializedObject(pipeline);
            fields.FindProperty("m_MainLightShadowmapResolution").intValue = 2048;
            fields.FindProperty("m_SoftShadowsSupported").boolValue = true;
            fields.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(pipeline);

            GraphicsSettings.defaultRenderPipeline = pipeline;
            int level = QualitySettings.GetQualityLevel();
            for (int i = 0; i < QualitySettings.names.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.renderPipeline = pipeline;
                QualitySettings.anisotropicFiltering = AnisotropicFiltering.ForceEnable;
            }
            QualitySettings.SetQualityLevel(level, false);
        }

        private static VolumeProfile Grading()
        {
            string path = Settings + "Grading.asset";
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (profile != null) return profile; // keep what was tuned by hand
            profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, path);
            T Add<T>() where T : VolumeComponent
            {
                T part = profile.Add<T>(true);
                part.name = typeof(T).Name;
                AssetDatabase.AddObjectToAsset(part, profile);
                return part;
            }
            Add<Tonemapping>().mode.value = TonemappingMode.ACES;
            var bloom = Add<Bloom>();
            bloom.threshold.value = 1.1f;
            bloom.intensity.value = 0.25f;
            bloom.scatter.value = 0.6f;
            var color = Add<ColorAdjustments>();
            color.postExposure.value = 0.25f;
            color.contrast.value = 8f;
            color.saturation.value = -4f;
            Add<Vignette>().intensity.value = 0.2f;
            EditorUtility.SetDirty(profile);
            return profile;
        }

        private static void ImportTextures()
        {
            foreach (string file in Directory.GetFiles(Textures))
            {
                if (!(AssetImporter.GetAtPath(file) is TextureImporter importer)) continue;
                bool normal = file.Contains("_nor_"), data = file.Contains("_arm_"), sky = file.EndsWith(".hdr"), sprite = file.EndsWith(".png");
                TextureImporterType type = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
                bool colour = !normal && !data;
                TextureWrapMode wrap = sprite ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
                if (importer.textureType == type && importer.sRGBTexture == colour && importer.wrapMode == wrap && importer.anisoLevel == 6) continue;
                importer.textureType = type;
                importer.sRGBTexture = colour;
                importer.wrapMode = wrap;
                importer.anisoLevel = 6;
                importer.alphaIsTransparency = sprite;
                importer.mipMapsPreserveCoverage = file.Contains("bough");
                importer.alphaTestReferenceValue = 0.35f;
                importer.mipmapEnabled = !sky;
                importer.maxTextureSize = 2048;
                importer.SaveAndReimport();
            }
        }

        private static Material GroundMaterial(string name, Shader shader)
        {
            Material m = Make(name, shader);
            Maps(m, "rocky_trail", "_AlbedoA", "_NormalA", "_ArmA");
            m.SetTexture("_AlbedoB", Load("forest_ground_04_diff_1k.jpg"));
            m.SetTexture("_NormalB", Load("forest_ground_04_nor_gl_1k.jpg"));
            m.SetFloat("_SizeA", 2f);
            m.SetFloat("_SizeB", 3.15f);
            m.SetColor("_Tint", new Color(0.82f, 0.80f, 0.77f));
            m.SetFloat("_Moss", 1f);
            return m;
        }

        private static Material BarkMaterial(string name, Shader lit, Vector2 tiling, Color tint)
        {
            Material m = Make(name, lit);
            m.SetTexture("_BaseMap", Load("bark_brown_02_diff_1k.jpg"));
            m.SetTexture("_BumpMap", Load("bark_brown_02_nor_gl_1k.jpg"));
            m.EnableKeyword("_NORMALMAP");
            m.SetTextureScale("_BaseMap", tiling);
            m.SetColor("_BaseColor", tint);
            m.SetFloat("_Smoothness", 0.15f);
            return m;
        }

        private static Material Part(string name, Color color, float smoothness, float metallic, Color glow = default)
        {
            Material m = Make(name, Shader.Find("Offroad/Truck"));
            m.SetColor("_BaseColor", color);
            m.SetFloat("_Smoothness", smoothness);
            m.SetFloat("_Metallic", metallic);
            m.SetColor("_Glow", glow);
            m.SetTexture("_DirtMap", Load("brown_mud_03_diff_1k.jpg"));
            return m;
        }

        private static void Maps(Material m, string set, string albedo, string normal, string arm)
        {
            m.SetTexture(albedo, Load(set + "_diff_1k.jpg"));
            m.SetTexture(normal, Load(set + "_nor_gl_1k.jpg"));
            m.SetTexture(arm, Load(set + "_arm_1k.jpg"));
        }

        private static Texture2D Load(string file)
        {
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(Textures + file);
            if (texture == null) Debug.LogError("Missing texture " + file);
            return texture;
        }

        private static Material Make(string name, Shader shader)
        {
            if (shader == null) Debug.LogError("Missing shader for " + name);
            string path = Materials + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }
            if (material.shader != shader) material.shader = shader;
            EditorUtility.SetDirty(material);
            return material;
        }

        private static T Asset<T>(string path) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;
            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }
    }
}
