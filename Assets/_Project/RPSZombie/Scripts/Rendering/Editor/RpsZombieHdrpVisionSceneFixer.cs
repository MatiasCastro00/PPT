using RPSZombie.Visuals;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
using UnityEngine.SceneManagement;

namespace RPSZombie.Editor
{
    [InitializeOnLoad]
    public static class RpsZombieHdrpVisionSceneFixer
    {
        private const string DefaultProfilePath = "Assets/_Project/RPSZombie/Art/PostProcessing/RPS_LimitedVision_Default.asset";
        private const string EyeProfilePath = "Assets/_Project/RPSZombie/Art/PostProcessing/RPS_EyeVision_Override.asset";
        private const string GlobalSettingsPath = "Assets/Settings/HDRPDefaultResources/HDRenderPipelineGlobalSettings.asset";

        static RpsZombieHdrpVisionSceneFixer()
        {
            EditorApplication.delayCall += ApplyToOpenSceneSilently;
        }

        [MenuItem("Tools/RPS Zombie/HDRP Vision/Apply To Open Scene")]
        public static void ApplyToOpenScene()
        {
            bool changed = ApplyToOpenSceneInternal(logResult: true);
            if (changed)
            {
                EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            }
        }

        private static void ApplyToOpenSceneSilently()
        {
            ApplyToOpenSceneInternal(logResult: false);
        }

        private static bool ApplyToOpenSceneInternal(bool logResult)
        {
            VolumeProfile defaultProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(DefaultProfilePath);
            VolumeProfile eyeProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(EyeProfilePath);

            if (defaultProfile == null || eyeProfile == null)
            {
                if (logResult)
                {
                    Debug.LogWarning("Missing HDRP vision profiles. Run Tools/RPS Zombie/Build Visual Assets.");
                }

                return false;
            }

            bool changed = false;
            changed |= AssignProfile("LimitedVision_BlackWhiteVolume", defaultProfile, 1f);
            changed |= AssignProfile("EyeVision_RevealOverrideVolume", eyeProfile, 0f);
            changed |= RegisterLimitedVisionPostProcess();

            VisionPostProcessController controller = Object.FindFirstObjectByType<VisionPostProcessController>();
            if (controller != null)
            {
                controller.EditorConfigure(
                    FindVolume("LimitedVision_BlackWhiteVolume"),
                    FindVolume("EyeVision_RevealOverrideVolume"),
                    Camera.main != null ? Camera.main : Object.FindFirstObjectByType<Camera>(),
                    null,
                    null);
                EditorUtility.SetDirty(controller);
                changed = true;
            }

            if (changed)
            {
                EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
                AssetDatabase.SaveAssets();
            }

            if (logResult)
            {
                Debug.Log(changed
                    ? "HDRP limited vision profiles are assigned to the open scene."
                    : "HDRP limited vision scene setup was already correct.");
            }

            return changed;
        }

        private static bool AssignProfile(string objectName, VolumeProfile profile, float weight)
        {
            Volume volume = FindVolume(objectName);
            if (volume == null)
            {
                return false;
            }

            bool changed = false;
            if (volume.sharedProfile != profile)
            {
                volume.sharedProfile = profile;
                changed = true;
            }

            if (!Mathf.Approximately(volume.weight, weight))
            {
                volume.weight = weight;
                changed = true;
            }

            if (!volume.isGlobal)
            {
                volume.isGlobal = true;
                changed = true;
            }

            if (!volume.enabled)
            {
                volume.enabled = true;
                changed = true;
            }

            if (changed)
            {
                EditorUtility.SetDirty(volume);
            }

            return changed;
        }

        private static Volume FindVolume(string objectName)
        {
            GameObject gameObject = GameObject.Find(objectName);
            return gameObject != null ? gameObject.GetComponent<Volume>() : null;
        }

        private static bool RegisterLimitedVisionPostProcess()
        {
            Object settings = AssetDatabase.LoadAssetAtPath<Object>(GlobalSettingsPath);
            if (settings == null)
            {
                return false;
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

            return changed;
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
