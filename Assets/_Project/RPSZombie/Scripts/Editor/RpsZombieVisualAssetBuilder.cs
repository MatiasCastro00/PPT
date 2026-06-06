using System;
using System.IO;
using RPSZombie.Visuals;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace RPSZombie.Editor
{
    public static class RpsZombieVisualAssetBuilder
    {
        private const string RootPath = "Assets/_Project/RPSZombie";
        private const string ShaderPath = RootPath + "/Art/Shaders";
        private const string MaterialPath = RootPath + "/Art/Materials";
        private const string TexturePath = RootPath + "/Art/Textures";
        private const string PostProcessingPath = RootPath + "/Art/PostProcessing";
        private const string GlobalSettingsPath = "Assets/Settings/HDRPDefaultResources/HDRenderPipelineGlobalSettings.asset";

        private const string LitTemplate =
            "Library/PackageCache/com.unity.render-pipelines.core@372337a8824c/Samples~/Common/Materials/Shaders/MaterialBall.shadergraph";

        private const string EyeTemplate =
            "Library/PackageCache/com.unity.render-pipelines.high-definition@29a04a9f37ee/Runtime/RenderPipelineResources/ShaderGraph/Eye.shadergraph";

        private const string FullscreenTemplate =
            "Library/PackageCache/com.unity.render-pipelines.high-definition@29a04a9f37ee/Samples~/FullscreenSamples/CustomPostProcess/Samples Resources/ColorblindFilter.shadergraph";

        public sealed class VisualMaterialSet
        {
            public Material ZombieSkin { get; set; }
            public Material EnemyZombieSkin { get; set; }
            public Material Bone { get; set; }
            public Material FreshCut { get; set; }
            public Material CauterizedWound { get; set; }
            public Material RottenRegeneratedFinger { get; set; }
            public Material Eye { get; set; }
            public Material ItemCard { get; set; }
            public Material ItemHighlight { get; set; }
            public Material RustedMetal { get; set; }
            public Material OldWood { get; set; }
            public Material StainedCloth { get; set; }
            public Material DriedBlood { get; set; }
            public Material WetBlood { get; set; }
            public Material DirtyCeramic { get; set; }
        }

        [MenuItem("Tools/RPS Zombie/Build Visual Assets")]
        public static void BuildVisualAssets()
        {
            CreateOrUpdateVisualAssets();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("RPS Zombie visual assets generated.");
        }

        public static VisualMaterialSet CreateOrUpdateVisualAssets()
        {
            EnsureFolders();
            CreateShaderGraphs();
            CreateMaskTextures();
            CreatePostProcessingProfiles();
            RegisterLimitedVisionPostProcess();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            return CreateMaterials();
        }

        public static VolumeProfile GetDefaultVisionProfile()
        {
            return AssetDatabase.LoadAssetAtPath<VolumeProfile>(PostProcessingPath + "/RPS_LimitedVision_Default.asset");
        }

        public static VolumeProfile GetEyeVisionProfile()
        {
            return AssetDatabase.LoadAssetAtPath<VolumeProfile>(PostProcessingPath + "/RPS_EyeVision_Override.asset");
        }

        private static void EnsureFolders()
        {
            string[] folders =
            {
                ShaderPath,
                MaterialPath,
                TexturePath,
                PostProcessingPath,
                RootPath + "/Scripts/Visuals"
            };

            for (int i = 0; i < folders.Length; i++)
            {
                Directory.CreateDirectory(folders[i]);
            }
        }

        private static void CreateShaderGraphs()
        {
            CopyGraphIfMissing(LitTemplate, ShaderPath + "/SG_ZombieSkin.shadergraph", "Shader Graphs", "RPSZombie/HDRP");
            CopyGraphIfMissing(LitTemplate, ShaderPath + "/SG_FingerWound.shadergraph", "Shader Graphs", "RPSZombie/HDRP");
            CopyGraphIfMissing(LitTemplate, ShaderPath + "/SG_ItemHighlight.shadergraph", "Shader Graphs", "RPSZombie/HDRP");
            CopyGraphIfMissing(LitTemplate, ShaderPath + "/SG_DirtyEnvironment.shadergraph", "Shader Graphs", "RPSZombie/HDRP");
            CopyGraphIfMissing(EyeTemplate, ShaderPath + "/SG_GrotesqueEye.shadergraph", "HDRP", "RPSZombie/HDRP");
            CopyGraphIfMissing(FullscreenTemplate, ShaderPath + "/SG_LimitedVisionPostProcess.shadergraph", "HDRPSamples", "RPSZombie/Post");
        }

        private static void CopyGraphIfMissing(string templatePath, string destinationPath, string oldGraphPath, string newGraphPath)
        {
            if (File.Exists(destinationPath))
            {
                return;
            }

            string text = File.ReadAllText(templatePath);
            text = text.Replace("\"m_Path\": \"" + oldGraphPath + "\"", "\"m_Path\": \"" + newGraphPath + "\"");
            File.WriteAllText(destinationPath, text);
            AssetDatabase.ImportAsset(destinationPath);
        }

        private static void CreateMaskTextures()
        {
            CreateNoiseTexture(TexturePath + "/TEX_ZombieBruiseMask.asset", new Color(0.12f, 0.18f, 0.12f, 1f), 13);
            CreateNoiseTexture(TexturePath + "/TEX_WoundFleshBoneMask.asset", new Color(0.35f, 0.04f, 0.025f, 1f), 31);
            CreateNoiseTexture(TexturePath + "/TEX_EyeVeinMask.asset", new Color(0.42f, 0.035f, 0.028f, 1f), 71);
            CreateNoiseTexture(TexturePath + "/TEX_IndustrialGrimeMask.asset", new Color(0.09f, 0.085f, 0.075f, 1f), 113);
        }

        private static void CreateNoiseTexture(string path, Color tint, int seed)
        {
            Texture2D texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (texture != null)
            {
                return;
            }

            const int size = 32;
            texture = new Texture2D(size, size, TextureFormat.RGBA32, false, true)
            {
                name = Path.GetFileNameWithoutExtension(path),
                wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Bilinear
            };

            Color[] pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float hash = Mathf.Abs(Mathf.Sin((x * 37.13f + y * 11.71f + seed) * 12.9898f) * 43758.5453f);
                    hash -= Mathf.Floor(hash);
                    float stain = Mathf.SmoothStep(0.18f, 1f, hash);
                    pixels[y * size + x] = Color.Lerp(Color.black, tint, stain);
                }
            }

            texture.SetPixels(pixels);
            texture.Apply(false, false);
            AssetDatabase.CreateAsset(texture, path);
        }

        private static VisualMaterialSet CreateMaterials()
        {
            Shader zombieShader = FindShader("RPSZombie/HDRP/SG_ZombieSkin");
            Shader woundShader = FindShader("RPSZombie/HDRP/SG_FingerWound");
            Shader eyeShader = FindShader("RPSZombie/HDRP/SG_GrotesqueEye");
            Shader itemShader = FindShader("RPSZombie/HDRP/SG_ItemHighlight");
            Shader environmentShader = FindShader("RPSZombie/HDRP/SG_DirtyEnvironment");

            VisualMaterialSet set = new VisualMaterialSet
            {
                ZombieSkin = CreateMaterial("MAT_ZombieSkin_PaleDead", zombieShader, new Color(0.42f, 0.47f, 0.38f), 0f, 0.34f),
                EnemyZombieSkin = CreateMaterial("MAT_ZombieSkin_EnemyHidden", zombieShader, new Color(0.20f, 0.24f, 0.21f), 0f, 0.22f),
                Bone = CreateMaterial("MAT_Bone_Exposed", woundShader, new Color(0.62f, 0.58f, 0.48f), 0f, 0.18f),
                FreshCut = CreateMaterial("MAT_Wound_FreshCutWet", woundShader, new Color(0.08f, 0.006f, 0.004f), 0f, 0.74f),
                CauterizedWound = CreateMaterial("MAT_Wound_CauterizedBlack", woundShader, new Color(0.012f, 0.010f, 0.008f), 0f, 0.05f),
                RottenRegeneratedFinger = CreateMaterial("MAT_Wound_RottenRegenerated", woundShader, new Color(0.44f, 0.50f, 0.36f), 0f, 0.38f),
                Eye = CreateMaterial("MAT_Eye_GrotesqueWet", eyeShader, new Color(0.74f, 0.70f, 0.53f), 0f, 0.82f),
                ItemCard = CreateMaterial("MAT_ItemCard_DirtyHoverable", itemShader, new Color(0.12f, 0.115f, 0.10f), 0f, 0.28f),
                ItemHighlight = CreateMaterial("MAT_ItemHighlight_DirtyYellowWhite", itemShader, new Color(0.58f, 0.52f, 0.34f), 0f, 0.38f),
                RustedMetal = CreateMaterial("MAT_Room_RustedMetal", environmentShader, new Color(0.08f, 0.075f, 0.065f), 0.55f, 0.18f),
                OldWood = CreateMaterial("MAT_Room_OldWood", environmentShader, new Color(0.16f, 0.12f, 0.09f), 0f, 0.16f),
                StainedCloth = CreateMaterial("MAT_Room_StainedCloth", environmentShader, new Color(0.20f, 0.19f, 0.16f), 0f, 0.08f),
                DriedBlood = CreateMaterial("MAT_Blood_Dried", environmentShader, new Color(0.11f, 0.012f, 0.008f), 0f, 0.18f),
                WetBlood = CreateMaterial("MAT_Blood_Wet", environmentShader, new Color(0.16f, 0.006f, 0.004f), 0f, 0.82f),
                DirtyCeramic = CreateMaterial("MAT_Tools_DirtyCeramic", environmentShader, new Color(0.52f, 0.50f, 0.43f), 0f, 0.26f)
            };

            return set;
        }

        private static Shader FindShader(string shaderName)
        {
            Shader shader = Shader.Find(shaderName);
            if (shader != null)
            {
                return shader;
            }

            shader = Shader.Find("HDRP/Lit");
            return shader != null ? shader : Shader.Find("Standard");
        }

        private static Material CreateMaterial(string name, Shader shader, Color color, float metallic, float smoothness)
        {
            string path = MaterialPath + "/" + name + ".mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }
            else if (shader != null && material.shader != shader)
            {
                material.shader = shader;
            }

            SetColorIfPresent(material, "_BaseColor", color);
            SetColorIfPresent(material, "_Color", color);
            SetColorIfPresent(material, "_EmissionColor", Color.black);
            SetFloatIfPresent(material, "_Metallic", metallic);
            SetFloatIfPresent(material, "_Smoothness", smoothness);
            SetFloatIfPresent(material, "_Smoothness_Variation", Mathf.Clamp01(smoothness * 0.35f));
            SetFloatIfPresent(material, "_Wetness", smoothness);
            SetFloatIfPresent(material, "_CauterizedAmount", name.Contains("Cauterized") ? 1f : 0f);
            SetFloatIfPresent(material, "_HoverAmount", 0f);
            SetFloatIfPresent(material, "_LockedAmount", 0f);
            SetFloatIfPresent(material, "_RevealEnemyAmount", 0f);
            EditorUtility.SetDirty(material);
            return material;
        }

        private static void SetColorIfPresent(Material material, string property, Color value)
        {
            if (material.HasProperty(property))
            {
                material.SetColor(property, value);
            }
        }

        private static void SetFloatIfPresent(Material material, string property, float value)
        {
            if (material.HasProperty(property))
            {
                material.SetFloat(property, value);
            }
        }

        private static void CreatePostProcessingProfiles()
        {
            VolumeProfile defaultProfile = GetOrCreateVolumeProfile(PostProcessingPath + "/RPS_LimitedVision_Default.asset");
            ConfigureDefaultVisionProfile(defaultProfile);

            VolumeProfile eyeProfile = GetOrCreateVolumeProfile(PostProcessingPath + "/RPS_EyeVision_Override.asset");
            ConfigureEyeVisionProfile(eyeProfile);
        }

        private static VolumeProfile GetOrCreateVolumeProfile(string path)
        {
            VolumeProfile profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, path);
            }
            else if (profile.components.RemoveAll(component => component == null) > 0)
            {
                EditorUtility.SetDirty(profile);
            }

            return profile;
        }

        private static void ConfigureDefaultVisionProfile(VolumeProfile profile)
        {
            ColorAdjustments color = EnsureVolumeComponent<ColorAdjustments>(profile);
            color.saturation.Override(-100f);
            color.contrast.Override(62f);
            color.postExposure.Override(-1.05f);

            Vignette vignette = EnsureVolumeComponent<Vignette>(profile);
            vignette.color.Override(Color.black);
            vignette.center.Override(new Vector2(0.5f, 0.56f));
            vignette.intensity.Override(0.86f);
            vignette.smoothness.Override(0.78f);
            vignette.roundness.Override(0.92f);
            vignette.rounded.Override(false);

            FilmGrain grain = EnsureVolumeComponent<FilmGrain>(profile);
            grain.type.Override(FilmGrainLookup.Medium1);
            grain.intensity.Override(0.32f);
            grain.response.Override(0.82f);

            ChromaticAberration chromatic = EnsureVolumeComponent<ChromaticAberration>(profile);
            chromatic.intensity.Override(0f);

            DepthOfField depthOfField = EnsureVolumeComponent<DepthOfField>(profile);
            depthOfField.focusMode.Override(DepthOfFieldMode.Manual);
            depthOfField.nearFocusStart.Override(0f);
            depthOfField.nearFocusEnd.Override(0.8f);
            depthOfField.farFocusStart.Override(2.0f);
            depthOfField.farFocusEnd.Override(4.6f);

            LimitedVisionPostProcess limited = EnsureVolumeComponent<LimitedVisionPostProcess>(profile);
            limited.visionStrength.Override(1f);
            limited.revealEnemyAmount.Override(0f);
            limited.vignetteIntensity.Override(0.86f);
            limited.desaturationAmount.Override(1f);
            limited.contrastBoost.Override(0.95f);
            limited.exposureBias.Override(-0.34f);
            limited.shadowCrush.Override(0.31f);
            limited.noiseIntensity.Override(0.06f);
            limited.chromaticDirtyAmount.Override(0f);
            limited.cellShadeLevels.Override(4f);
            limited.cellEdgeStrength.Override(0.58f);
            limited.clearRadius.Override(0.26f);
            limited.clearSoftness.Override(0.34f);
            limited.enemyRevealRadius.Override(0.16f);
            limited.enemyRevealSoftness.Override(0.20f);
            limited.distanceDarkness.Override(0.78f);
            limited.blurStrength.Override(0.64f);
            limited.eyePulse.Override(0f);
            limited.eyeLensDistortion.Override(0f);

            EditorUtility.SetDirty(profile);
        }

        private static void ConfigureEyeVisionProfile(VolumeProfile profile)
        {
            ColorAdjustments color = EnsureVolumeComponent<ColorAdjustments>(profile);
            color.saturation.Override(-100f);
            color.contrast.Override(78f);
            color.postExposure.Override(-0.72f);

            Vignette vignette = EnsureVolumeComponent<Vignette>(profile);
            vignette.color.Override(Color.black);
            vignette.center.Override(new Vector2(0.5f, 0.48f));
            vignette.intensity.Override(0.34f);
            vignette.smoothness.Override(0.58f);
            vignette.roundness.Override(0.82f);
            vignette.rounded.Override(false);

            FilmGrain grain = EnsureVolumeComponent<FilmGrain>(profile);
            grain.type.Override(FilmGrainLookup.Medium2);
            grain.intensity.Override(0.22f);
            grain.response.Override(0.7f);

            ChromaticAberration chromatic = EnsureVolumeComponent<ChromaticAberration>(profile);
            chromatic.intensity.Override(0f);

            DepthOfField depthOfField = EnsureVolumeComponent<DepthOfField>(profile);
            depthOfField.focusMode.Override(DepthOfFieldMode.Manual);
            depthOfField.nearFocusStart.Override(0f);
            depthOfField.nearFocusEnd.Override(0.65f);
            depthOfField.farFocusStart.Override(3.2f);
            depthOfField.farFocusEnd.Override(7.0f);

            LimitedVisionPostProcess limited = EnsureVolumeComponent<LimitedVisionPostProcess>(profile);
            limited.visionStrength.Override(1f);
            limited.revealEnemyAmount.Override(1f);
            limited.vignetteIntensity.Override(0.34f);
            limited.desaturationAmount.Override(1f);
            limited.contrastBoost.Override(1.15f);
            limited.exposureBias.Override(-0.18f);
            limited.shadowCrush.Override(0.20f);
            limited.noiseIntensity.Override(0.05f);
            limited.chromaticDirtyAmount.Override(0f);
            limited.cellShadeLevels.Override(5f);
            limited.cellEdgeStrength.Override(0.48f);
            limited.clearRadius.Override(0.30f);
            limited.clearSoftness.Override(0.32f);
            limited.enemyRevealRadius.Override(0.26f);
            limited.enemyRevealSoftness.Override(0.18f);
            limited.distanceDarkness.Override(0.50f);
            limited.blurStrength.Override(0.35f);
            limited.eyePulse.Override(1f);
            limited.eyeLensDistortion.Override(0.75f);

            EditorUtility.SetDirty(profile);
        }

        private static T EnsureVolumeComponent<T>(VolumeProfile profile) where T : VolumeComponent
        {
            if (!profile.TryGet(out T component))
            {
                component = profile.Add<T>(true);
            }

            if (!AssetDatabase.Contains(component))
            {
                component.hideFlags = HideFlags.HideInInspector | HideFlags.HideInHierarchy;
                AssetDatabase.AddObjectToAsset(component, profile);
            }

            component.active = true;
            EditorUtility.SetDirty(component);
            return component;
        }

        private static void RegisterLimitedVisionPostProcess()
        {
            UnityEngine.Object settings = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(GlobalSettingsPath);
            if (settings == null)
            {
                return;
            }

            string typeName = typeof(LimitedVisionPostProcess).AssemblyQualifiedName;
            SerializedObject serializedSettings = new SerializedObject(settings);
            bool changed = AddTypeName(
                serializedSettings.FindProperty("m_CustomPostProcessOrdersSettings")
                    ?.FindPropertyRelative("m_AfterPostProcessCustomPostProcesses")
                    ?.FindPropertyRelative("m_CustomPostProcessTypesAsString"),
                typeName);

            changed |= AddTypeName(serializedSettings.FindProperty("afterPostProcessCustomPostProcesses"), typeName);

            if (changed)
            {
                serializedSettings.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(settings);
            }
        }

        private static bool AddTypeName(SerializedProperty listProperty, string typeName)
        {
            if (listProperty == null || !listProperty.isArray || string.IsNullOrEmpty(typeName))
            {
                return false;
            }

            for (int i = 0; i < listProperty.arraySize; i++)
            {
                if (listProperty.GetArrayElementAtIndex(i).stringValue == typeName)
                {
                    return false;
                }
            }

            int index = listProperty.arraySize;
            listProperty.InsertArrayElementAtIndex(index);
            listProperty.GetArrayElementAtIndex(index).stringValue = typeName;
            return true;
        }
    }
}
