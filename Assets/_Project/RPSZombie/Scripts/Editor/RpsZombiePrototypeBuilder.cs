using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using RPSZombie.Audio;
using RPSZombie.Core;
using RPSZombie.Debugging;
using RPSZombie.Hands;
using RPSZombie.Input;
using RPSZombie.Items;
using RPSZombie.Items.Effects;
using RPSZombie.Rounds;
using RPSZombie.UI;
using RPSZombie.Vision;
using RPSZombie.Visuals;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace RPSZombie.Editor
{
    public static class RpsZombiePrototypeBuilder
    {
        private const string RootPath = "Assets/_Project/RPSZombie";
        private const string MaterialPath = RootPath + "/Art/Materials";
        private const string PrefabPath = RootPath + "/Prefabs";
        private const string ItemAssetPath = RootPath + "/ScriptableObjects/Items";
        private const string ScenePath = RootPath + "/Scenes/RPSZombiePrototype.unity";

        [MenuItem("Tools/RPS Zombie/Build Prototype Scene")]
        public static void BuildPrototype()
        {
            EnsureFolders();

            RpsZombieVisualAssetBuilder.VisualMaterialSet visuals = RpsZombieVisualAssetBuilder.CreateOrUpdateVisualAssets();
            Material flesh = visuals.ZombieSkin;
            Material darkFlesh = visuals.EnemyZombieSkin;
            Material bone = visuals.Bone;
            Material blood = visuals.WetBlood;
            Material dryBlood = visuals.DriedBlood;
            Material black = visuals.RustedMetal;
            Material table = visuals.OldWood;
            Material card = visuals.ItemCard;
            Material pale = visuals.Eye;
            Material wound = visuals.FreshCut;
            Material cloth = visuals.StainedCloth;
            Material ceramic = visuals.DirtyCeramic;

            Dictionary<ItemId, ItemDefinition> items = CreateItemAssets();

            CreatePhalangePrefab(flesh);
            CreateFingerPrefab(flesh, bone, wound);
            CreateHandPrefab("ZombieHand_Player", CombatantSide.Player, flesh, bone, wound);
            CreateHandPrefab("ZombieHand_Enemy", CombatantSide.Enemy, darkFlesh, bone, wound);
            CreateItemSlotPrefab(card);
            CreateItemPrefabs(items, card, pale, blood, bone, black);
            CreateTableSetupPrefab(table, black, blood, dryBlood, cloth, ceramic);
            CreateCameraRigPrefab();
            CreateUiPrefabs();

            BuildScene(items, flesh, darkFlesh, bone, blood, dryBlood, black, table, pale, cloth, ceramic);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            UnityEngine.Debug.Log("RPS Zombie prototype generated at " + ScenePath);
        }

        private static void EnsureFolders()
        {
            string[] folders =
            {
                MaterialPath,
                PrefabPath,
                ItemAssetPath,
                RootPath + "/Scenes"
            };

            for (int i = 0; i < folders.Length; i++)
            {
                Directory.CreateDirectory(folders[i]);
            }
        }

        private static Material CreateMaterial(string name, Color color, float smoothness)
        {
            string path = MaterialPath + "/" + name + ".mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            Shader shader = Shader.Find("HDRP/Lit");
            if (shader == null)
            {
                shader = Shader.Find("Standard");
            }

            if (material == null)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }

            if (material.HasProperty("_BaseColor"))
            {
                material.SetColor("_BaseColor", color);
            }

            if (material.HasProperty("_Color"))
            {
                material.SetColor("_Color", color);
            }

            if (material.HasProperty("_Smoothness"))
            {
                material.SetFloat("_Smoothness", smoothness);
            }

            EditorUtility.SetDirty(material);
            return material;
        }

        private static Dictionary<ItemId, ItemDefinition> CreateItemAssets()
        {
            Dictionary<ItemId, ItemDefinition> definitions = new Dictionary<ItemId, ItemDefinition>();

            EyeRevealEffect eyeEffect = CreateScriptableAsset<EyeRevealEffect>("Effect_EyeReveal");
            ParalyzingSyringeEffect syringeEffect = CreateScriptableAsset<ParalyzingSyringeEffect>("Effect_ParalyzingSyringe");
            OrganEffect organEffect = CreateScriptableAsset<OrganEffect>("Effect_Organ");
            SpoonRemoveEyeEffect spoonEffect = CreateScriptableAsset<SpoonRemoveEyeEffect>("Effect_SpoonRemoveEye");
            PliersRemoveFingerEffect pliersEffect = CreateScriptableAsset<PliersRemoveFingerEffect>("Effect_PliersRemoveFinger");
            FingerRestoreEffect fingerEffect = CreateScriptableAsset<FingerRestoreEffect>("Effect_FingerRestore");
            BlowtorchCauterizeEffect blowtorchEffect = CreateScriptableAsset<BlowtorchCauterizeEffect>("Effect_BlowtorchCauterize");

            definitions[ItemId.Eye] = CreateItemDefinition(ItemId.Eye, "Eye", "Reveal enemy hand movement and result this round.", UseTargetType.None, eyeEffect);
            definitions[ItemId.ParalyzingSyringe] = CreateItemDefinition(ItemId.ParalyzingSyringe, "Paralyzing Syringe", "Lock the enemy hand immediately.", UseTargetType.None, syringeEffect);
            definitions[ItemId.Organ] = CreateItemDefinition(ItemId.Organ, "Organ", "Restore one organ.", UseTargetType.Self, organEffect);
            definitions[ItemId.Spoon] = CreateItemDefinition(ItemId.Spoon, "Spoon", "Remove an enemy eye.", UseTargetType.EnemyEye, spoonEffect);
            definitions[ItemId.Pliers] = CreateItemDefinition(ItemId.Pliers, "Pliers", "Remove one enemy finger for the match.", UseTargetType.EnemyFinger, pliersEffect);
            definitions[ItemId.Finger] = CreateItemDefinition(ItemId.Finger, "Finger", "Restore a missing finger. Cauterized restores decay after the round.", UseTargetType.Wound, fingerEffect);
            definitions[ItemId.Blowtorch] = CreateItemDefinition(ItemId.Blowtorch, "Blowtorch", "Cauterize a wound so it cannot permanently regenerate.", UseTargetType.Wound, blowtorchEffect);

            return definitions;
        }

        private static T CreateScriptableAsset<T>(string name) where T : ScriptableObject
        {
            string path = ItemAssetPath + "/" + name + ".asset";
            T asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<T>();
                AssetDatabase.CreateAsset(asset, path);
            }

            EditorUtility.SetDirty(asset);
            return asset;
        }

        private static ItemDefinition CreateItemDefinition(
            ItemId id,
            string displayName,
            string description,
            UseTargetType targetType,
            ItemEffectAsset effect)
        {
            string path = ItemAssetPath + "/Item_" + id + ".asset";
            ItemDefinition definition = AssetDatabase.LoadAssetAtPath<ItemDefinition>(path);
            if (definition == null)
            {
                definition = ScriptableObject.CreateInstance<ItemDefinition>();
                AssetDatabase.CreateAsset(definition, path);
            }

            definition.EditorConfigure(id, displayName, description, targetType, effect);
            EditorUtility.SetDirty(definition);
            return definition;
        }

        private static void CreatePhalangePrefab(Material flesh)
        {
            GameObject root = new GameObject("Phalange");
            root.name = "Phalange";
            root.AddComponent<PhalangeJoint>();

            GameObject visual = GameObject.CreatePrimitive(PrimitiveType.Cube);
            visual.name = "BoneMesh";
            visual.transform.SetParent(root.transform, false);
            visual.transform.localPosition = new Vector3(0f, 0f, 0.2f);
            visual.transform.localScale = new Vector3(0.16f, 0.16f, 0.4f);
            visual.GetComponent<Renderer>().sharedMaterial = flesh;

            SavePrefab(root, PrefabPath + "/Phalange.prefab");
        }

        private static void CreateFingerPrefab(Material flesh, Material bone, Material wound)
        {
            GameObject root = new GameObject("ZombieFinger");
            CreateFingerObject(root.transform, FingerId.Index, Vector3.zero, 0f, flesh, bone, wound);
            SavePrefab(root, PrefabPath + "/ZombieFinger.prefab");
        }

        private static void CreateHandPrefab(string name, CombatantSide side, Material flesh, Material bone, Material wound)
        {
            const float palmHalfHeight = 0.11f;

            GameObject root = new GameObject(name);
            Transform wristRoot = new GameObject("WristRoot").transform;
            wristRoot.SetParent(root.transform, false);

            GameObject palm = GameObject.CreatePrimitive(PrimitiveType.Cube);
            palm.name = "Palm";
            palm.transform.SetParent(wristRoot, false);
            palm.transform.localScale = new Vector3(0.9f, 0.22f, 0.7f);
            palm.transform.localPosition = new Vector3(0f, palmHalfHeight, 0f);
            palm.GetComponent<Renderer>().sharedMaterial = flesh;
            palm.AddComponent<WristDragHandle>().EditorConfigure(wristRoot, null);

            ZombieFinger thumb = CreateFingerObject(wristRoot, FingerId.Thumb, new Vector3(-0.55f, palmHalfHeight - 0.02f, 0.12f), -44f, flesh, bone, wound);
            ZombieFinger index = CreateFingerObject(wristRoot, FingerId.Index, new Vector3(-0.33f, palmHalfHeight, 0.42f), -8f, flesh, bone, wound);
            ZombieFinger middle = CreateFingerObject(wristRoot, FingerId.Middle, new Vector3(-0.11f, palmHalfHeight, 0.46f), -2f, flesh, bone, wound);
            ZombieFinger ring = CreateFingerObject(wristRoot, FingerId.Ring, new Vector3(0.13f, palmHalfHeight, 0.44f), 5f, flesh, bone, wound);
            ZombieFinger pinky = CreateFingerObject(wristRoot, FingerId.Pinky, new Vector3(0.34f, palmHalfHeight, 0.39f), 13f, flesh, bone, wound);

            ZombieFinger[] fingers = { thumb, index, middle, ring, pinky };
            Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
            root.AddComponent<VisualStateController>().EditorConfigure(renderers, GetMaterialColor(flesh, new Color(0.42f, 0.47f, 0.38f)));
            root.AddComponent<ZombieHand>().EditorConfigure(side, wristRoot, fingers, renderers);

            SavePrefab(root, PrefabPath + "/" + name + ".prefab");
        }

        private static ZombieFinger CreateFingerObject(
            Transform parent,
            FingerId id,
            Vector3 localPosition,
            float yawDegrees,
            Material flesh,
            Material bone,
            Material wound)
        {
            GameObject fingerRoot = new GameObject(id + "_Finger");
            fingerRoot.transform.SetParent(parent, false);
            fingerRoot.transform.localPosition = localPosition;
            fingerRoot.transform.localRotation = Quaternion.Euler(0f, yawDegrees, 0f);

            ZombieFinger finger = fingerRoot.AddComponent<ZombieFinger>();
            SphereCollider targetCollider = fingerRoot.AddComponent<SphereCollider>();
            targetCollider.radius = 0.2f;
            targetCollider.center = new Vector3(0f, 0f, 0.32f);
            targetCollider.isTrigger = true;
            fingerRoot.AddComponent<BodyPartSlot>();

            List<PhalangeJoint> joints = new List<PhalangeJoint>();
            List<Renderer> renderers = new List<Renderer>();
            List<Renderer> woundRenderers = new List<Renderer>();
            List<Collider> colliders = new List<Collider> { targetCollider };

            float lengthScale = id == FingerId.Thumb ? 0.82f : 1f;
            float segmentLength = 0.28f * lengthScale;
            Transform jointParent = fingerRoot.transform;

            for (int i = 0; i < 3; i++)
            {
                GameObject jointObject = new GameObject("Phalange_" + (i + 1) + "_Joint");
                jointObject.transform.SetParent(jointParent, false);
                jointObject.transform.localPosition = i == 0
                    ? new Vector3(0f, 0f, 0.09f * lengthScale)
                    : new Vector3(0f, 0f, segmentLength);

                PhalangeJoint joint = jointObject.AddComponent<PhalangeJoint>();
                PhalangeDragHandle drag = jointObject.AddComponent<PhalangeDragHandle>();
                drag.EditorConfigure(finger, joint, null);

                GameObject segment = GameObject.CreatePrimitive(PrimitiveType.Cube);
                segment.name = "Phalange_" + (i + 1) + "_Mesh";
                segment.transform.SetParent(jointObject.transform, false);
                segment.transform.localPosition = new Vector3(0f, 0f, segmentLength * 0.5f);
                segment.transform.localScale = new Vector3(0.13f - i * 0.015f, 0.13f - i * 0.015f, segmentLength);
                segment.GetComponent<Renderer>().sharedMaterial = i == 2 ? bone : flesh;

                joints.Add(joint);
                renderers.Add(segment.GetComponent<Renderer>());
                colliders.Add(segment.GetComponent<Collider>());

                jointParent = jointObject.transform;
            }

            GameObject woundCap = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            woundCap.name = "WoundCap";
            woundCap.transform.SetParent(fingerRoot.transform, false);
            woundCap.transform.localPosition = new Vector3(0f, 0f, 0.13f * lengthScale);
            woundCap.transform.localScale = new Vector3(0.19f, 0.10f, 0.15f);
            Renderer woundRenderer = woundCap.GetComponent<Renderer>();
            woundRenderer.sharedMaterial = wound;
            woundRenderer.enabled = false;
            woundRenderers.Add(woundRenderer);
            Object.DestroyImmediate(woundCap.GetComponent<Collider>());

            VisualStateController fingerVisual = fingerRoot.AddComponent<VisualStateController>();
            fingerVisual.EditorConfigure(renderers.ToArray(), GetMaterialColor(flesh, new Color(0.42f, 0.47f, 0.38f)));
            VisualStateController woundVisual = woundCap.AddComponent<VisualStateController>();
            woundVisual.EditorConfigure(woundRenderers.ToArray(), GetMaterialColor(wound, new Color(0.08f, 0.006f, 0.004f)));

            finger.EditorConfigure(
                id,
                joints.ToArray(),
                renderers.ToArray(),
                woundRenderers.ToArray(),
                new[] { fingerVisual, woundVisual },
                colliders.ToArray());
            return finger;
        }

        private static void CreateItemSlotPrefab(Material card)
        {
            GameObject root = new GameObject("ItemSlot");
            GameObject visual = GameObject.CreatePrimitive(PrimitiveType.Cube);
            visual.name = "Visual";
            visual.transform.SetParent(root.transform, false);
            visual.transform.localScale = new Vector3(0.72f, 0.06f, 0.9f);
            visual.GetComponent<Renderer>().sharedMaterial = card;
            root.AddComponent<VisualStateController>().EditorConfigure(new[] { visual.GetComponent<Renderer>() }, GetMaterialColor(card, new Color(0.12f, 0.115f, 0.1f)));
            root.AddComponent<BoxCollider>().size = new Vector3(0.78f, 0.16f, 0.98f);
            TMP_Text label = CreateWorldLabel(root.transform, "Label", "Item", new Vector3(0f, 0.09f, -0.08f), 0.065f);
            root.AddComponent<ItemSlot>().EditorConfigure(null, null, visual, visual.GetComponent<Renderer>(), label);
            SavePrefab(root, PrefabPath + "/ItemSlot.prefab");
        }

        private static void CreateItemPrefabs(
            Dictionary<ItemId, ItemDefinition> items,
            Material card,
            Material eye,
            Material blood,
            Material bone,
            Material metal)
        {
            CreateItemPrefab("ItemPickup_ItemCard", null, card, metal, PrimitiveType.Cube);
            CreateItemPrefab("Item_Eye", items[ItemId.Eye], card, eye, PrimitiveType.Sphere);
            CreateItemPrefab("Item_ParalyzingSyringe", items[ItemId.ParalyzingSyringe], card, metal, PrimitiveType.Cylinder);
            CreateItemPrefab("Item_Organ", items[ItemId.Organ], card, blood, PrimitiveType.Sphere);
            CreateItemPrefab("Item_Spoon", items[ItemId.Spoon], card, metal, PrimitiveType.Capsule);
            CreateItemPrefab("Item_Pliers", items[ItemId.Pliers], card, metal, PrimitiveType.Cube);
            CreateItemPrefab("Item_Finger", items[ItemId.Finger], card, bone, PrimitiveType.Capsule);
            CreateItemPrefab("Item_Blowtorch", items[ItemId.Blowtorch], card, blood, PrimitiveType.Cylinder);
        }

        private static void CreateItemPrefab(
            string name,
            ItemDefinition definition,
            Material card,
            Material itemMaterial,
            PrimitiveType primitive)
        {
            GameObject root = new GameObject(name);
            GameObject visualRoot = new GameObject("VisualRoot");
            visualRoot.transform.SetParent(root.transform, false);

            GameObject cardBody = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cardBody.name = "Card";
            cardBody.transform.SetParent(visualRoot.transform, false);
            cardBody.transform.localScale = new Vector3(0.72f, 0.06f, 0.9f);
            cardBody.GetComponent<Renderer>().sharedMaterial = card;

            GameObject item = GameObject.CreatePrimitive(primitive);
            item.name = "PlaceholderMesh";
            item.transform.SetParent(visualRoot.transform, false);
            item.transform.localPosition = new Vector3(0f, 0.12f, 0.12f);
            item.transform.localScale = new Vector3(0.18f, 0.18f, 0.18f);
            item.GetComponent<Renderer>().sharedMaterial = itemMaterial;

            Renderer[] visualRenderers = visualRoot.GetComponentsInChildren<Renderer>(true);
            visualRoot.AddComponent<VisualStateController>().EditorConfigure(visualRenderers, GetMaterialColor(card, new Color(0.12f, 0.115f, 0.1f)));

            root.AddComponent<BoxCollider>().size = new Vector3(0.78f, 0.2f, 0.98f);
            TMP_Text label = CreateWorldLabel(root.transform, "Label", definition == null ? "Item" : definition.DisplayName, new Vector3(0f, 0.1f, -0.2f), 0.055f);
            root.AddComponent<ItemSlot>().EditorConfigure(definition, null, visualRoot, cardBody.GetComponent<Renderer>(), label);

            SavePrefab(root, PrefabPath + "/" + name + ".prefab");
        }

        private static TMP_Text CreateWorldLabel(Transform parent, string name, string text, Vector3 localPosition, float characterSize)
        {
            GameObject labelObject = new GameObject(name, typeof(TextMeshPro));
            labelObject.transform.SetParent(parent, false);
            labelObject.transform.localPosition = localPosition;
            labelObject.transform.localRotation = Quaternion.Euler(65f, 0f, 0f);
            labelObject.transform.localScale = Vector3.one * characterSize;
            TextMeshPro label = labelObject.GetComponent<TextMeshPro>();
            label.text = text;
            label.alignment = TextAlignmentOptions.Center;
            label.fontSize = 2.6f;
            label.rectTransform.sizeDelta = new Vector2(4f, 0.8f);
            label.color = new Color(0.82f, 0.82f, 0.78f);
            return label;
        }

        private static void CreateTableSetupPrefab(
            Material tableMaterial,
            Material metal,
            Material blood,
            Material dryBlood,
            Material cloth,
            Material ceramic)
        {
            GameObject root = new GameObject("Table_Setup");
            CreateCube(root.transform, "TableTop", new Vector3(0f, 0.68f, 0.35f), new Vector3(4.8f, 0.18f, 2.35f), tableMaterial);
            CreateCube(root.transform, "Floor", new Vector3(0f, -0.03f, 0.4f), new Vector3(7f, 0.06f, 6f), metal);
            CreateCube(root.transform, "BackWall", new Vector3(0f, 1.8f, 2.2f), new Vector3(7f, 3.5f, 0.08f), metal);
            CreateCube(root.transform, "PlayerChair", new Vector3(0f, 0.32f, -1.65f), new Vector3(1.2f, 0.12f, 1.0f), metal);
            CreateCube(root.transform, "TableBloodSmear", new Vector3(-0.6f, 0.79f, 0.2f), new Vector3(0.95f, 0.015f, 0.35f), blood);
            CreateCube(root.transform, "DriedBloodCrust", new Vector3(0.82f, 0.795f, 0.68f), new Vector3(0.54f, 0.012f, 0.20f), dryBlood);
            CreateCube(root.transform, "StainedClothStrip", new Vector3(1.35f, 0.81f, -0.24f), new Vector3(0.82f, 0.012f, 0.24f), cloth);
            CreateCube(root.transform, "DirtyCeramicDish", new Vector3(-1.45f, 0.84f, 0.55f), new Vector3(0.42f, 0.055f, 0.42f), ceramic);
            SavePrefab(root, PrefabPath + "/Table_Setup.prefab");
        }

        private static void CreateCameraRigPrefab()
        {
            GameObject root = new GameObject("CameraRig");
            GameObject cameraObject = new GameObject("CinematicCamera");
            cameraObject.transform.SetParent(root.transform, false);
            cameraObject.transform.localPosition = new Vector3(0f, 1.35f, -3.35f);
            cameraObject.transform.localRotation = Quaternion.Euler(18f, 0f, 0f);
            Camera camera = cameraObject.AddComponent<Camera>();
            camera.fieldOfView = 42f;
            camera.nearClipPlane = 0.05f;
            camera.farClipPlane = 60f;
            cameraObject.AddComponent<HDAdditionalCameraData>();
            SavePrefab(root, PrefabPath + "/CameraRig.prefab");
        }

        private static void CreateUiPrefabs()
        {
            GameObject roundRoot = new GameObject("RoundUI", typeof(RectTransform));
            roundRoot.AddComponent<RoundUIView>();
            SavePrefab(roundRoot, PrefabPath + "/RoundUI.prefab");

            GameObject resultRoot = new GameObject("ResultUI", typeof(RectTransform));
            resultRoot.AddComponent<ResultUIView>();
            SavePrefab(resultRoot, PrefabPath + "/ResultUI.prefab");
        }

        private static void BuildScene(
            Dictionary<ItemId, ItemDefinition> items,
            Material flesh,
            Material darkFlesh,
            Material bone,
            Material blood,
            Material dryBlood,
            Material black,
            Material table,
            Material pale,
            Material cloth,
            Material ceramic)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            GameObject core = CreateRoot("_Core");
            GameObject cameras = CreateRoot("_Cameras");
            GameObject lighting = CreateRoot("_Lighting");
            GameObject gameplay = CreateRoot("_Gameplay");
            GameObject handsRoot = CreateRoot("_Hands");
            GameObject itemsRoot = CreateRoot("_Items");
            GameObject uiRoot = CreateRoot("_UI");
            GameObject debugRoot = CreateRoot("_Debug");

            GameObject audioObject = new GameObject("AudioBus", typeof(AudioSource), typeof(GameAudioBus));
            audioObject.transform.SetParent(core.transform);
            GameAudioBus audioBus = audioObject.GetComponent<GameAudioBus>();
            audioBus.EditorConfigure(audioObject.GetComponent<AudioSource>());

            GameObject roundObject = new GameObject("RoundController", typeof(RoundController));
            roundObject.transform.SetParent(core.transform);
            RoundController roundController = roundObject.GetComponent<RoundController>();

            GameObject itemUseObject = new GameObject("ItemUseController", typeof(ItemUseController));
            itemUseObject.transform.SetParent(core.transform);
            ItemUseController itemUseController = itemUseObject.GetComponent<ItemUseController>();

            GameObject inventoryObject = new GameObject("ItemInventory", typeof(ItemInventory));
            inventoryObject.transform.SetParent(core.transform);
            ItemInventory inventory = inventoryObject.GetComponent<ItemInventory>();

            Volume blackWhiteVolume = CreateVisionVolume(lighting.transform);
            Volume eyeVisionVolume = CreateEyeVisionVolume(lighting.transform);
            GameObject visionObject = new GameObject("VisionController", typeof(VisionController));
            visionObject.transform.SetParent(core.transform);
            VisionController visionController = visionObject.GetComponent<VisionController>();

            GameObject tableSetup = InstantiatePrefab("Table_Setup", gameplay.transform);
            tableSetup.transform.localPosition = Vector3.zero;

            GameObject cameraRig = InstantiatePrefab("CameraRig", cameras.transform);
            Camera camera = cameraRig.GetComponentInChildren<Camera>();
            GameObject mouseObject = new GameObject("MouseInteractionController", typeof(MouseInteractionController));
            mouseObject.transform.SetParent(core.transform);
            mouseObject.GetComponent<MouseInteractionController>().EditorConfigure(camera);

            CreateLighting(lighting.transform);

            GameObject playerHandObject = InstantiatePrefab("ZombieHand_Player", handsRoot.transform);
            playerHandObject.transform.position = new Vector3(0f, 0.92f, -0.65f);
            playerHandObject.transform.rotation = Quaternion.Euler(0f, 0f, 0f);
            ZombieHand playerHand = playerHandObject.GetComponent<ZombieHand>();

            GameObject enemyHandObject = InstantiatePrefab("ZombieHand_Enemy", handsRoot.transform);
            enemyHandObject.transform.position = new Vector3(0f, 0.92f, 1.1f);
            enemyHandObject.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            ZombieHand enemyHand = enemyHandObject.GetComponent<ZombieHand>();
            EnemyGestureBrain enemyBrain = enemyHandObject.AddComponent<EnemyGestureBrain>();
            enemyBrain.EditorConfigure(enemyHand);

            GameObject visionPostProcessObject = new GameObject("VisionPostProcessController", typeof(VisionPostProcessController));
            visionPostProcessObject.transform.SetParent(core.transform);
            VisionPostProcessController visionPostProcess = visionPostProcessObject.GetComponent<VisionPostProcessController>();
            visionPostProcess.EditorConfigure(
                blackWhiteVolume,
                eyeVisionVolume,
                camera,
                playerHand.WristRoot,
                enemyHand.WristRoot);

            ConfigureHandSceneDependencies(playerHandObject, audioBus);
            ConfigureHandSceneDependencies(enemyHandObject, audioBus);
            DisableHandInputControls(enemyHandObject);
            CreateHandGestureIndicator(playerHandObject.transform, playerHand, camera, bone, blood);

            PlayerVitals playerVitals = CreateVitals("PlayerVitals", gameplay.transform, 3, 3);
            PlayerVitals enemyVitals = CreateVitals("EnemyVitals", gameplay.transform, 3, 3);

            CombatantBody playerBody = CreateCombatantBody("PlayerBody", gameplay.transform);
            CombatantBody enemyBody = CreateCombatantBody("EnemyBody", gameplay.transform);

            BodyPartSlot[] playerParts = ConfigureFingerSlots(playerHand, playerBody, null);
            BodyPartSlot[] enemyFingerParts = ConfigureFingerSlots(enemyHand, enemyBody, itemUseController);
            BodyPartSlot[] enemyEyes = CreateEnemyEyes(enemyHandObject.transform, enemyBody, itemUseController, pale, blood);
            BodyPartSlot[] enemyParts = enemyFingerParts.Concat(enemyEyes).ToArray();

            playerBody.EditorConfigure(CombatantSide.Player, playerHand, playerVitals, playerParts);
            enemyBody.EditorConfigure(CombatantSide.Enemy, enemyHand, enemyVitals, enemyParts);

            ItemSlot[] itemSlots = CreateSceneItemSlots(items, itemsRoot.transform, itemUseController);
            inventory.EditorConfigure(itemSlots);

            itemUseController.EditorConfigure(playerBody, enemyBody, roundController, visionController, audioBus);
            visionController.EditorConfigure(enemyHand, enemyEyes.Select(part => part.gameObject).ToArray(), blackWhiteVolume, visionPostProcess);
            roundController.EditorConfigure(playerHand, enemyHand, enemyBrain, playerBody, enemyBody, inventory, visionController, audioBus);

            CreateUi(uiRoot.transform, roundController, visionController, itemUseController, playerVitals, enemyVitals, playerHand);

            GameObject debug = new GameObject("DebugHotkeys", typeof(DebugHotkeys));
            debug.transform.SetParent(debugRoot.transform);
            debug.GetComponent<DebugHotkeys>().EditorConfigure(playerHand, enemyBody, playerBody, visionController);

            enemyHand.SetVisibility(false);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        }

        private static void CreateHandGestureIndicator(Transform parent, ZombieHand hand, Camera camera, Material validMaterial, Material invalidMaterial)
        {
            GameObject indicator = new GameObject("PlayerGestureWorldIndicator", typeof(HandGestureWorldIndicator));
            indicator.transform.SetParent(parent, false);

            GameObject rockIcon = CreateRockGestureIcon(indicator.transform, validMaterial);
            GameObject paperIcon = CreatePaperGestureIcon(indicator.transform, validMaterial);
            GameObject scissorsIcon = CreateScissorsGestureIcon(indicator.transform, validMaterial);
            GameObject invalidIcon = CreateInvalidGestureIcon(indicator.transform, invalidMaterial);

            rockIcon.SetActive(false);
            paperIcon.SetActive(false);
            scissorsIcon.SetActive(false);
            invalidIcon.SetActive(true);

            indicator.GetComponent<HandGestureWorldIndicator>().EditorConfigure(
                hand,
                hand.WristRoot,
                camera,
                rockIcon,
                paperIcon,
                scissorsIcon,
                invalidIcon);
        }

        private static GameObject CreateRockGestureIcon(Transform parent, Material material)
        {
            GameObject root = CreateGestureIconRoot(parent, "GestureIcon_Rock");
            CreateIconCube(root.transform, "Palm", new Vector3(0f, -0.035f, 0f), Vector3.zero, new Vector3(0.18f, 0.10f, 0.035f), material);

            for (int i = 0; i < 4; i++)
            {
                float x = -0.0675f + i * 0.045f;
                CreateIconCube(root.transform, "Knuckle_" + (i + 1), new Vector3(x, 0.035f, 0f), Vector3.zero, new Vector3(0.038f, 0.075f, 0.04f), material);
            }

            return root;
        }

        private static GameObject CreatePaperGestureIcon(Transform parent, Material material)
        {
            GameObject root = CreateGestureIconRoot(parent, "GestureIcon_Paper");
            CreateIconCube(root.transform, "Palm", new Vector3(0f, -0.055f, 0f), Vector3.zero, new Vector3(0.15f, 0.105f, 0.035f), material);

            for (int i = 0; i < 4; i++)
            {
                float x = -0.06f + i * 0.04f;
                CreateIconCube(root.transform, "Finger_" + (i + 1), new Vector3(x, 0.065f, 0f), Vector3.zero, new Vector3(0.028f, 0.15f, 0.032f), material);
            }

            CreateIconCube(root.transform, "Thumb", new Vector3(-0.105f, -0.005f, 0f), new Vector3(0f, 0f, 37f), new Vector3(0.03f, 0.115f, 0.032f), material);
            return root;
        }

        private static GameObject CreateScissorsGestureIcon(Transform parent, Material material)
        {
            GameObject root = CreateGestureIconRoot(parent, "GestureIcon_Scissors");
            CreateIconCube(root.transform, "Palm", new Vector3(0f, -0.085f, 0f), Vector3.zero, new Vector3(0.13f, 0.075f, 0.035f), material);
            CreateIconCube(root.transform, "Blade_Left", new Vector3(-0.052f, 0.035f, 0f), new Vector3(0f, 0f, 28f), new Vector3(0.032f, 0.19f, 0.035f), material);
            CreateIconCube(root.transform, "Blade_Right", new Vector3(0.052f, 0.035f, 0f), new Vector3(0f, 0f, -28f), new Vector3(0.032f, 0.19f, 0.035f), material);
            return root;
        }

        private static GameObject CreateInvalidGestureIcon(Transform parent, Material material)
        {
            GameObject root = CreateGestureIconRoot(parent, "GestureIcon_Invalid");
            CreateIconCube(root.transform, "InvalidSlashA", Vector3.zero, new Vector3(0f, 0f, 45f), new Vector3(0.035f, 0.24f, 0.035f), material);
            CreateIconCube(root.transform, "InvalidSlashB", Vector3.zero, new Vector3(0f, 0f, -45f), new Vector3(0.035f, 0.24f, 0.035f), material);
            return root;
        }

        private static GameObject CreateGestureIconRoot(Transform parent, string name)
        {
            GameObject root = new GameObject(name);
            root.transform.SetParent(parent, false);
            return root;
        }

        private static void CreateIconCube(
            Transform parent,
            string name,
            Vector3 localPosition,
            Vector3 localRotation,
            Vector3 localScale,
            Material material)
        {
            GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube.name = name;
            cube.transform.SetParent(parent, false);
            cube.transform.localPosition = localPosition;
            cube.transform.localRotation = Quaternion.Euler(localRotation);
            cube.transform.localScale = localScale;
            cube.GetComponent<Renderer>().sharedMaterial = material;
            Object.DestroyImmediate(cube.GetComponent<Collider>());
        }

        private static GameObject CreateRoot(string name)
        {
            return new GameObject(name);
        }

        private static GameObject InstantiatePrefab(string prefabName, Transform parent)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath + "/" + prefabName + ".prefab");
            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            instance.transform.SetParent(parent, false);
            return instance;
        }

        private static void ConfigureHandSceneDependencies(GameObject handObject, GameAudioBus audioBus)
        {
            WristDragHandle[] wristHandles = handObject.GetComponentsInChildren<WristDragHandle>(true);
            for (int i = 0; i < wristHandles.Length; i++)
            {
                ZombieHand hand = handObject.GetComponent<ZombieHand>();
                wristHandles[i].EditorConfigure(hand.WristRoot, audioBus);
            }

            PhalangeDragHandle[] phalangeHandles = handObject.GetComponentsInChildren<PhalangeDragHandle>(true);
            for (int i = 0; i < phalangeHandles.Length; i++)
            {
                ZombieFinger finger = phalangeHandles[i].GetComponentInParent<ZombieFinger>();
                PhalangeJoint joint = phalangeHandles[i].GetComponent<PhalangeJoint>();
                phalangeHandles[i].EditorConfigure(finger, joint, audioBus);
            }
        }

        private static void DisableHandInputControls(GameObject handObject)
        {
            WristDragHandle[] wristHandles = handObject.GetComponentsInChildren<WristDragHandle>(true);
            for (int i = 0; i < wristHandles.Length; i++)
            {
                wristHandles[i].enabled = false;
            }

            PhalangeDragHandle[] phalangeHandles = handObject.GetComponentsInChildren<PhalangeDragHandle>(true);
            for (int i = 0; i < phalangeHandles.Length; i++)
            {
                phalangeHandles[i].enabled = false;
            }
        }

        private static PlayerVitals CreateVitals(string name, Transform parent, int max, int current)
        {
            GameObject vitalsObject = new GameObject(name, typeof(PlayerVitals));
            vitalsObject.transform.SetParent(parent);
            PlayerVitals vitals = vitalsObject.GetComponent<PlayerVitals>();
            vitals.EditorConfigure(max, current);
            return vitals;
        }

        private static CombatantBody CreateCombatantBody(string name, Transform parent)
        {
            GameObject bodyObject = new GameObject(name, typeof(CombatantBody));
            bodyObject.transform.SetParent(parent);
            return bodyObject.GetComponent<CombatantBody>();
        }

        private static BodyPartSlot[] ConfigureFingerSlots(
            ZombieHand hand,
            CombatantBody owner,
            ItemUseController itemUseController)
        {
            List<BodyPartSlot> slots = new List<BodyPartSlot>();
            foreach (ZombieFinger finger in hand.Fingers)
            {
                if (finger == null)
                {
                    continue;
                }

                BodyPartSlot slot = finger.GetComponent<BodyPartSlot>();
                slot.EditorConfigure(owner, BodyPartType.Finger, finger, itemUseController, Array.Empty<Renderer>());
                slots.Add(slot);
            }

            return slots.ToArray();
        }

        private static BodyPartSlot[] CreateEnemyEyes(
            Transform parent,
            CombatantBody owner,
            ItemUseController itemUseController,
            Material eyeMaterial,
            Material bloodMaterial)
        {
            List<BodyPartSlot> slots = new List<BodyPartSlot>();
            Vector3[] positions = { new Vector3(-0.28f, 0.25f, -0.42f), new Vector3(0.28f, 0.25f, -0.42f) };
            for (int i = 0; i < positions.Length; i++)
            {
                GameObject eye = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                eye.name = i == 0 ? "EnemyEye_Left" : "EnemyEye_Right";
                eye.transform.SetParent(parent, false);
                eye.transform.localPosition = positions[i];
                eye.transform.localScale = new Vector3(0.16f, 0.16f, 0.16f);
                Renderer renderer = eye.GetComponent<Renderer>();
                renderer.sharedMaterial = eyeMaterial;
                eye.AddComponent<VisualStateController>().EditorConfigure(new[] { renderer }, GetMaterialColor(eyeMaterial, new Color(0.74f, 0.70f, 0.53f)));
                BodyPartSlot slot = eye.AddComponent<BodyPartSlot>();
                slot.EditorConfigure(owner, BodyPartType.Eye, null, itemUseController, new[] { renderer });
                slots.Add(slot);
            }

            return slots.ToArray();
        }

        private static ItemSlot[] CreateSceneItemSlots(
            Dictionary<ItemId, ItemDefinition> items,
            Transform parent,
            ItemUseController itemUseController)
        {
            ItemId[] order =
            {
                ItemId.Eye,
                ItemId.ParalyzingSyringe,
                ItemId.Organ,
                ItemId.Spoon,
                ItemId.Pliers,
                ItemId.Finger,
                ItemId.Blowtorch
            };

            List<ItemSlot> slots = new List<ItemSlot>();
            for (int i = 0; i < order.Length; i++)
            {
                string prefabName = "Item_" + order[i];
                GameObject item = InstantiatePrefab(prefabName, parent);
                item.transform.localPosition = new Vector3(-2.25f + i * 0.75f, 0.86f, -0.05f);
                item.transform.localRotation = Quaternion.Euler(0f, 0f, 0f);
                ItemSlot slot = item.GetComponent<ItemSlot>();
                GameObject visualRoot = item.transform.Find("VisualRoot").gameObject;
                Renderer cardRenderer = item.transform.Find("VisualRoot/Card").GetComponent<Renderer>();
                TMP_Text label = item.transform.Find("Label").GetComponent<TMP_Text>();
                slot.EditorConfigure(items[order[i]], itemUseController, visualRoot, cardRenderer, label);
                slots.Add(slot);
            }

            return slots.ToArray();
        }

        private static Volume CreateVisionVolume(Transform parent)
        {
            VolumeProfile profile = RpsZombieVisualAssetBuilder.GetDefaultVisionProfile();

            GameObject volumeObject = new GameObject("LimitedVision_BlackWhiteVolume", typeof(Volume));
            volumeObject.transform.SetParent(parent);
            Volume volume = volumeObject.GetComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 10f;
            volume.profile = profile;
            return volume;
        }

        private static Volume CreateEyeVisionVolume(Transform parent)
        {
            VolumeProfile profile = RpsZombieVisualAssetBuilder.GetEyeVisionProfile();

            GameObject volumeObject = new GameObject("EyeVision_RevealOverrideVolume", typeof(Volume));
            volumeObject.transform.SetParent(parent);
            Volume volume = volumeObject.GetComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 20f;
            volume.weight = 0f;
            volume.profile = profile;
            return volume;
        }

        private static void CreateLighting(Transform parent)
        {
            GameObject key = new GameObject("Key_Spot", typeof(Light));
            key.transform.SetParent(parent);
            key.transform.position = new Vector3(-1.1f, 3.2f, -1.2f);
            key.transform.rotation = Quaternion.Euler(62f, 24f, 0f);
            Light keyLight = key.GetComponent<Light>();
            keyLight.type = LightType.Spot;
            keyLight.color = new Color(1f, 0.92f, 0.82f);
            keyLight.intensity = 900f;
            keyLight.spotAngle = 42f;
            keyLight.range = 7f;

            GameObject red = new GameObject("Dirty_Red_Practical", typeof(Light));
            red.transform.SetParent(parent);
            red.transform.position = new Vector3(2.2f, 1.2f, 0.8f);
            Light redLight = red.GetComponent<Light>();
            redLight.type = LightType.Point;
            redLight.color = new Color(0.65f, 0.02f, 0.01f);
            redLight.intensity = 55f;
            redLight.range = 2.5f;
        }

        private static void CreateUi(
            Transform parent,
            RoundController roundController,
            VisionController visionController,
            ItemUseController itemUseController,
            PlayerVitals playerVitals,
            PlayerVitals enemyVitals,
            ZombieHand playerHand)
        {
            GameObject canvasObject = new GameObject("PrototypeCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObject.transform.SetParent(parent);
            Canvas canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);

            GameObject eventSystem = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            eventSystem.transform.SetParent(parent);

            TMP_Text phase = CreateText(canvasObject.transform, "PhaseText", "Phase", 28, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(220f, -48f), new Vector2(400f, 42f), TextAlignmentOptions.Left);
            TMP_Text playerGesture = CreateText(canvasObject.transform, "PlayerGestureText", "Player", 24, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(280f, -92f), new Vector2(520f, 42f), TextAlignmentOptions.Left);
            TMP_Text enemyGesture = CreateText(canvasObject.transform, "EnemyGestureText", "Enemy: hidden", 24, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(280f, -132f), new Vector2(520f, 42f), TextAlignmentOptions.Left);
            TMP_Text itemText = CreateText(canvasObject.transform, "ItemText", "Item: none", 22, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(270f, -176f), new Vector2(540f, 42f), TextAlignmentOptions.Left);
            TMP_Text resultText = CreateText(canvasObject.transform, "ResultText", "", 30, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -72f), new Vector2(700f, 48f), TextAlignmentOptions.Center);
            TMP_Text organs = CreateText(canvasObject.transform, "OrgansText", "Organs", 24, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-220f, -48f), new Vector2(360f, 42f), TextAlignmentOptions.Right);
            TMP_Text enemyOrgans = CreateText(canvasObject.transform, "EnemyOrgansText", "Enemy organs", 24, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-246f, -90f), new Vector2(420f, 42f), TextAlignmentOptions.Right);
            TMP_Text debugText = CreateText(canvasObject.transform, "GestureDebugText", "", 18, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(300f, 160f), new Vector2(560f, 300f), TextAlignmentOptions.BottomLeft);

            Button advance = CreateButton(canvasObject.transform, "AdvanceButton", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 70f), new Vector2(170f, 58f), out TMP_Text advanceLabel);

            GameObject roundUiObject = new GameObject("RoundUI", typeof(RoundUIView));
            roundUiObject.transform.SetParent(canvasObject.transform);
            roundUiObject.GetComponent<RoundUIView>().EditorConfigure(roundController, visionController, itemUseController, phase, playerGesture, enemyGesture, itemText, advance, advanceLabel);

            GameObject resultUiObject = new GameObject("ResultUI", typeof(ResultUIView));
            resultUiObject.transform.SetParent(canvasObject.transform);
            resultUiObject.GetComponent<ResultUIView>().EditorConfigure(roundController, resultText);

            GameObject healthUiObject = new GameObject("HealthOrgansUI", typeof(HealthOrgansView));
            healthUiObject.transform.SetParent(canvasObject.transform);
            healthUiObject.GetComponent<HealthOrgansView>().EditorConfigure(playerVitals, enemyVitals, organs, enemyOrgans);

            GameObject debugUiObject = new GameObject("GestureDebugUI", typeof(GestureDebugView));
            debugUiObject.transform.SetParent(canvasObject.transform);
            debugUiObject.GetComponent<GestureDebugView>().EditorConfigure(playerHand, debugText);
        }

        private static TMP_Text CreateText(
            Transform parent,
            string name,
            string value,
            int fontSize,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 anchoredPosition,
            Vector2 size,
            TextAlignmentOptions alignment)
        {
            GameObject textObject = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            textObject.transform.SetParent(parent, false);
            RectTransform rect = textObject.GetComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.anchoredPosition = anchoredPosition;
            rect.sizeDelta = size;

            TextMeshProUGUI text = textObject.GetComponent<TextMeshProUGUI>();
            text.text = value;
            text.fontSize = fontSize;
            text.alignment = alignment;
            text.color = new Color(0.86f, 0.86f, 0.82f);
            text.raycastTarget = false;
            return text;
        }

        private static Button CreateButton(
            Transform parent,
            string name,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 anchoredPosition,
            Vector2 size,
            out TMP_Text label)
        {
            GameObject buttonObject = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            buttonObject.transform.SetParent(parent, false);
            RectTransform rect = buttonObject.GetComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.anchoredPosition = anchoredPosition;
            rect.sizeDelta = size;

            Image image = buttonObject.GetComponent<Image>();
            image.color = new Color(0.12f, 0.015f, 0.012f, 0.92f);
            Button button = buttonObject.GetComponent<Button>();
            ColorBlock colors = button.colors;
            colors.highlightedColor = new Color(0.45f, 0.04f, 0.035f, 0.95f);
            colors.pressedColor = new Color(0.65f, 0.03f, 0.02f, 1f);
            button.colors = colors;

            label = CreateText(buttonObject.transform, "Label", "Items", 24, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, TextAlignmentOptions.Center);
            label.rectTransform.offsetMin = Vector2.zero;
            label.rectTransform.offsetMax = Vector2.zero;
            return button;
        }

        private static Font GetDefaultFont()
        {
            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (font == null)
            {
                font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            }

            return font;
        }

        private static GameObject CreateCube(Transform parent, string name, Vector3 position, Vector3 scale, Material material)
        {
            GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube.name = name;
            cube.transform.SetParent(parent, false);
            cube.transform.localPosition = position;
            cube.transform.localScale = scale;
            cube.GetComponent<Renderer>().sharedMaterial = material;
            return cube;
        }

        private static Color GetMaterialColor(Material material, Color fallback)
        {
            if (material == null)
            {
                return fallback;
            }

            if (material.HasProperty("_BaseColor"))
            {
                return material.GetColor("_BaseColor");
            }

            return material.HasProperty("_Color") ? material.GetColor("_Color") : fallback;
        }

        private static void SavePrefab(GameObject root, string path)
        {
            PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
        }
    }
}
