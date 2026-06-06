using System.IO;
using RPSZombie.Rendering;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace RPSZombie.Editor
{
    public static class RpsZombieUrpHorrorOutlineBuilder
    {
        private const string RootPath = "Assets/_Project/RPSZombie";
        private const string RenderingPath = RootPath + "/Rendering";
        private const string MaterialPath = RootPath + "/Art/Materials/URP";
        private const string PostProcessingPath = RootPath + "/Art/PostProcessing";
        private const string RendererDataPath = RenderingPath + "/RPS_URP_HorrorRenderer.asset";
        private const string PipelineAssetPath = RenderingPath + "/RPS_URP_HorrorPipeline.asset";

        [MenuItem("Tools/RPS Zombie/URP Horror/Create Materials And Layers")]
        public static void CreateMaterialsAndLayers()
        {
            Directory.CreateDirectory(RenderingPath);
            Directory.CreateDirectory(MaterialPath);
            Directory.CreateDirectory(PostProcessingPath);

            EnsureLayers();
            CreateOutlineMaterial();
            CreateMaskMaterial("MAT_URP_HorrorMask_Hands", new Color(1f, 0f, 0f, 0f));
            CreateMaskMaterial("MAT_URP_HorrorMask_Rival", new Color(0f, 1f, 0f, 0f));
            CreateMaskMaterial("MAT_URP_HorrorMask_Interactable", new Color(0f, 0f, 1f, 0f));
            CreateMaskMaterial("MAT_URP_HorrorMask_Environment", new Color(0f, 0f, 0f, 1f));
            CreatePureBlackMaterial();
            CreateHorrorVolumeProfile();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("URP horror outline materials, layers, and Volume profile generated.");
        }

        [MenuItem("Tools/RPS Zombie/URP Horror/Create And Activate Full Setup")]
        public static void CreateAndActivateFullSetup()
        {
            CreateMaterialsAndLayers();

            UniversalRendererData rendererData = GetOrCreateRendererData();
            if (rendererData == null)
            {
                Debug.LogError("Could not create URP renderer data.");
                return;
            }

            ConfigureRendererData(rendererData);
            ConfigureHorrorFeature(rendererData);

            UniversalRenderPipelineAsset pipelineAsset = GetOrCreatePipelineAsset(rendererData);
            if (pipelineAsset == null)
            {
                Debug.LogError("Could not create URP pipeline asset.");
                return;
            }

            ConfigurePipelineAsset(pipelineAsset, rendererData);

            GraphicsSettings.defaultRenderPipeline = pipelineAsset;
            QualitySettings.renderPipeline = pipelineAsset;
            EditorUtility.SetDirty(GraphicsSettings.GetGraphicsSettings());
            EditorUtility.SetDirty(pipelineAsset);
            EditorUtility.SetDirty(rendererData);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("URP horror outline setup is now active. If the Game view is already open, toggle Play or select the camera once to force a refresh.");
        }

        private static UniversalRendererData GetOrCreateRendererData()
        {
            Directory.CreateDirectory(RenderingPath);

            UniversalRendererData rendererData = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(RendererDataPath);
            if (rendererData != null)
            {
                return rendererData;
            }

            rendererData = ScriptableObject.CreateInstance<UniversalRendererData>();
            rendererData.name = "RPS_URP_HorrorRenderer";
            AssetDatabase.CreateAsset(rendererData, RendererDataPath);
            return rendererData;
        }

        private static void ConfigureRendererData(UniversalRendererData rendererData)
        {
            rendererData.postProcessData = AssetDatabase.LoadAssetAtPath<PostProcessData>(
                "Packages/com.unity.render-pipelines.universal/Runtime/Data/PostProcessData.asset");
            rendererData.renderingMode = RenderingMode.Forward;
            rendererData.depthPrimingMode = DepthPrimingMode.Disabled;
            rendererData.copyDepthMode = CopyDepthMode.AfterOpaques;
            rendererData.opaqueLayerMask = -1;
            rendererData.transparentLayerMask = -1;
            rendererData.useNativeRenderPass = false;
            rendererData.SetDirty();
            EditorUtility.SetDirty(rendererData);
        }

        private static void ConfigureHorrorFeature(UniversalRendererData rendererData)
        {
            HorrorOutlineRendererFeature feature = null;
            for (int i = 0; i < rendererData.rendererFeatures.Count; i++)
            {
                if (rendererData.rendererFeatures[i] is HorrorOutlineRendererFeature existingFeature)
                {
                    feature = existingFeature;
                    break;
                }
            }

            if (feature == null)
            {
                feature = ScriptableObject.CreateInstance<HorrorOutlineRendererFeature>();
                feature.name = "RF_HorrorOutline";
                AssetDatabase.AddObjectToAsset(feature, rendererData);
                rendererData.rendererFeatures.Add(feature);
            }

            HorrorOutlineRendererFeature.Settings settings = feature.FeatureSettings;
            settings.layerMaskEvent = RenderPassEvent.AfterRenderingOpaques;
            settings.outlineEvent = RenderPassEvent.BeforeRenderingPostProcessing;
            settings.outlineMaterial = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath + "/MAT_URP_HorrorOutlineFullscreen.mat");
            settings.layerMaskTextureName = "_HorrorLayerMaskTexture";

            ConfigureMaskGroup(settings.hands, HorrorVisualLayerNames.Hands, "MAT_URP_HorrorMask_Hands");
            ConfigureMaskGroup(settings.rival, HorrorVisualLayerNames.Rival, "MAT_URP_HorrorMask_Rival");
            ConfigureMaskGroup(settings.interactables, HorrorVisualLayerNames.Interactable, "MAT_URP_HorrorMask_Interactable");
            ConfigureMaskGroup(settings.environment, HorrorVisualLayerNames.Environment, "MAT_URP_HorrorMask_Environment");

            feature.Create();
            EditorUtility.SetDirty(feature);
            rendererData.SetDirty();
            EditorUtility.SetDirty(rendererData);
        }

        private static void ConfigureMaskGroup(
            HorrorOutlineRendererFeature.LayerMaskSettings group,
            string layerName,
            string materialName)
        {
            group.enabled = true;
            int layer = LayerMask.NameToLayer(layerName);
            group.layerMask = layer >= 0 ? 1 << layer : 0;
            group.maskMaterial = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath + "/" + materialName + ".mat");
        }

        private static UniversalRenderPipelineAsset GetOrCreatePipelineAsset(UniversalRendererData rendererData)
        {
            Directory.CreateDirectory(RenderingPath);

            UniversalRenderPipelineAsset pipelineAsset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(PipelineAssetPath);
            if (pipelineAsset != null)
            {
                return pipelineAsset;
            }

            pipelineAsset = UniversalRenderPipelineAsset.Create(rendererData);
            pipelineAsset.name = "RPS_URP_HorrorPipeline";
            AssetDatabase.CreateAsset(pipelineAsset, PipelineAssetPath);
            return pipelineAsset;
        }

        private static void ConfigurePipelineAsset(UniversalRenderPipelineAsset pipelineAsset, UniversalRendererData rendererData)
        {
            pipelineAsset.supportsCameraDepthTexture = true;
            pipelineAsset.supportsCameraOpaqueTexture = false;
            pipelineAsset.msaaSampleCount = 1;

            SerializedObject serializedAsset = new SerializedObject(pipelineAsset);
            SerializedProperty rendererList = serializedAsset.FindProperty("m_RendererDataList");
            if (rendererList != null)
            {
                rendererList.arraySize = 1;
                rendererList.GetArrayElementAtIndex(0).objectReferenceValue = rendererData;
            }

            SerializedProperty defaultRendererIndex = serializedAsset.FindProperty("m_DefaultRendererIndex");
            if (defaultRendererIndex != null)
            {
                defaultRendererIndex.intValue = 0;
            }

            SerializedProperty renderScale = serializedAsset.FindProperty("m_RenderScale");
            if (renderScale != null)
            {
                renderScale.floatValue = 1f;
            }

            serializedAsset.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void CreateOutlineMaterial()
        {
            Shader shader = Shader.Find("Hidden/RPSZombie/URP/HorrorOutlineFullscreen");
            Material material = GetOrCreateMaterial("MAT_URP_HorrorOutlineFullscreen", shader);
            if (material == null)
            {
                return;
            }

            SetColor(material, "_OutlineColor", Color.white);
            SetColor(material, "_BackgroundColor", Color.black);
            SetFloat(material, "_DepthThreshold", 0.004f);
            SetFloat(material, "_NormalThreshold", 0.35f);
            SetFloat(material, "_DepthIntensity", 3.0f);
            SetFloat(material, "_NormalIntensity", 1.5f);
            SetFloat(material, "_OutlineThickness", 1.25f);
            SetFloat(material, "_InternalEdgeSuppress", 0.45f);
            SetFloat(material, "_DepthDistanceScale", 0.25f);
            SetVector(material, "_VisionCenter", new Vector4(0.5f, 0.56f, 0f, 0f));
            SetFloat(material, "_VisionRadius", 0.42f);
            SetFloat(material, "_VisionSoftness", 0.22f);
            SetFloat(material, "_VisionNoiseStrength", 0.045f);
            SetFloat(material, "_VisionBreathStrength", 0.035f);
            SetFloat(material, "_VisionFlickerStrength", 0.04f);
            SetFloat(material, "_BlackCrush", 0.72f);
            SetFloat(material, "_Contrast", 2.4f);
            SetFloat(material, "_JitterStrength", 0.55f);
            SetFloat(material, "_GrainStrength", 0.18f);
            SetFloat(material, "_HandBoost", 2.2f);
            SetFloat(material, "_RivalBoost", 0.75f);
            SetFloat(material, "_InteractableBoost", 1.35f);
            SetFloat(material, "_EnvironmentBoost", 0.35f);
            EditorUtility.SetDirty(material);
        }

        private static void CreateMaskMaterial(string name, Color maskColor)
        {
            Shader shader = Shader.Find("Hidden/RPSZombie/URP/HorrorMaskColor");
            Material material = GetOrCreateMaterial(name, shader);
            if (material == null)
            {
                return;
            }

            SetColor(material, "_MaskColor", maskColor);
            EditorUtility.SetDirty(material);
        }

        private static void CreatePureBlackMaterial()
        {
            Shader shader = Shader.Find("RPSZombie/URP/Horror Pure Black");
            Material material = GetOrCreateMaterial("MAT_URP_HorrorPureBlack", shader);
            if (material == null)
            {
                return;
            }

            SetColor(material, "_BaseColor", Color.black);
            EditorUtility.SetDirty(material);
        }

        private static Material GetOrCreateMaterial(string name, Shader shader)
        {
            if (shader == null)
            {
                Debug.LogWarning("Could not find shader for " + name + ". Open the project once so Unity imports the new URP shaders.");
                return null;
            }

            string path = MaterialPath + "/" + name + ".mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(shader)
                {
                    name = name
                };
                AssetDatabase.CreateAsset(material, path);
            }
            else if (material.shader != shader)
            {
                material.shader = shader;
            }

            return material;
        }

        private static void CreateHorrorVolumeProfile()
        {
            string path = PostProcessingPath + "/RPS_URP_HorrorOutline_PostFX.asset";
            VolumeProfile profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, path);
            }

            ColorAdjustments color = EnsureVolumeComponent<ColorAdjustments>(profile);
            color.saturation.Override(-100f);
            color.contrast.Override(55f);
            color.postExposure.Override(-0.2f);

            Vignette vignette = EnsureVolumeComponent<Vignette>(profile);
            vignette.color.Override(Color.black);
            vignette.center.Override(new Vector2(0.5f, 0.56f));
            vignette.intensity.Override(0.35f);
            vignette.smoothness.Override(0.55f);

            FilmGrain grain = EnsureVolumeComponent<FilmGrain>(profile);
            grain.type.Override(FilmGrainLookup.Medium1);
            grain.intensity.Override(0.35f);
            grain.response.Override(0.75f);

            ChromaticAberration chromatic = EnsureVolumeComponent<ChromaticAberration>(profile);
            chromatic.intensity.Override(0.12f);

            EditorUtility.SetDirty(profile);
        }

        private static T EnsureVolumeComponent<T>(VolumeProfile profile) where T : VolumeComponent
        {
            if (!profile.TryGet(out T component))
            {
                component = profile.Add<T>(true);
            }

            component.active = true;
            EditorUtility.SetDirty(component);
            return component;
        }

        private static void EnsureLayers()
        {
            SerializedObject tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            SerializedProperty layers = tagManager.FindProperty("layers");
            SetLayer(layers, 8, HorrorVisualLayerNames.Hands);
            SetLayer(layers, 9, HorrorVisualLayerNames.Rival);
            SetLayer(layers, 10, HorrorVisualLayerNames.Interactable);
            SetLayer(layers, 11, HorrorVisualLayerNames.Environment);
            SetLayer(layers, 12, HorrorVisualLayerNames.Hidden);
            tagManager.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetLayer(SerializedProperty layers, int index, string name)
        {
            if (layers == null || index < 8 || index >= layers.arraySize)
            {
                return;
            }

            SerializedProperty layer = layers.GetArrayElementAtIndex(index);
            if (string.IsNullOrEmpty(layer.stringValue) || layer.stringValue == name)
            {
                layer.stringValue = name;
            }
            else
            {
                Debug.LogWarning("Layer " + index + " is already named '" + layer.stringValue + "'. Expected '" + name + "'.");
            }
        }

        private static void SetColor(Material material, string property, Color value)
        {
            if (material.HasProperty(property))
            {
                material.SetColor(property, value);
            }
        }

        private static void SetVector(Material material, string property, Vector4 value)
        {
            if (material.HasProperty(property))
            {
                material.SetVector(property, value);
            }
        }

        private static void SetFloat(Material material, string property, float value)
        {
            if (material.HasProperty(property))
            {
                material.SetFloat(property, value);
            }
        }
    }
}
