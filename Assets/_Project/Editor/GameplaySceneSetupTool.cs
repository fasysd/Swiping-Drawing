using System.Collections.Generic;
using System.IO;
using Swiping.Buffs;
using Swiping.Combat;
using Swiping.Core;
using Swiping.Drawing;
using Swiping.Enemies;
using Swiping.Player;
using Swiping.Skills;
using Swiping.UI;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Swiping.Editor
{
    public static class GameplaySceneSetupTool
    {
        private const string ProjectRoot = "Assets/_Project";
        private const string MaterialsDir = ProjectRoot + "/Materials";
        private const string PrefabsDir = ProjectRoot + "/Prefabs";
        private const string ScriptableObjectsDir = ProjectRoot + "/ScriptableObjects";
        private const string ScenePath = "Assets/Scenes/GameplayScene.unity";

        private const string CircleSpritePath = "Packages/com.unity.2d.sprite/Editor/ObjectMenuCreation/DefaultAssets/Textures/v2/Circle.png";
        private const string CircleBorderSpritePath = "Packages/com.unity.2d.sprite/Editor/ObjectMenuCreation/DefaultAssets/Textures/CircleWithBorder.png";
        private const string SquareSpritePath = "Packages/com.unity.2d.sprite/Editor/ObjectMenuCreation/DefaultAssets/Textures/v2/Square.png";
        private const string TriangleSpritePath = "Packages/com.unity.2d.sprite/Editor/ObjectMenuCreation/DefaultAssets/Textures/v2/Triangle.png";
        private const string CapsuleSpritePath = "Packages/com.unity.2d.sprite/Editor/ObjectMenuCreation/DefaultAssets/Textures/v2/Capsule.png";
        private const string InputActionsPath = "Assets/Settings/InputSystem_Actions.inputactions";

        [MenuItem("Swiping/Build Complete Gameplay Scene")]
        public static void BuildAll()
        {
            // Bước 1: Tạo đầy đủ cấu trúc thư mục theo quy hoạch TDD
            EnsureFolders();

            // Bước 2: Tạo các Material 2.5D Lit (đổ bóng trên XZ) và Material cho vệt/kỹ năng
            Material sprite25DLitMat = CreateOrUpdate25DSpriteLitMaterial(MaterialsDir + "/M_Sprite25D_Lit.mat");
            Material groundMat = CreateOrUpdateSimpleLitMaterial(MaterialsDir + "/M_Ground25D.mat", new Color(0.24f, 0.29f, 0.25f, 1f));
            Material obstacleMat = CreateOrUpdateSimpleLitMaterial(MaterialsDir + "/M_Obstacle25D.mat", new Color(0.36f, 0.40f, 0.44f, 1f));
            Material slashTrailMat = CreateOrUpdateSpritesDefaultMaterial(MaterialsDir + "/M_SlashTrail.mat");
            Material drawInkTrailMat = CreateOrUpdateSpritesDefaultMaterial(MaterialsDir + "/M_DrawInkTrail.mat");
            Material skillAoeMat = CreateOrUpdateSpritesDefaultMaterial(MaterialsDir + "/M_SkillAoeSprite.mat");

            // Bước 3: Nạp Sprite mặc định của Unity và InputActionReference từ InputSystem_Actions
            Sprite circleSprite = AssetDatabase.LoadAssetAtPath<Sprite>(CircleSpritePath);
            Sprite circleBorderSprite = AssetDatabase.LoadAssetAtPath<Sprite>(CircleBorderSpritePath);
            Sprite squareSprite = AssetDatabase.LoadAssetAtPath<Sprite>(SquareSpritePath);
            Sprite triangleSprite = AssetDatabase.LoadAssetAtPath<Sprite>(TriangleSpritePath);
            Sprite capsuleSprite = AssetDatabase.LoadAssetAtPath<Sprite>(CapsuleSpritePath);
            Font defaultFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            InputActionReference moveAction = FindInputActionReference("Gameplay/Move");
            InputActionReference pointerAction = FindInputActionReference("Gameplay/PointerPosition");
            InputActionReference slashAction = FindInputActionReference("Gameplay/Slash");
            InputActionReference toggleAutoSlashAction = FindInputActionReference("Gameplay/ToggleAutoSlash");
            InputActionReference drawAction = FindInputActionReference("Gameplay/Draw");
            InputActionReference openBuffAction = FindInputActionReference("Gameplay/OpenBuffUI");
            InputActionReference pauseAction = FindInputActionReference("Gameplay/Pause");

            // Bước 4: Tạo các ScriptableObject cấu hình Player, DummyEnemy, 5 Gesture Template
            PlayerStatsConfigSO playerConfig = CreatePlayerStatsConfig();
            EnemyBaseStatsSO dummyStats = CreateDummyStatsConfig();
            List<GestureTemplateSO> gestures = CreateGestureTemplates();

            // Bước 5: Tạo 5 Prefab kỹ năng Vẽ (ghép hình từ sprite mặc định) và 5 DrawSkillDataSO
            List<DrawSkillDataSO> skills = CreateSkillsAndPrefabs(gestures, circleSprite, circleBorderSprite, squareSprite, triangleSprite, skillAoeMat);

            // Bước 6: Tạo 17 BuffCardSO (11 Stat + 5 Skill + 1 Reroll)
            List<BuffCardSO> allBuffCards = CreateAllBuffCards(skills);

            // Bước 7: Tạo Prefab Nhân vật, SlashHitbox, DummyEnemy và UI
            CreateSlashHitboxPrefab(circleSprite, slashTrailMat, skillAoeMat);
            CreatePlayerPrefab(capsuleSprite, circleSprite, sprite25DLitMat, skillAoeMat, playerConfig, moveAction);
            CreateDummyEnemyPrefab(capsuleSprite, squareSprite, sprite25DLitMat, dummyStats, defaultFont);
            CreateSkillSlotPrefab(squareSprite, defaultFont);
            CreateBuffCardPrefab(squareSprite, defaultFont);
            AssetDatabase.SaveAssets();

            SlashHitbox slashPrefab = AssetDatabase.LoadAssetAtPath<SlashHitbox>(PrefabsDir + "/Player/SlashHitbox.prefab");
            GameObject playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabsDir + "/Player/Player.prefab");
            DummyEnemy dummyPrefab = AssetDatabase.LoadAssetAtPath<DummyEnemy>(PrefabsDir + "/Enemies/DummyEnemy.prefab");
            SkillSlotView skillSlotPrefab = AssetDatabase.LoadAssetAtPath<SkillSlotView>(PrefabsDir + "/UI/SkillSlotItem.prefab");
            BuffCardItemView buffCardPrefab = AssetDatabase.LoadAssetAtPath<BuffCardItemView>(PrefabsDir + "/UI/BuffCardItem.prefab");

            // Bước 8: Dựng hoàn chỉnh GameplayScene.unity và gán tất cả [SerializeField]
            BuildGameplayScene(
                groundMat,
                obstacleMat,
                sprite25DLitMat,
                drawInkTrailMat,
                squareSprite,
                circleSprite,
                defaultFont,
                moveAction,
                pointerAction,
                slashAction,
                drawAction,
                openBuffAction,
                pauseAction,
                gestures,
                allBuffCards,
                slashPrefab,
                playerPrefab,
                dummyPrefab,
                skillSlotPrefab,
                buffCardPrefab);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[GameplaySceneSetupTool] Đã tạo hoàn chỉnh GameplayScene, ScriptableObjects, Materials và Prefabs!");
        }

        private static void EnsureFolders()
        {
            string[] folders =
            {
                ProjectRoot,
                MaterialsDir,
                PrefabsDir,
                PrefabsDir + "/Player",
                PrefabsDir + "/Skills",
                PrefabsDir + "/Enemies",
                PrefabsDir + "/UI",
                ScriptableObjectsDir,
                ScriptableObjectsDir + "/Player",
                ScriptableObjectsDir + "/Gestures",
                ScriptableObjectsDir + "/Skills",
                ScriptableObjectsDir + "/Buffs",
                ScriptableObjectsDir + "/Enemies"
            };

            foreach (string folder in folders)
            {
                if (!AssetDatabase.IsValidFolder(folder))
                {
                    string parent = Path.GetDirectoryName(folder).Replace('\\', '/');
                    string name = Path.GetFileName(folder);
                    AssetDatabase.CreateFolder(parent, name);
                }
            }
        }

        private static Material CreateOrUpdate25DSpriteLitMaterial(string path)
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            Shader shader = Shader.Find("Universal Render Pipeline/Simple Lit");
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            else
            {
                mat.shader = shader;
            }

            mat.SetFloat("_Surface", 0f);
            mat.SetFloat("_AlphaClip", 1f);
            mat.SetFloat("_Cutoff", 0.5f);
            mat.SetFloat("_Cull", 0f);
            mat.SetFloat("_ReceiveShadows", 1f);
            mat.SetFloat("_Smoothness", 0.1f);
            mat.EnableKeyword("_ALPHATEST_ON");
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material CreateOrUpdateSimpleLitMaterial(string path, Color color)
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            Shader shader = Shader.Find("Universal Render Pipeline/Simple Lit");
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            else
            {
                mat.shader = shader;
            }

            mat.SetColor("_BaseColor", color);
            mat.SetFloat("_Smoothness", 0.15f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material CreateOrUpdateSpritesDefaultMaterial(string path)
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            Shader shader = Shader.Find("Sprites/Default");
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            else
            {
                mat.shader = shader;
            }

            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static InputActionReference FindInputActionReference(string actionPath)
        {
            Object[] subAssets = AssetDatabase.LoadAllAssetsAtPath(InputActionsPath);
            foreach (Object obj in subAssets)
            {
                if (obj is InputActionReference reference && reference.action != null)
                {
                    string fullName = reference.action.actionMap.name + "/" + reference.action.name;
                    if (fullName == actionPath)
                    {
                        return reference;
                    }
                }
            }

            Debug.LogWarning($"[GameplaySceneSetupTool] Không tìm thấy InputActionReference: {actionPath}");
            return null;
        }

        private static T CreateOrLoadSO<T>(string path) where T : ScriptableObject
        {
            T asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<T>();
                AssetDatabase.CreateAsset(asset, path);
            }

            return asset;
        }

        private static PlayerStatsConfigSO CreatePlayerStatsConfig()
        {
            PlayerStatsConfigSO so = CreateOrLoadSO<PlayerStatsConfigSO>(ScriptableObjectsDir + "/Player/DefaultPlayerStatsConfig.asset");
            EditorUtility.SetDirty(so);
            return so;
        }

        private static EnemyBaseStatsSO CreateDummyStatsConfig()
        {
            EnemyBaseStatsSO so = CreateOrLoadSO<EnemyBaseStatsSO>(ScriptableObjectsDir + "/Enemies/DummyEnemyBaseStats.asset");
            EditorUtility.SetDirty(so);
            return so;
        }

        private static List<GestureTemplateSO> CreateGestureTemplates()
        {
            List<GestureTemplateSO> list = new List<GestureTemplateSO>();

            // 1. Hình Tròn (Circle) - Khép kín
            GestureTemplateSO circle = CreateOrLoadSO<GestureTemplateSO>(ScriptableObjectsDir + "/Gestures/Gesture_Circle.asset");
            List<Vector2> circlePts = new List<Vector2>();
            for (int i = 0; i <= 40; i++)
            {
                float angle = (90f - i * (360f / 40f)) * Mathf.Deg2Rad;
                circlePts.Add(new Vector2(Mathf.Cos(angle) * 100f, Mathf.Sin(angle) * 100f));
            }
            circle.SetTemplateData("Circle", true, 0.35f, circlePts);
            EditorUtility.SetDirty(circle);
            list.Add(circle);

            // 2. Hình Tam Giác (Triangle) - Khép kín
            GestureTemplateSO triangle = CreateOrLoadSO<GestureTemplateSO>(ScriptableObjectsDir + "/Gestures/Gesture_Triangle.asset");
            List<Vector2> triPts = new List<Vector2>();
            Vector2[] triVerts =
            {
                new Vector2(0f, 100f),
                new Vector2(86.6f, -50f),
                new Vector2(-86.6f, -50f),
                new Vector2(0f, 100f)
            };
            SamplePolyline(triVerts, 12, triPts);
            triangle.SetTemplateData("Triangle", true, 0.35f, triPts);
            EditorUtility.SetDirty(triangle);
            list.Add(triangle);

            // 3. Hình Chữ Z (ZShape) - Hở
            GestureTemplateSO zShape = CreateOrLoadSO<GestureTemplateSO>(ScriptableObjectsDir + "/Gestures/Gesture_ZShape.asset");
            List<Vector2> zPts = new List<Vector2>();
            Vector2[] zVerts =
            {
                new Vector2(-90f, 90f),
                new Vector2(90f, 90f),
                new Vector2(-90f, -90f),
                new Vector2(90f, -90f)
            };
            SamplePolyline(zVerts, 12, zPts);
            zShape.SetTemplateData("Z-Shape", false, 0.35f, zPts);
            EditorUtility.SetDirty(zShape);
            list.Add(zShape);

            // 4. Hình Ngôi Sao 5 cánh (Star) - Khép kín
            GestureTemplateSO star = CreateOrLoadSO<GestureTemplateSO>(ScriptableObjectsDir + "/Gestures/Gesture_Star.asset");
            List<Vector2> starPts = new List<Vector2>();
            float[] starAnglesDeg = { -126f, 90f, -54f, 162f, 18f, -126f };
            Vector2[] starVerts = new Vector2[starAnglesDeg.Length];
            for (int i = 0; i < starAnglesDeg.Length; i++)
            {
                float rad = starAnglesDeg[i] * Mathf.Deg2Rad;
                starVerts[i] = new Vector2(Mathf.Cos(rad) * 100f, Mathf.Sin(rad) * 100f);
            }
            SamplePolyline(starVerts, 10, starPts);
            star.SetTemplateData("Star", true, 0.35f, starPts);
            EditorUtility.SetDirty(star);
            list.Add(star);

            // 5. Ký tự & (Ampersand) - Hở
            GestureTemplateSO ampersand = CreateOrLoadSO<GestureTemplateSO>(ScriptableObjectsDir + "/Gestures/Gesture_Ampersand.asset");
            List<Vector2> ampPts = new List<Vector2>();
            Vector2[] ampControl =
            {
                new Vector2(65f, -85f),
                new Vector2(15f, -20f),
                new Vector2(-28f, 35f),
                new Vector2(-22f, 82f),
                new Vector2(16f, 95f),
                new Vector2(38f, 65f),
                new Vector2(8f, 18f),
                new Vector2(-55f, -25f),
                new Vector2(-68f, -72f),
                new Vector2(-20f, -98f),
                new Vector2(40f, -78f),
                new Vector2(85f, -15f)
            };
            SamplePolyline(ampControl, 4, ampPts);
            ampersand.SetTemplateData("Ampersand", false, 0.45f, ampPts);
            EditorUtility.SetDirty(ampersand);
            list.Add(ampersand);

            return list;
        }

        private static void SamplePolyline(Vector2[] vertices, int stepsPerSegment, List<Vector2> output)
        {
            output.Clear();
            for (int i = 0; i < vertices.Length - 1; i++)
            {
                int startStep = i == 0 ? 0 : 1;
                for (int s = startStep; s <= stepsPerSegment; s++)
                {
                    float t = s / (float)stepsPerSegment;
                    output.Add(Vector2.Lerp(vertices[i], vertices[i + 1], t));
                }
            }
        }

        private static List<DrawSkillDataSO> CreateSkillsAndPrefabs(
            List<GestureTemplateSO> gestures,
            Sprite circle,
            Sprite circleBorder,
            Sprite square,
            Sprite triangle,
            Material skillAoeMat)
        {
            int attackLayer = LayerMask.NameToLayer("PlayerAttack");
            List<DrawSkillDataSO> skillAssets = new List<DrawSkillDataSO>();

            // 1. Vòng Hộ Thân (InkWard) - Hình Tròn
            DrawSkillInstanceBase inkWardPrefab = CreateInkWardPrefab(attackLayer, circle, circleBorder, skillAoeMat);
            skillAssets.Add(CreateSkillDataAsset(
                ScriptableObjectsDir + "/Skills/Skill_InkWard.asset",
                "ink_ward", "Vòng Hộ Thân", "O", new Color(0.25f, 0.78f, 1f, 1f),
                gestures[0], inkWardPrefab, 4f, 2f, 5.5f));

            // 2. Tam Giác Trảm (TriBladeSeal) - Hình Tam Giác
            DrawSkillInstanceBase triBladePrefab = CreateTriBladePrefab(attackLayer, triangle, square, skillAoeMat);
            skillAssets.Add(CreateSkillDataAsset(
                ScriptableObjectsDir + "/Skills/Skill_TriBladeSeal.asset",
                "tri_blade_seal", "Tam Giác Trảm", "Δ", new Color(0.35f, 0.95f, 0.55f, 1f),
                gestures[1], triBladePrefab, 6f, 2.2f, 6f));

            // 3. Lôi Ấn Z (ThunderstrikeZ) - Ghép 3 thanh Square chữ Z
            DrawSkillInstanceBase thunderZPrefab = CreateThunderZPrefab(attackLayer, square, skillAoeMat);
            skillAssets.Add(CreateSkillDataAsset(
                ScriptableObjectsDir + "/Skills/Skill_ThunderstrikeZ.asset",
                "thunderstrike_z", "Lôi Ấn Z", "Z", new Color(1f, 0.85f, 0.20f, 1f),
                gestures[2], thunderZPrefab, 8f, 2.5f, 6.5f));

            // 4. Tinh Trận Hủy Diệt (AstralStarfall) - Ghép 5 đỉnh Triangle + Circle trung tâm
            DrawSkillInstanceBase starfallPrefab = CreateStarfallPrefab(attackLayer, triangle, circle, circleBorder, skillAoeMat);
            skillAssets.Add(CreateSkillDataAsset(
                ScriptableObjectsDir + "/Skills/Skill_AstralStarfall.asset",
                "astral_starfall", "Tinh Trận Hủy Diệt", "★", new Color(1f, 0.45f, 0.80f, 1f),
                gestures[3], starfallPrefab, 12f, 3f, 7.5f));

            // 5. Xoáy Mực Hỗn Nguyên (InkSingularity) - Ghép vòng lồng + lõi xoáy
            DrawSkillInstanceBase singularityPrefab = CreateSingularityPrefab(attackLayer, circle, circleBorder, square, skillAoeMat);
            skillAssets.Add(CreateSkillDataAsset(
                ScriptableObjectsDir + "/Skills/Skill_InkSingularity.asset",
                "ink_singularity", "Xoáy Mực Hỗn Nguyên", "&", new Color(0.65f, 0.35f, 1f, 1f),
                gestures[4], singularityPrefab, 16f, 3f, 8f));

            return skillAssets;
        }

        private static DrawSkillDataSO CreateSkillDataAsset(
            string path,
            string id,
            string displayName,
            string shapeLabel,
            Color accent,
            GestureTemplateSO gesture,
            DrawSkillInstanceBase prefab,
            float cooldown,
            float minSize,
            float maxSize)
        {
            DrawSkillDataSO so = CreateOrLoadSO<DrawSkillDataSO>(path);
            SerializedObject ser = new SerializedObject(so);
            ser.FindProperty("_skillId").stringValue = id;
            ser.FindProperty("_displayName").stringValue = displayName;
            ser.FindProperty("_shapeLabel").stringValue = shapeLabel;
            ser.FindProperty("_accentColor").colorValue = accent;
            ser.FindProperty("_gestureTemplate").objectReferenceValue = gesture;
            ser.FindProperty("_skillPrefab").objectReferenceValue = prefab;
            ser.FindProperty("_baseCooldown").floatValue = cooldown;
            ser.FindProperty("_minWorldSize").floatValue = minSize;
            ser.FindProperty("_maxWorldSize").floatValue = maxSize;
            ser.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(so);
            return so;
        }

        private static SpriteRenderer CreateXZPrimitiveSprite(
            Transform parent,
            string name,
            Sprite sprite,
            Material mat,
            Color color,
            Vector3 localPos,
            float yawDegrees,
            Vector2 worldSizeXZ)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.Euler(90f, yawDegrees, 0f);

            float spriteW = sprite != null && sprite.bounds.size.x > 0.001f ? sprite.bounds.size.x : 1f;
            float spriteH = sprite != null && sprite.bounds.size.y > 0.001f ? sprite.bounds.size.y : 1f;
            go.transform.localScale = new Vector3(worldSizeXZ.x / spriteW, worldSizeXZ.y / spriteH, 1f);

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sharedMaterial = mat;
            sr.color = color;
            sr.shadowCastingMode = ShadowCastingMode.Off;
            sr.receiveShadows = false;
            return sr;
        }

        private static Rigidbody ConfigureKinematicTriggerBody(GameObject go)
        {
            Rigidbody rb = go.AddComponent<Rigidbody>();
            rb.useGravity = false;
            rb.isKinematic = true;
            rb.interpolation = RigidbodyInterpolation.None;
            return rb;
        }

        private static DrawSkillInstanceBase CreateInkWardPrefab(int layer, Sprite circle, Sprite circleBorder, Material mat)
        {
            GameObject root = new GameObject("Skill_InkWard");
            root.layer = layer;
            Rigidbody rb = ConfigureKinematicTriggerBody(root);
            SphereCollider col = root.AddComponent<SphereCollider>();
            col.isTrigger = true;
            col.radius = 0.5f;

            GameObject visualRoot = new GameObject("VisualRoot");
            visualRoot.transform.SetParent(root.transform, false);
            SpriteRenderer fill = CreateXZPrimitiveSprite(visualRoot.transform, "FillCircle", circle, mat, new Color(0.25f, 0.78f, 1f, 0.35f), new Vector3(0f, 0.03f, 0f), 0f, Vector2.one);
            SpriteRenderer ring = CreateXZPrimitiveSprite(visualRoot.transform, "BorderCircle", circleBorder != null ? circleBorder : circle, mat, new Color(0.45f, 0.92f, 1f, 0.9f), new Vector3(0f, 0.04f, 0f), 0f, Vector2.one);

            InkWardSkill skill = root.AddComponent<InkWardSkill>();
            SerializedObject ser = new SerializedObject(skill);
            ser.FindProperty("_triggerCollider").objectReferenceValue = col;
            ser.FindProperty("_rb").objectReferenceValue = rb;
            ser.FindProperty("_visualRoot").objectReferenceValue = visualRoot.transform;
            SerializedProperty arr = ser.FindProperty("_visualRenderers");
            arr.arraySize = 2;
            arr.GetArrayElementAtIndex(0).objectReferenceValue = fill;
            arr.GetArrayElementAtIndex(1).objectReferenceValue = ring;
            ser.ApplyModifiedPropertiesWithoutUndo();

            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, PrefabsDir + "/Skills/Skill_InkWard.prefab");
            Object.DestroyImmediate(root);
            return saved.GetComponent<InkWardSkill>();
        }

        private static DrawSkillInstanceBase CreateTriBladePrefab(int layer, Sprite triangle, Sprite square, Material mat)
        {
            GameObject root = new GameObject("Skill_TriBladeSeal");
            root.layer = layer;
            Rigidbody rb = ConfigureKinematicTriggerBody(root);
            SphereCollider col = root.AddComponent<SphereCollider>();
            col.isTrigger = true;
            col.radius = 0.5f;

            GameObject visualRoot = new GameObject("RotatingSeal");
            visualRoot.transform.SetParent(root.transform, false);
            SpriteRenderer baseTri = CreateXZPrimitiveSprite(visualRoot.transform, "TriangleCore", triangle, mat, new Color(0.35f, 0.95f, 0.55f, 0.32f), new Vector3(0f, 0.03f, 0f), 0f, new Vector2(0.95f, 0.95f));

            List<SpriteRenderer> renderers = new List<SpriteRenderer> { baseTri };
            for (int i = 0; i < 3; i++)
            {
                float angle = i * 120f;
                float rad = angle * Mathf.Deg2Rad;
                Vector3 bladePos = new Vector3(Mathf.Sin(rad) * 0.36f, 0.045f, Mathf.Cos(rad) * 0.36f);
                SpriteRenderer blade = CreateXZPrimitiveSprite(visualRoot.transform, $"Blade_{i}", square, mat, new Color(0.55f, 1f, 0.70f, 0.90f), bladePos, angle + 90f, new Vector2(0.55f, 0.08f));
                renderers.Add(blade);
            }

            TriBladeSealSkill skill = root.AddComponent<TriBladeSealSkill>();
            SerializedObject ser = new SerializedObject(skill);
            ser.FindProperty("_triggerCollider").objectReferenceValue = col;
            ser.FindProperty("_rb").objectReferenceValue = rb;
            ser.FindProperty("_rotatingSealVisual").objectReferenceValue = visualRoot.transform;
            SerializedProperty arr = ser.FindProperty("_visualRenderers");
            arr.arraySize = renderers.Count;
            for (int i = 0; i < renderers.Count; i++) arr.GetArrayElementAtIndex(i).objectReferenceValue = renderers[i];
            ser.ApplyModifiedPropertiesWithoutUndo();

            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, PrefabsDir + "/Skills/Skill_TriBladeSeal.prefab");
            Object.DestroyImmediate(root);
            return saved.GetComponent<TriBladeSealSkill>();
        }

        private static DrawSkillInstanceBase CreateThunderZPrefab(int layer, Sprite square, Material mat)
        {
            GameObject root = new GameObject("Skill_ThunderstrikeZ");
            root.layer = layer;
            Rigidbody rb = ConfigureKinematicTriggerBody(root);

            // Ghép 3 thanh chữ Z: Trên ngang, Đường chéo, Dưới ngang — mỗi thanh có Sprite + BoxCollider Trigger riêng
            (string name, Vector3 pos, float yaw, Vector2 size)[] segments =
            {
                ("TopBar", new Vector3(0f, 0.04f, 0.38f), 0f, new Vector2(0.90f, 0.18f)),
                ("DiagonalBar", new Vector3(0f, 0.045f, 0f), 45f, new Vector2(1.18f, 0.18f)),
                ("BottomBar", new Vector3(0f, 0.04f, -0.38f), 0f, new Vector2(0.90f, 0.18f))
            };

            List<Collider> triggers = new List<Collider>();
            List<SpriteRenderer> renderers = new List<SpriteRenderer>();

            foreach (var seg in segments)
            {
                GameObject segGo = new GameObject(seg.name);
                segGo.layer = layer;
                segGo.transform.SetParent(root.transform, false);
                segGo.transform.localPosition = seg.pos;
                segGo.transform.localRotation = Quaternion.Euler(0f, seg.yaw, 0f);

                BoxCollider box = segGo.AddComponent<BoxCollider>();
                box.isTrigger = true;
                box.size = new Vector3(seg.size.x, 1.2f, seg.size.y);
                triggers.Add(box);

                SpriteRenderer sr = CreateXZPrimitiveSprite(segGo.transform, "Visual", square, mat, new Color(1f, 0.88f, 0.2f, 0.90f), Vector3.zero, 0f, seg.size);
                renderers.Add(sr);
            }

            ThunderstrikeZSkill skill = root.AddComponent<ThunderstrikeZSkill>();
            SerializedObject ser = new SerializedObject(skill);
            ser.FindProperty("_rb").objectReferenceValue = rb;
            SerializedProperty trigArr = ser.FindProperty("_zSegmentTriggers");
            trigArr.arraySize = triggers.Count;
            for (int i = 0; i < triggers.Count; i++) trigArr.GetArrayElementAtIndex(i).objectReferenceValue = triggers[i];

            SerializedProperty visArr = ser.FindProperty("_visualRenderers");
            visArr.arraySize = renderers.Count;
            for (int i = 0; i < renderers.Count; i++) visArr.GetArrayElementAtIndex(i).objectReferenceValue = renderers[i];
            ser.ApplyModifiedPropertiesWithoutUndo();

            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, PrefabsDir + "/Skills/Skill_ThunderstrikeZ.prefab");
            Object.DestroyImmediate(root);
            return saved.GetComponent<ThunderstrikeZSkill>();
        }

        private static DrawSkillInstanceBase CreateStarfallPrefab(int layer, Sprite triangle, Sprite circle, Sprite circleBorder, Material mat)
        {
            GameObject root = new GameObject("Skill_AstralStarfall");
            root.layer = layer;
            Rigidbody rb = ConfigureKinematicTriggerBody(root);
            SphereCollider col = root.AddComponent<SphereCollider>();
            col.isTrigger = true;
            col.radius = 0.5f;

            GameObject starRoot = new GameObject("StarVisualRoot");
            starRoot.transform.SetParent(root.transform, false);

            // Vòng định vị ngoài + lõi nổ trung tâm + 5 cánh tam giác ghép thành Ngôi Sao
            CreateXZPrimitiveSprite(starRoot.transform, "OuterRing", circleBorder != null ? circleBorder : circle, mat, new Color(1f, 0.45f, 0.85f, 0.30f), new Vector3(0f, 0.025f, 0f), 0f, Vector2.one);
            SpriteRenderer centerBurst = CreateXZPrimitiveSprite(starRoot.transform, "CenterCore", circle, mat, new Color(1f, 0.65f, 0.92f, 0.55f), new Vector3(0f, 0.04f, 0f), 0f, new Vector2(0.42f, 0.42f));

            List<SpriteRenderer> arms = new List<SpriteRenderer>();
            for (int i = 0; i < 5; i++)
            {
                float yaw = i * 72f;
                float rad = yaw * Mathf.Deg2Rad;
                Vector3 armPos = new Vector3(Mathf.Sin(rad) * 0.28f, 0.035f, Mathf.Cos(rad) * 0.28f);
                SpriteRenderer arm = CreateXZPrimitiveSprite(starRoot.transform, $"StarPoint_{i}", triangle, mat, new Color(1f, 0.45f, 0.82f, 0.70f), armPos, yaw, new Vector2(0.32f, 0.45f));
                arms.Add(arm);
            }

            AstralStarfallSkill skill = root.AddComponent<AstralStarfallSkill>();
            SerializedObject ser = new SerializedObject(skill);
            ser.FindProperty("_triggerCollider").objectReferenceValue = col;
            ser.FindProperty("_rb").objectReferenceValue = rb;
            ser.FindProperty("_starVisualRoot").objectReferenceValue = starRoot.transform;
            ser.FindProperty("_centerBurstRenderer").objectReferenceValue = centerBurst;
            SerializedProperty arr = ser.FindProperty("_starArmRenderers");
            arr.arraySize = arms.Count;
            for (int i = 0; i < arms.Count; i++) arr.GetArrayElementAtIndex(i).objectReferenceValue = arms[i];
            ser.ApplyModifiedPropertiesWithoutUndo();

            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, PrefabsDir + "/Skills/Skill_AstralStarfall.prefab");
            Object.DestroyImmediate(root);
            return saved.GetComponent<AstralStarfallSkill>();
        }

        private static DrawSkillInstanceBase CreateSingularityPrefab(int layer, Sprite circle, Sprite circleBorder, Sprite square, Material mat)
        {
            GameObject root = new GameObject("Skill_InkSingularity");
            root.layer = layer;
            Rigidbody rb = ConfigureKinematicTriggerBody(root);
            SphereCollider col = root.AddComponent<SphereCollider>();
            col.isTrigger = true;
            col.radius = 0.5f;

            GameObject vortexRoot = new GameObject("VortexVisualRoot");
            vortexRoot.transform.SetParent(root.transform, false);

            // Ghép 2 vòng lồng kiểu '&' + lõi mực đen + 2 thanh xoáy chữ thập
            SpriteRenderer outerRing = CreateXZPrimitiveSprite(vortexRoot.transform, "OuterVortex", circleBorder != null ? circleBorder : circle, mat, new Color(0.60f, 0.30f, 1f, 0.75f), new Vector3(0f, 0.03f, 0f), 0f, Vector2.one);
            SpriteRenderer upperLoop = CreateXZPrimitiveSprite(vortexRoot.transform, "AmpersandUpperLoop", circleBorder != null ? circleBorder : circle, mat, new Color(0.75f, 0.48f, 1f, 0.85f), new Vector3(0f, 0.035f, 0.16f), 0f, new Vector2(0.45f, 0.45f));
            SpriteRenderer core = CreateXZPrimitiveSprite(vortexRoot.transform, "SingularityCore", circle, mat, new Color(0.12f, 0.05f, 0.22f, 0.88f), new Vector3(0f, 0.04f, -0.05f), 0f, new Vector2(0.50f, 0.50f));
            SpriteRenderer bar1 = CreateXZPrimitiveSprite(vortexRoot.transform, "SwirlBarA", square, mat, new Color(0.80f, 0.55f, 1f, 0.75f), new Vector3(0f, 0.045f, 0f), 45f, new Vector2(0.82f, 0.08f));
            SpriteRenderer bar2 = CreateXZPrimitiveSprite(vortexRoot.transform, "SwirlBarB", square, mat, new Color(0.80f, 0.55f, 1f, 0.75f), new Vector3(0f, 0.045f, 0f), -45f, new Vector2(0.82f, 0.08f));

            InkSingularitySkill skill = root.AddComponent<InkSingularitySkill>();
            SerializedObject ser = new SerializedObject(skill);
            ser.FindProperty("_triggerCollider").objectReferenceValue = col;
            ser.FindProperty("_rb").objectReferenceValue = rb;
            ser.FindProperty("_vortexVisualRoot").objectReferenceValue = vortexRoot.transform;
            SerializedProperty arr = ser.FindProperty("_visualRenderers");
            arr.arraySize = 5;
            arr.GetArrayElementAtIndex(0).objectReferenceValue = outerRing;
            arr.GetArrayElementAtIndex(1).objectReferenceValue = upperLoop;
            arr.GetArrayElementAtIndex(2).objectReferenceValue = core;
            arr.GetArrayElementAtIndex(3).objectReferenceValue = bar1;
            arr.GetArrayElementAtIndex(4).objectReferenceValue = bar2;
            ser.ApplyModifiedPropertiesWithoutUndo();

            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, PrefabsDir + "/Skills/Skill_InkSingularity.prefab");
            Object.DestroyImmediate(root);
            return saved.GetComponent<InkSingularitySkill>();
        }

        private static List<BuffCardSO> CreateAllBuffCards(List<DrawSkillDataSO> skills)
        {
            List<BuffCardSO> pool = new List<BuffCardSO>();

            // 11 Thẻ Chỉ Số theo đúng bảng cân bằng GDD
            pool.Add(CreateStatBuffCard("Buff_Stat_MaxHP", "max_hp", "Sinh Lực dồi dào", "+25 Máu tối đa (đồng thời hồi +25 HP)", StatType.MaxHP, 25f, 25f));
            pool.Add(CreateStatBuffCard("Buff_Stat_HPRegen", "hp_regen", "Hồi Phục Bền Bỉ", "+0.4 Hồi máu / giây", StatType.HPRegen, 0.4f, 0f));
            pool.Add(CreateStatBuffCard("Buff_Stat_Armor", "armor", "Giáp Mực Cứng", "+4 Giáp", StatType.Armor, 4f, 0f));
            pool.Add(CreateStatBuffCard("Buff_Stat_MoveSpeed", "move_speed", "Bước Chân Nhẹ Nhàng", "+15 px/s Tốc độ di chuyển", StatType.MoveSpeed, 15f, 0f));
            pool.Add(CreateStatBuffCard("Buff_Stat_ATK", "atk", "Nét Chém Sắc Bén", "+5 Tấn công (ATK)", StatType.ATK, 5f, 0f));
            pool.Add(CreateStatBuffCard("Buff_Stat_CritChance", "crit_chance", "Nhãn Quan Chuẩn Xác", "+4% Tỉ lệ chí mạng (trần 100%)", StatType.CritChance, 0.04f, 0f));
            pool.Add(CreateStatBuffCard("Buff_Stat_CritDamage", "crit_damage", "Đòn Chí Mạng Nặng", "+15% Sát thương chí mạng", StatType.CritDamage, 0.15f, 0f));
            pool.Add(CreateStatBuffCard("Buff_Stat_MaxInk", "max_ink", "Bình Mực Rộng", "+20 Mực tối đa", StatType.MaxInk, 20f, 0f));
            pool.Add(CreateStatBuffCard("Buff_Stat_InkRegen", "ink_regen", "Dòng Mực Tuôn Trào", "+2.5 Hồi mực / giây", StatType.InkRegen, 2.5f, 0f));
            pool.Add(CreateStatBuffCard("Buff_Stat_SkillPower", "skill_power", "Bút Pháp Thần Sầu", "+10% Sát thương kỹ năng", StatType.SkillPower, 0.10f, 0f));
            pool.Add(CreateStatBuffCard("Buff_Stat_CDR", "cdr", "Vẽ Nhanh Như Chớp", "+5% Giảm hồi chiêu (trần 50%)", StatType.CooldownReduction, 0.05f, 0f));

            // 5 Thẻ Kỹ Năng Vẽ (tối đa 5 thẻ/kỹ năng)
            string[] skillDescs =
            {
                "Vẽ Tròn (O): Xung kích đẩy lùi + cộng Khiên vào bể chung (CD 4s)",
                "Vẽ Tam Giác (Δ): Ấn xoay gây sát thương đa nhịp (CD 6s)",
                "Vẽ Chữ Z (Z): Sét nổ bùng nổ kèm Làm choáng (CD 8s)",
                "Vẽ Ngôi Sao (★): Làm chậm, nổ liên hoàn đỉnh sao + nổ lớn (CD 12s)",
                "Vẽ Ký tự & (&): Hố đen hút liên tục + nổ kết liễu (CD 16s)"
            };

            for (int i = 0; i < skills.Count; i++)
            {
                DrawSkillDataSO skill = skills[i];
                SkillBuffCardSO card = CreateOrLoadSO<SkillBuffCardSO>($"{ScriptableObjectsDir}/Buffs/Buff_Skill_{skill.name}.asset");
                SerializedObject ser = new SerializedObject(card);
                ser.FindProperty("_cardId").stringValue = "skill_" + skill.SkillId;
                ser.FindProperty("_title").stringValue = skill.DisplayName;
                ser.FindProperty("_description").stringValue = skillDescs[i];
                ser.FindProperty("_targetSkill").objectReferenceValue = skill;
                ser.FindProperty("_maxStacks").intValue = 5;
                ser.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(card);
                pool.Add(card);
            }

            // 1 Thẻ Tiện Ích (+3 Làm mới)
            RerollUtilityCardSO rerollCard = CreateOrLoadSO<RerollUtilityCardSO>(ScriptableObjectsDir + "/Buffs/Buff_Utility_Reroll.asset");
            SerializedObject rerollSer = new SerializedObject(rerollCard);
            rerollSer.FindProperty("_cardId").stringValue = "utility_reroll_3";
            rerollSer.FindProperty("_title").stringValue = "Kho Dự Trữ Mực (+3 Làm mới)";
            rerollSer.FindProperty("_description").stringValue = "Nhận thêm +3 lượt Làm mới thẻ trong trận đấu hiện tại.";
            rerollSer.FindProperty("_bonusRerolls").intValue = 3;
            rerollSer.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(rerollCard);
            pool.Add(rerollCard);

            return pool;
        }

        private static StatBuffCardSO CreateStatBuffCard(
            string fileName,
            string id,
            string title,
            string desc,
            StatType statType,
            float flatBonus,
            float maxHpCurrentBonus)
        {
            StatBuffCardSO card = CreateOrLoadSO<StatBuffCardSO>($"{ScriptableObjectsDir}/Buffs/{fileName}.asset");
            SerializedObject ser = new SerializedObject(card);
            ser.FindProperty("_cardId").stringValue = id;
            ser.FindProperty("_title").stringValue = title;
            ser.FindProperty("_description").stringValue = desc;
            ser.FindProperty("_statType").enumValueIndex = (int)statType;
            ser.FindProperty("_fixedBonus").floatValue = flatBonus;
            ser.FindProperty("_bonusCurrentHpIfMaxHp").floatValue = maxHpCurrentBonus;
            ser.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(card);
            return card;
        }

        private static SlashHitbox CreateSlashHitboxPrefab(Sprite circle, Material trailMat, Material indicatorMat)
        {
            GameObject go = new GameObject("SlashHitbox");
            go.layer = LayerMask.NameToLayer("PlayerAttack");

            Rigidbody rb = ConfigureKinematicTriggerBody(go);
            SphereCollider col = go.AddComponent<SphereCollider>();
            col.isTrigger = true;
            col.radius = 0.45f;

            TrailRenderer trail = go.AddComponent<TrailRenderer>();
            trail.time = 0.16f;
            trail.startWidth = 0.28f;
            trail.endWidth = 0.02f;
            trail.sharedMaterial = trailMat;
            trail.startColor = new Color(1f, 0.95f, 0.65f, 0.95f);
            trail.endColor = new Color(1f, 0.55f, 0.2f, 0f);
            trail.alignment = LineAlignment.TransformZ;
            go.transform.rotation = Quaternion.Euler(90f, 0f, 0f);

            SpriteRenderer indicator = CreateXZPrimitiveSprite(go.transform, "CursorVisual", circle, indicatorMat, new Color(1f, 0.9f, 0.45f, 0.65f), Vector3.zero, 0f, new Vector2(0.45f, 0.45f));
            // Do go đã xoay X=90, đặt visual localRotation về identity
            indicator.transform.localRotation = Quaternion.identity;

            SlashHitbox slash = go.AddComponent<SlashHitbox>();
            SerializedObject ser = new SerializedObject(slash);
            ser.FindProperty("_triggerCollider").objectReferenceValue = col;
            ser.FindProperty("_rb").objectReferenceValue = rb;
            ser.FindProperty("_trailRenderer").objectReferenceValue = trail;
            ser.FindProperty("_visualIndicator").objectReferenceValue = indicator;
            ser.ApplyModifiedPropertiesWithoutUndo();

            GameObject saved = PrefabUtility.SaveAsPrefabAsset(go, PrefabsDir + "/Player/SlashHitbox.prefab");
            Object.DestroyImmediate(go);
            return saved.GetComponent<SlashHitbox>();
        }

        private static GameObject CreatePlayerPrefab(
            Sprite capsuleSprite,
            Sprite circleSprite,
            Material sprite25DLitMat,
            Material aoeMat,
            PlayerStatsConfigSO config,
            InputActionReference moveAction)
        {
            GameObject root = new GameObject("Player");
            root.layer = LayerMask.NameToLayer("Player");

            Rigidbody rb = root.AddComponent<Rigidbody>();
            rb.useGravity = false;
            rb.constraints = RigidbodyConstraints.FreezePositionY | RigidbodyConstraints.FreezeRotation;
            rb.interpolation = RigidbodyInterpolation.Interpolate;

            CapsuleCollider col = root.AddComponent<CapsuleCollider>();
            col.center = new Vector3(0f, 0.6f, 0f);
            col.radius = 0.35f;
            col.height = 1.2f;

            // Sprite 2D dựng đứng vuông góc mặt phẳng XZ, đổ bóng 3D
            GameObject visualGo = new GameObject("VisualSprite25D");
            visualGo.transform.SetParent(root.transform, false);
            visualGo.transform.localPosition = new Vector3(0f, 0.65f, 0f);
            float capW = capsuleSprite != null ? capsuleSprite.bounds.size.x : 1f;
            float capH = capsuleSprite != null ? capsuleSprite.bounds.size.y : 2f;
            visualGo.transform.localScale = new Vector3(0.75f / capW, 1.3f / capH, 1f);

            SpriteRenderer sr = visualGo.AddComponent<SpriteRenderer>();
            sr.sprite = capsuleSprite;
            sr.sharedMaterial = sprite25DLitMat;
            sr.color = new Color(0.25f, 0.72f, 1f, 1f);
            sr.shadowCastingMode = ShadowCastingMode.On;
            sr.receiveShadows = true;

            // Vòng chân trên XZ để nhìn rõ vị trí đứng
            CreateXZPrimitiveSprite(root.transform, "FootRing", circleSprite, aoeMat, new Color(0.25f, 0.72f, 1f, 0.35f), new Vector3(0f, 0.02f, 0f), 0f, new Vector2(0.8f, 0.8f));

            PlayerExperience exp = root.AddComponent<PlayerExperience>();
            PlayerStats stats = root.AddComponent<PlayerStats>();
            PlayerHealthAndShield health = root.AddComponent<PlayerHealthAndShield>();
            PlayerInk ink = root.AddComponent<PlayerInk>();
            PlayerMovement movement = root.AddComponent<PlayerMovement>();

            SerializedObject statsSer = new SerializedObject(stats);
            statsSer.FindProperty("_config").objectReferenceValue = config;
            statsSer.FindProperty("_experience").objectReferenceValue = exp;
            statsSer.ApplyModifiedPropertiesWithoutUndo();

            Animator anim = visualGo.AddComponent<Animator>();
            CharacterAnimatorController charAnim = root.AddComponent<CharacterAnimatorController>();
            SerializedObject charAnimSer = new SerializedObject(charAnim);
            charAnimSer.FindProperty("_animator").objectReferenceValue = anim;
            charAnimSer.ApplyModifiedPropertiesWithoutUndo();

            SerializedObject moveSer = new SerializedObject(movement);
            moveSer.FindProperty("_rb").objectReferenceValue = rb;
            moveSer.FindProperty("_stats").objectReferenceValue = stats;
            moveSer.FindProperty("_characterAnimator").objectReferenceValue = charAnim;
            moveSer.FindProperty("_moveAction").objectReferenceValue = moveAction;
            moveSer.ApplyModifiedPropertiesWithoutUndo();

            SerializedObject healthSer = new SerializedObject(health);
            healthSer.FindProperty("_stats").objectReferenceValue = stats;
            healthSer.FindProperty("_experience").objectReferenceValue = exp;
            healthSer.ApplyModifiedPropertiesWithoutUndo();

            SerializedObject inkSer = new SerializedObject(ink);
            inkSer.FindProperty("_stats").objectReferenceValue = stats;
            inkSer.ApplyModifiedPropertiesWithoutUndo();

            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, PrefabsDir + "/Player/Player.prefab");
            Object.DestroyImmediate(root);
            return saved;
        }

        private static DummyEnemy CreateDummyEnemyPrefab(
            Sprite capsuleSprite,
            Sprite squareSprite,
            Material sprite25DLitMat,
            EnemyBaseStatsSO baseStats,
            Font font)
        {
            GameObject root = new GameObject("DummyEnemy");
            root.layer = LayerMask.NameToLayer("Enemy");

            Rigidbody rb = root.AddComponent<Rigidbody>();
            rb.useGravity = false;
            rb.constraints = RigidbodyConstraints.FreezePositionY | RigidbodyConstraints.FreezeRotation;
            rb.interpolation = RigidbodyInterpolation.Interpolate;

            CapsuleCollider col = root.AddComponent<CapsuleCollider>();
            col.center = new Vector3(0f, 0.65f, 0f);
            col.radius = 0.42f;
            col.height = 1.3f;

            // Sprite Bao Cát 2D dựng đứng 2.5D trên mặt phẳng XZ
            GameObject visualGo = new GameObject("VisualSprite25D");
            visualGo.transform.SetParent(root.transform, false);
            visualGo.transform.localPosition = new Vector3(0f, 0.7f, 0f);
            float capW = capsuleSprite != null ? capsuleSprite.bounds.size.x : 1f;
            float capH = capsuleSprite != null ? capsuleSprite.bounds.size.y : 2f;
            visualGo.transform.localScale = new Vector3(0.9f / capW, 1.4f / capH, 1f);

            SpriteRenderer sr = visualGo.AddComponent<SpriteRenderer>();
            sr.sprite = capsuleSprite;
            sr.sharedMaterial = sprite25DLitMat;
            sr.color = new Color(0.85f, 0.72f, 0.55f, 1f);
            sr.shadowCastingMode = ShadowCastingMode.On;
            sr.receiveShadows = true;

            // World Space Canvas hiển thị thanh máu và thông số Lv / HP / Armor / Trạng thái
            GameObject canvasGo = new GameObject("WorldCanvas");
            canvasGo.transform.SetParent(root.transform, false);
            canvasGo.transform.localPosition = new Vector3(0f, 1.85f, 0f);
            canvasGo.transform.localRotation = Quaternion.Euler(45f, 0f, 0f);
            canvasGo.transform.localScale = Vector3.one * 0.01f;

            Canvas worldCanvas = canvasGo.AddComponent<Canvas>();
            worldCanvas.renderMode = RenderMode.WorldSpace;
            RectTransform canvasRect = canvasGo.GetComponent<RectTransform>();
            canvasRect.sizeDelta = new Vector2(260f, 90f);
            canvasGo.AddComponent<WorldCurveVisualFollower>();

            GameObject hpBg = CreateUIImage(canvasGo.transform, "HpBg", squareSprite, new Color(0.1f, 0.1f, 0.1f, 0.85f), Vector2.zero, new Vector2(180f, 18f));
            hpBg.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -24f);

            GameObject hpFill = CreateUIImage(hpBg.transform, "HpFill", squareSprite, new Color(0.88f, 0.22f, 0.22f, 1f), Vector2.zero, Vector2.zero);
            RectTransform fillRect = hpFill.GetComponent<RectTransform>();
            fillRect.anchorMin = new Vector2(0f, 0f);
            fillRect.anchorMax = new Vector2(1f, 1f);
            fillRect.pivot = new Vector2(0f, 0.5f);
            fillRect.offsetMin = new Vector2(2f, 2f);
            fillRect.offsetMax = new Vector2(-2f, -2f);

            Text infoText = CreateUIText(canvasGo.transform, "InfoText", font, 20, TextAnchor.MiddleCenter, Color.white, new Vector2(0f, 12f), new Vector2(260f, 54f));
            infoText.text = "Lv.1\nHP: 120/120 | ARM: 10";

            DummyEnemy dummy = root.AddComponent<DummyEnemy>();
            SerializedObject ser = new SerializedObject(dummy);
            ser.FindProperty("_baseStats").objectReferenceValue = baseStats;
            ser.FindProperty("_rb").objectReferenceValue = rb;
            ser.FindProperty("_bodyCollider").objectReferenceValue = col;
            ser.FindProperty("_spriteRenderer").objectReferenceValue = sr;
            ser.FindProperty("_hpFillTransform").objectReferenceValue = hpFill.transform;
            ser.FindProperty("_worldInfoText").objectReferenceValue = infoText;
            ser.ApplyModifiedPropertiesWithoutUndo();

            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, PrefabsDir + "/Enemies/DummyEnemy.prefab");
            Object.DestroyImmediate(root);
            return saved.GetComponent<DummyEnemy>();
        }

        private static SkillSlotView CreateSkillSlotPrefab(Sprite squareSprite, Font font)
        {
            GameObject root = new GameObject("SkillSlotItem");
            RectTransform rt = root.AddComponent<RectTransform>();
            rt.sizeDelta = new Vector2(86f, 86f);

            Image bg = root.AddComponent<Image>();
            bg.sprite = squareSprite;
            bg.color = new Color(0.2f, 0.25f, 0.35f, 0.85f);

            GameObject cdFillGo = CreateUIImage(root.transform, "CooldownFill", squareSprite, new Color(0f, 0f, 0f, 0.65f), Vector2.zero, Vector2.zero);
            RectTransform cdRt = cdFillGo.GetComponent<RectTransform>();
            cdRt.anchorMin = Vector2.zero;
            cdRt.anchorMax = Vector2.one;
            cdRt.offsetMin = Vector2.zero;
            cdRt.offsetMax = Vector2.zero;
            Image cdFill = cdFillGo.GetComponent<Image>();
            cdFill.type = Image.Type.Filled;
            cdFill.fillMethod = Image.FillMethod.Vertical;
            cdFill.enabled = false;

            Text shapeText = CreateUIText(root.transform, "ShapeText", font, 26, TextAnchor.MiddleCenter, Color.white, new Vector2(0f, 10f), new Vector2(80f, 36f));
            Text lvText = CreateUIText(root.transform, "LevelText", font, 13, TextAnchor.UpperRight, new Color(1f, 0.9f, 0.5f, 1f), new Vector2(-4f, -4f), new Vector2(76f, 22f));
            RectTransform lvRt = lvText.GetComponent<RectTransform>();
            lvRt.anchorMin = Vector2.zero;
            lvRt.anchorMax = Vector2.one;
            lvRt.offsetMin = new Vector2(4f, 4f);
            lvRt.offsetMax = new Vector2(-4f, -4f);

            Text cdText = CreateUIText(root.transform, "CooldownText", font, 14, TextAnchor.LowerCenter, Color.white, new Vector2(0f, -24f), new Vector2(80f, 24f));

            SkillSlotView slotView = root.AddComponent<SkillSlotView>();
            SerializedObject ser = new SerializedObject(slotView);
            ser.FindProperty("_backgroundImage").objectReferenceValue = bg;
            ser.FindProperty("_cooldownFillImage").objectReferenceValue = cdFill;
            ser.FindProperty("_shapeLabelText").objectReferenceValue = shapeText;
            ser.FindProperty("_skillLevelText").objectReferenceValue = lvText;
            ser.FindProperty("_cooldownText").objectReferenceValue = cdText;
            ser.ApplyModifiedPropertiesWithoutUndo();

            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, PrefabsDir + "/UI/SkillSlotItem.prefab");
            Object.DestroyImmediate(root);
            return saved.GetComponent<SkillSlotView>();
        }

        private static BuffCardItemView CreateBuffCardPrefab(Sprite squareSprite, Font font)
        {
            GameObject root = new GameObject("BuffCardItem");
            RectTransform rt = root.AddComponent<RectTransform>();
            rt.sizeDelta = new Vector2(260f, 330f);

            Image cardBg = root.AddComponent<Image>();
            cardBg.sprite = squareSprite;
            cardBg.color = new Color(0.14f, 0.16f, 0.22f, 0.96f);

            Button btn = root.AddComponent<Button>();
            btn.targetGraphic = cardBg;

            GameObject headerGo = CreateUIImage(root.transform, "CategoryHeader", squareSprite, new Color(0.22f, 0.55f, 0.85f, 1f), new Vector2(0f, 135f), new Vector2(244f, 42f));
            Text badgeText = CreateUIText(headerGo.transform, "BadgeText", font, 16, TextAnchor.MiddleCenter, Color.white, Vector2.zero, new Vector2(236f, 36f));
            badgeText.fontStyle = FontStyle.Bold;

            Text titleText = CreateUIText(root.transform, "TitleText", font, 20, TextAnchor.MiddleCenter, Color.white, new Vector2(0f, 65f), new Vector2(236f, 64f));
            titleText.fontStyle = FontStyle.Bold;

            Text descText = CreateUIText(root.transform, "DescText", font, 16, TextAnchor.UpperCenter, new Color(0.88f, 0.90f, 0.94f, 1f), new Vector2(0f, -25f), new Vector2(232f, 120f));
            Text detailText = CreateUIText(root.transform, "DetailText", font, 15, TextAnchor.MiddleCenter, new Color(1f, 0.86f, 0.38f, 1f), new Vector2(0f, -125f), new Vector2(232f, 40f));

            BuffCardItemView view = root.AddComponent<BuffCardItemView>();
            SerializedObject ser = new SerializedObject(view);
            ser.FindProperty("_selectButton").objectReferenceValue = btn;
            ser.FindProperty("_categoryHeaderImage").objectReferenceValue = headerGo.GetComponent<Image>();
            ser.FindProperty("_categoryBadgeText").objectReferenceValue = badgeText;
            ser.FindProperty("_titleText").objectReferenceValue = titleText;
            ser.FindProperty("_descriptionText").objectReferenceValue = descText;
            ser.FindProperty("_detailText").objectReferenceValue = detailText;
            ser.ApplyModifiedPropertiesWithoutUndo();

            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, PrefabsDir + "/UI/BuffCardItem.prefab");
            Object.DestroyImmediate(root);
            return saved.GetComponent<BuffCardItemView>();
        }

        private static void BuildGameplayScene(
            Material groundMat,
            Material obstacleMat,
            Material sprite25DLitMat,
            Material drawInkTrailMat,
            Sprite squareSprite,
            Sprite circleSprite,
            Font font,
            InputActionReference moveAction,
            InputActionReference pointerAction,
            InputActionReference slashAction,
            InputActionReference drawAction,
            InputActionReference openBuffAction,
            InputActionReference pauseAction,
            List<GestureTemplateSO> gestures,
            List<BuffCardSO> allBuffCards,
            SlashHitbox slashPrefab,
            GameObject playerPrefab,
            DummyEnemy dummyPrefab,
            SkillSlotView skillSlotPrefab,
            BuffCardItemView buffCardPrefab)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            slashPrefab = AssetDatabase.LoadAssetAtPath<SlashHitbox>(PrefabsDir + "/Player/SlashHitbox.prefab");
            playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabsDir + "/Player/Player.prefab");
            dummyPrefab = AssetDatabase.LoadAssetAtPath<DummyEnemy>(PrefabsDir + "/Enemies/DummyEnemy.prefab");
            skillSlotPrefab = AssetDatabase.LoadAssetAtPath<SkillSlotView>(PrefabsDir + "/UI/SkillSlotItem.prefab");
            buffCardPrefab = AssetDatabase.LoadAssetAtPath<BuffCardItemView>(PrefabsDir + "/UI/BuffCardItem.prefab");

            groundMat = AssetDatabase.LoadAssetAtPath<Material>(MaterialsDir + "/M_Ground25D.mat");
            obstacleMat = AssetDatabase.LoadAssetAtPath<Material>(MaterialsDir + "/M_Obstacle25D.mat");
            sprite25DLitMat = AssetDatabase.LoadAssetAtPath<Material>(MaterialsDir + "/M_Sprite25D_Lit.mat");
            drawInkTrailMat = AssetDatabase.LoadAssetAtPath<Material>(MaterialsDir + "/M_DrawInkTrail.mat");
            squareSprite = AssetDatabase.LoadAssetAtPath<Sprite>(SquareSpritePath);
            circleSprite = AssetDatabase.LoadAssetAtPath<Sprite>(CircleSpritePath);
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            moveAction = FindInputActionReference("Gameplay/Move");
            pointerAction = FindInputActionReference("Gameplay/PointerPosition");
            slashAction = FindInputActionReference("Gameplay/Slash");
            InputActionReference toggleAutoSlashAction = FindInputActionReference("Gameplay/ToggleAutoSlash");
            drawAction = FindInputActionReference("Gameplay/Draw");
            openBuffAction = FindInputActionReference("Gameplay/OpenBuffUI");
            pauseAction = FindInputActionReference("Gameplay/Pause");

            gestures = new List<GestureTemplateSO>();
            foreach (string guid in AssetDatabase.FindAssets("t:GestureTemplateSO", new[] { ScriptableObjectsDir + "/Gestures" }))
            {
                gestures.Add(AssetDatabase.LoadAssetAtPath<GestureTemplateSO>(AssetDatabase.GUIDToAssetPath(guid)));
            }

            allBuffCards = new List<BuffCardSO>();
            foreach (string guid in AssetDatabase.FindAssets("t:BuffCardSO", new[] { ScriptableObjectsDir + "/Buffs" }))
            {
                allBuffCards.Add(AssetDatabase.LoadAssetAtPath<BuffCardSO>(AssetDatabase.GUIDToAssetPath(guid)));
            }

            // 1. Directional Light (Bật đổ bóng 3D cho 2.5D Sprites)
            GameObject lightGo = new GameObject("Directional Light");
            Light light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.25f;
            light.shadows = LightShadows.Soft;
            lightGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

            // 2. Main Camera + CinemachineBrain
            GameObject camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            Camera mainCam = camGo.AddComponent<Camera>();
            mainCam.clearFlags = CameraClearFlags.SolidColor;
            mainCam.backgroundColor = new Color(0.11f, 0.13f, 0.16f, 1f);
            mainCam.fieldOfView = 50f;
            camGo.AddComponent<AudioListener>();
            camGo.AddComponent<CinemachineBrain>();
            camGo.transform.position = new Vector3(0f, 6f, -15f);
            camGo.transform.rotation = Quaternion.Euler(25f, 0f, 0f);

            // 3. Ground & Arena Obstacles (Mặt phẳng XZ)
            GameObject envRoot = new GameObject("Environment");
            GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ground_XZ";
            ground.layer = LayerMask.NameToLayer("Ground");
            ground.transform.SetParent(envRoot.transform);
            ground.transform.position = Vector3.zero;
            ground.transform.localScale = new Vector3(6f, 1f, 6f);
            ground.GetComponent<MeshRenderer>().sharedMaterial = groundMat;

            // Vài cột/vật cản 2.5D dựng đứng để thấy chiều sâu Depth Buffer + đổ bóng
            Vector3[] obstaclePositions =
            {
                new Vector3(-6f, 0f, 5f),
                new Vector3(7f, 0f, 6f),
                new Vector3(-7f, 0f, -5f),
                new Vector3(6f, 0f, -6f)
            };
            for (int i = 0; i < obstaclePositions.Length; i++)
            {
                GameObject obs = new GameObject($"Obstacle_Pillar_{i + 1}");
                obs.layer = LayerMask.NameToLayer("Obstacle");
                obs.transform.SetParent(envRoot.transform);
                obs.transform.position = obstaclePositions[i];

                BoxCollider box = obs.AddComponent<BoxCollider>();
                box.center = new Vector3(0f, 0.8f, 0f);
                box.size = new Vector3(1.1f, 1.6f, 0.5f);

                GameObject obsVisual = new GameObject("Sprite25D");
                obsVisual.transform.SetParent(obs.transform, false);
                obsVisual.transform.localPosition = new Vector3(0f, 0.85f, 0f);
                obsVisual.transform.localScale = new Vector3(1.1f, 1.7f, 1f);
                SpriteRenderer obsSr = obsVisual.AddComponent<SpriteRenderer>();
                obsSr.sprite = squareSprite;
                obsSr.sharedMaterial = sprite25DLitMat;
                obsSr.color = new Color(0.45f, 0.50f, 0.56f, 1f);
                obsSr.shadowCastingMode = ShadowCastingMode.On;
                obsSr.receiveShadows = true;
            }

            // 4. GameSystems Root
            GameObject systemsGo = new GameObject("GameSystems");
            MatchStateController matchState = systemsGo.AddComponent<MatchStateController>();
            ManualSlashController slashController = systemsGo.AddComponent<ManualSlashController>();
            DrawingController drawingController = systemsGo.AddComponent<DrawingController>();
            DrawSkillExecutor skillExecutor = systemsGo.AddComponent<DrawSkillExecutor>();
            BuffDeckController buffDeck = systemsGo.AddComponent<BuffDeckController>();

            GameObject drawTrailGo = new GameObject("DrawInkTrail");
            drawTrailGo.transform.SetParent(systemsGo.transform, false);
            LineRenderer drawLine = drawTrailGo.AddComponent<LineRenderer>();
            drawLine.useWorldSpace = true;
            drawLine.startWidth = 0.18f;
            drawLine.endWidth = 0.18f;
            drawLine.numCapVertices = 4;
            drawLine.numCornerVertices = 4;
            drawLine.sharedMaterial = drawInkTrailMat;
            drawLine.startColor = new Color(0.25f, 0.85f, 1f, 0.95f);
            drawLine.endColor = new Color(0.75f, 0.45f, 1f, 0.95f);
            drawLine.positionCount = 0;

            // 5. Player & SlashHitbox Instances
            GameObject playerGo = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab);
            playerGo.transform.position = Vector3.zero;
            PlayerExperience playerExp = playerGo.GetComponent<PlayerExperience>();
            PlayerStats playerStats = playerGo.GetComponent<PlayerStats>();
            PlayerHealthAndShield playerHealth = playerGo.GetComponent<PlayerHealthAndShield>();
            PlayerInk playerInk = playerGo.GetComponent<PlayerInk>();
            PlayerMovement playerMovement = playerGo.GetComponent<PlayerMovement>();

            SlashHitbox slashInstance = ((GameObject)PrefabUtility.InstantiatePrefab(slashPrefab.gameObject)).GetComponent<SlashHitbox>();
            slashInstance.transform.position = Vector3.zero;

            // 6. CinemachineCamera theo dõi Player với góc nhìn 2.5D cố định
            GameObject cmGo = new GameObject("CinemachineCamera");
            CinemachineCamera cmCam = cmGo.AddComponent<CinemachineCamera>();
            cmCam.Follow = playerGo.transform;
            cmGo.transform.position = new Vector3(0f, 6f, -15f);
            cmGo.transform.rotation = Quaternion.Euler(25f, 0f, 0f);
            CinemachineFollow cmFollow = cmGo.AddComponent<CinemachineFollow>();
            cmFollow.FollowOffset = new Vector3(0f, 6f, -15f);

            // 7. DummyEnemy (Bao cát)
            DummyEnemy dummyInstance = ((GameObject)PrefabUtility.InstantiatePrefab(dummyPrefab.gameObject)).GetComponent<DummyEnemy>();
            dummyInstance.transform.position = new Vector3(3.5f, 0f, 2f);

            // Gán tham chiếu chéo Scene cho Player & DummyEnemy
            WireObject(playerMovement, "_matchStateController", matchState);
            WireObject(playerHealth, "_matchStateController", matchState);
            WireObject(playerInk, "_matchStateController", matchState);
            WireObject(dummyInstance, "_playerHealth", playerHealth);
            WireObject(dummyInstance, "_playerExperience", playerExp);
            WireObject(dummyInstance, "_matchStateController", matchState);

            // Gán tham chiếu cho GameSystems
            WireObject(matchState, "_pauseAction", pauseAction);

            WireObject(slashController, "_matchStateController", matchState);
            WireObject(slashController, "_playerStats", playerStats);
            WireObject(slashController, "_playerExperience", playerExp);
            WireObject(slashController, "_slashHitbox", slashInstance);
            WireObject(slashController, "_gameplayCamera", mainCam);
            WireObject(slashController, "_drawingController", drawingController);
            WireObject(slashController, "_slashAction", slashAction);
            WireObject(slashController, "_toggleAutoSlashAction", toggleAutoSlashAction);
            WireObject(slashController, "_pointerPositionAction", pointerAction);

            WireObject(skillExecutor, "_matchStateController", matchState);
            WireObject(skillExecutor, "_playerStats", playerStats);
            WireObject(skillExecutor, "_playerHealth", playerHealth);
            WireObject(skillExecutor, "_playerExperience", playerExp);

            WireObject(drawingController, "_matchStateController", matchState);
            WireObject(drawingController, "_playerInk", playerInk);
            WireObject(drawingController, "_skillExecutor", skillExecutor);
            WireObject(drawingController, "_gameplayCamera", mainCam);
            WireObject(drawingController, "_drawLineRenderer", drawLine);
            WireObject(drawingController, "_drawAction", drawAction);
            WireObject(drawingController, "_pointerPositionAction", pointerAction);
            SerializedObject drawSer = new SerializedObject(drawingController);
            SerializedProperty tplProp = drawSer.FindProperty("_gestureTemplates");
            tplProp.arraySize = gestures.Count;
            for (int i = 0; i < gestures.Count; i++) tplProp.GetArrayElementAtIndex(i).objectReferenceValue = gestures[i];
            drawSer.ApplyModifiedPropertiesWithoutUndo();

            WireObject(buffDeck, "_matchStateController", matchState);
            WireObject(buffDeck, "_playerExperience", playerExp);
            WireObject(buffDeck, "_playerStats", playerStats);
            WireObject(buffDeck, "_playerHealth", playerHealth);
            WireObject(buffDeck, "_skillExecutor", skillExecutor);
            WireObject(buffDeck, "_openBuffUIAction", openBuffAction);
            SerializedObject deckSer = new SerializedObject(buffDeck);
            SerializedProperty poolProp = deckSer.FindProperty("_cardPool");
            poolProp.arraySize = allBuffCards.Count;
            for (int i = 0; i < allBuffCards.Count; i++) poolProp.GetArrayElementAtIndex(i).objectReferenceValue = allBuffCards[i];
            deckSer.ApplyModifiedPropertiesWithoutUndo();

            // 8. UI Canvas + EventSystem
            BuildGameplayCanvas(
                squareSprite,
                font,
                matchState,
                playerStats,
                playerHealth,
                playerInk,
                playerExp,
                skillExecutor,
                buffDeck,
                drawingController,
                skillSlotPrefab,
                buffCardPrefab);

            GameObject eventSystemGo = new GameObject("EventSystem");
            eventSystemGo.AddComponent<EventSystem>();
            eventSystemGo.AddComponent<InputSystemUIInputModule>();

            // Lưu Scene & thêm vào Build Settings
            EditorSceneManager.SaveScene(scene, ScenePath);
            AddSceneToBuildSettings(ScenePath);
        }

        private static void BuildGameplayCanvas(
            Sprite squareSprite,
            Font font,
            MatchStateController matchState,
            PlayerStats playerStats,
            PlayerHealthAndShield playerHealth,
            PlayerInk playerInk,
            PlayerExperience playerExp,
            DrawSkillExecutor skillExecutor,
            BuffDeckController buffDeck,
            DrawingController drawingController,
            SkillSlotView skillSlotPrefab,
            BuffCardItemView buffCardPrefab)
        {
            GameObject canvasGo = new GameObject("GameplayCanvas");
            Canvas canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            canvasGo.AddComponent<GraphicRaycaster>();

            // --- HUD TOP LEFT: HP/Shield, Ink, EXP, Stats ---
            GameObject hudRoot = new GameObject("HUDRoot");
            hudRoot.transform.SetParent(canvasGo.transform, false);
            RectTransform hudRt = hudRoot.AddComponent<RectTransform>();
            hudRt.anchorMin = Vector2.zero;
            hudRt.anchorMax = Vector2.one;
            hudRt.offsetMin = Vector2.zero;
            hudRt.offsetMax = Vector2.zero;

            // HP + Shield Bar
            var (hpFill, shieldFill, hpText) = CreateBarWithOverlay(hudRoot.transform, squareSprite, font, "HPShieldBar", new Vector2(24f, -24f), new Vector2(360f, 28f), new Color(0.85f, 0.22f, 0.22f, 1f), new Color(0.35f, 0.85f, 1f, 0.65f));
            // Ink Bar
            var (inkFill, _, inkText) = CreateBarWithOverlay(hudRoot.transform, squareSprite, font, "InkBar", new Vector2(24f, -60f), new Vector2(360f, 24f), new Color(0.24f, 0.56f, 0.95f, 1f), Color.clear);
            // EXP Bar
            var (expFill, _, expText) = CreateBarWithOverlay(hudRoot.transform, squareSprite, font, "ExpBar", new Vector2(24f, -92f), new Vector2(360f, 22f), new Color(0.30f, 0.82f, 0.35f, 1f), Color.clear);

            GameObject inkPausedBadge = CreateUIImage(hudRoot.transform, "InkPausedBadge", squareSprite, new Color(1f, 0.6f, 0.15f, 0.9f), Vector2.zero, new Vector2(130f, 24f));
            SetTopLeftAnchor(inkPausedBadge.GetComponent<RectTransform>(), new Vector2(394f, -60f), new Vector2(130f, 24f));
            Text badgeTxt = CreateUIText(inkPausedBadge.transform, "Text", font, 13, TextAnchor.MiddleCenter, Color.black, Vector2.zero, new Vector2(126f, 22f));
            badgeTxt.text = "ĐANG VẼ";
            inkPausedBadge.SetActive(false);

            Text statsSummary = CreateUIText(hudRoot.transform, "StatsSummaryText", font, 14, TextAnchor.UpperLeft, new Color(0.88f, 0.92f, 0.96f, 1f), Vector2.zero, Vector2.zero);
            SetTopLeftAnchor(statsSummary.GetComponent<RectTransform>(), new Vector2(24f, -124f), new Vector2(540f, 44f));

            // --- HUD TOP CENTER: Match Time & Kills + Feedback ---
            Text matchInfo = CreateUIText(hudRoot.transform, "MatchInfoText", font, 20, TextAnchor.UpperCenter, Color.white, Vector2.zero, Vector2.zero);
            RectTransform matchRt = matchInfo.GetComponent<RectTransform>();
            matchRt.anchorMin = new Vector2(0.5f, 1f);
            matchRt.anchorMax = new Vector2(0.5f, 1f);
            matchRt.pivot = new Vector2(0.5f, 1f);
            matchRt.anchoredPosition = new Vector2(0f, -20f);
            matchRt.sizeDelta = new Vector2(460f, 34f);

            Text feedbackText = CreateUIText(hudRoot.transform, "DrawingFeedbackText", font, 16, TextAnchor.UpperCenter, new Color(0.6f, 0.92f, 1f, 1f), Vector2.zero, Vector2.zero);
            RectTransform fbRt = feedbackText.GetComponent<RectTransform>();
            fbRt.anchorMin = new Vector2(0.5f, 1f);
            fbRt.anchorMax = new Vector2(0.5f, 1f);
            fbRt.pivot = new Vector2(0.5f, 1f);
            fbRt.anchoredPosition = new Vector2(0f, -56f);
            fbRt.sizeDelta = new Vector2(680f, 28f);
            feedbackText.text = "WASD: Di chuyển | Chuột trái: Vuốt | Chuột phải: Vẽ (O, Δ, Z, ★, &)";

            // --- HUD TOP RIGHT: Open Buff Button ---
            GameObject buffBtnGo = CreateUIImage(hudRoot.transform, "OpenBuffButton", squareSprite, new Color(0.2f, 0.45f, 0.75f, 0.95f), Vector2.zero, new Vector2(250f, 46f));
            RectTransform buffBtnRt = buffBtnGo.GetComponent<RectTransform>();
            buffBtnRt.anchorMin = new Vector2(1f, 1f);
            buffBtnRt.anchorMax = new Vector2(1f, 1f);
            buffBtnRt.pivot = new Vector2(1f, 1f);
            buffBtnRt.anchoredPosition = new Vector2(-24f, -24f);
            Button openBuffBtn = buffBtnGo.AddComponent<Button>();
            Image openBuffImg = buffBtnGo.GetComponent<Image>();
            openBuffBtn.targetGraphic = openBuffImg;
            Text pendingText = CreateUIText(buffBtnGo.transform, "PendingText", font, 16, TextAnchor.MiddleCenter, Color.white, Vector2.zero, new Vector2(240f, 40f));
            pendingText.fontStyle = FontStyle.Bold;

            // --- HUD BOTTOM CENTER: Unlocked Skill Slots ---
            GameObject skillsBarGo = new GameObject("UnlockedSkillsBar");
            skillsBarGo.transform.SetParent(hudRoot.transform, false);
            RectTransform skillsRt = skillsBarGo.AddComponent<RectTransform>();
            skillsRt.anchorMin = new Vector2(0.5f, 0f);
            skillsRt.anchorMax = new Vector2(0.5f, 0f);
            skillsRt.pivot = new Vector2(0.5f, 0f);
            skillsRt.anchoredPosition = new Vector2(0f, 20f);
            skillsRt.sizeDelta = new Vector2(520f, 92f);
            HorizontalLayoutGroup skillsLayout = skillsBarGo.AddComponent<HorizontalLayoutGroup>();
            skillsLayout.spacing = 12f;
            skillsLayout.childAlignment = TextAnchor.MiddleCenter;
            skillsLayout.childControlWidth = false;
            skillsLayout.childControlHeight = false;

            // --- PAUSE PANEL ---
            GameObject pausePanel = CreateFullscreenOverlayPanel(canvasGo.transform, "PausePanel", squareSprite, new Color(0f, 0f, 0f, 0.65f));
            Text pauseTitle = CreateUIText(pausePanel.transform, "Title", font, 34, TextAnchor.MiddleCenter, Color.white, new Vector2(0f, 90f), new Vector2(400f, 50f));
            pauseTitle.text = "TẠM DỪNG";
            Button resumeBtn = CreateSimpleButton(pausePanel.transform, "ResumeButton", squareSprite, font, "Tiếp tục [Esc]", new Vector2(0f, 10f), new Vector2(240f, 48f), new Color(0.22f, 0.62f, 0.36f, 1f));
            Button pauseRestartBtn = CreateSimpleButton(pausePanel.transform, "RestartButton", squareSprite, font, "Chơi lại", new Vector2(0f, -54f), new Vector2(240f, 48f), new Color(0.65f, 0.28f, 0.28f, 1f));
            pausePanel.SetActive(false);

            // --- BUFF SELECTION PANEL ---
            GameObject buffPanel = CreateFullscreenOverlayPanel(canvasGo.transform, "BuffSelectionPanel", squareSprite, new Color(0.03f, 0.04f, 0.07f, 0.82f));
            Text buffHeader = CreateUIText(buffPanel.transform, "Header", font, 30, TextAnchor.MiddleCenter, Color.white, new Vector2(0f, 250f), new Vector2(600f, 46f));
            buffHeader.text = "CHỌN THẺ NÂNG CẤP";
            Text pendingCountTxt = CreateUIText(buffPanel.transform, "PendingCountText", font, 18, TextAnchor.MiddleCenter, new Color(1f, 0.88f, 0.38f, 1f), new Vector2(0f, 210f), new Vector2(400f, 30f));

            GameObject cardsContainer = new GameObject("CardsContainer");
            cardsContainer.transform.SetParent(buffPanel.transform, false);
            RectTransform ccRt = cardsContainer.AddComponent<RectTransform>();
            ccRt.anchoredPosition = new Vector2(0f, 10f);
            ccRt.sizeDelta = new Vector2(860f, 340f);
            HorizontalLayoutGroup ccLayout = cardsContainer.AddComponent<HorizontalLayoutGroup>();
            ccLayout.spacing = 24f;
            ccLayout.childAlignment = TextAnchor.MiddleCenter;
            ccLayout.childControlWidth = false;
            ccLayout.childControlHeight = false;

            Button rerollBtn = CreateSimpleButton(buffPanel.transform, "RerollButton", squareSprite, font, "Làm mới (5)", new Vector2(-140f, -210f), new Vector2(220f, 48f), new Color(0.24f, 0.56f, 0.85f, 1f));
            Button closeBuffBtn = CreateSimpleButton(buffPanel.transform, "CloseButton", squareSprite, font, "Đóng", new Vector2(140f, -210f), new Vector2(220f, 48f), new Color(0.45f, 0.45f, 0.52f, 1f));
            Text closeHint = CreateUIText(buffPanel.transform, "CloseHintText", font, 15, TextAnchor.MiddleCenter, new Color(0.85f, 0.85f, 0.9f, 1f), new Vector2(0f, -260f), new Vector2(620f, 28f));
            buffPanel.SetActive(false);

            // --- GAME OVER PANEL ---
            GameObject gameOverPanel = CreateFullscreenOverlayPanel(canvasGo.transform, "GameOverPanel", squareSprite, new Color(0.08f, 0.02f, 0.02f, 0.88f));
            Text gameOverSummary = CreateUIText(gameOverPanel.transform, "SummaryText", font, 26, TextAnchor.MiddleCenter, Color.white, new Vector2(0f, 40f), new Vector2(600f, 180f));
            Button restartBtn = CreateSimpleButton(gameOverPanel.transform, "RestartButton", squareSprite, font, "Chơi lại", new Vector2(0f, -100f), new Vector2(240f, 52f), new Color(0.75f, 0.25f, 0.25f, 1f));
            gameOverPanel.SetActive(false);

            // --- Wire UI Controllers ---
            GameplayHudController hudCtrl = canvasGo.AddComponent<GameplayHudController>();
            WireObject(hudCtrl, "_matchStateController", matchState);
            WireObject(hudCtrl, "_playerStats", playerStats);
            WireObject(hudCtrl, "_playerHealth", playerHealth);
            WireObject(hudCtrl, "_playerInk", playerInk);
            WireObject(hudCtrl, "_playerExperience", playerExp);
            WireObject(hudCtrl, "_skillExecutor", skillExecutor);
            WireObject(hudCtrl, "_buffDeckController", buffDeck);
            WireObject(hudCtrl, "_drawingController", drawingController);
            WireObject(hudCtrl, "_hpFillImage", hpFill);
            WireObject(hudCtrl, "_shieldFillImage", shieldFill);
            WireObject(hudCtrl, "_hpShieldText", hpText);
            WireObject(hudCtrl, "_inkFillImage", inkFill);
            WireObject(hudCtrl, "_inkText", inkText);
            WireObject(hudCtrl, "_inkPausedBadge", inkPausedBadge);
            WireObject(hudCtrl, "_expFillImage", expFill);
            WireObject(hudCtrl, "_levelExpText", expText);
            WireObject(hudCtrl, "_matchInfoText", matchInfo);
            WireObject(hudCtrl, "_playerStatsSummaryText", statsSummary);
            WireObject(hudCtrl, "_drawingFeedbackText", feedbackText);
            WireObject(hudCtrl, "_skillsContainer", skillsBarGo.transform);
            WireObject(hudCtrl, "_skillSlotPrefab", skillSlotPrefab);
            WireObject(hudCtrl, "_openBuffButton", openBuffBtn);
            WireObject(hudCtrl, "_openBuffButtonImage", openBuffImg);
            WireObject(hudCtrl, "_pendingPicksText", pendingText);
            WireObject(hudCtrl, "_pausePanel", pausePanel);
            WireObject(hudCtrl, "_resumeButton", resumeBtn);
            WireObject(hudCtrl, "_pauseRestartButton", pauseRestartBtn);

            BuffSelectionUI buffSelUI = canvasGo.AddComponent<BuffSelectionUI>();
            WireObject(buffSelUI, "_matchStateController", matchState);
            WireObject(buffSelUI, "_buffDeckController", buffDeck);
            WireObject(buffSelUI, "_panelRoot", buffPanel);
            WireObject(buffSelUI, "_cardsContainer", cardsContainer.transform);
            WireObject(buffSelUI, "_cardPrefab", buffCardPrefab);
            WireObject(buffSelUI, "_pendingCountText", pendingCountTxt);
            WireObject(buffSelUI, "_rerollButton", rerollBtn);
            WireObject(buffSelUI, "_rerollButtonText", rerollBtn.GetComponentInChildren<Text>());
            WireObject(buffSelUI, "_closeButton", closeBuffBtn);
            WireObject(buffSelUI, "_closeHintText", closeHint);

            GameOverUI gameOverUI = canvasGo.AddComponent<GameOverUI>();
            WireObject(gameOverUI, "_matchStateController", matchState);
            WireObject(gameOverUI, "_playerExperience", playerExp);
            WireObject(gameOverUI, "_panelRoot", gameOverPanel);
            WireObject(gameOverUI, "_summaryText", gameOverSummary);
            WireObject(gameOverUI, "_restartButton", restartBtn);
        }

        private static (Image primaryFill, Image overlayFill, Text label) CreateBarWithOverlay(
            Transform parent,
            Sprite squareSprite,
            Font font,
            string name,
            Vector2 topLeftPos,
            Vector2 size,
            Color primaryColor,
            Color overlayColor)
        {
            GameObject bg = CreateUIImage(parent, name, squareSprite, new Color(0.08f, 0.09f, 0.12f, 0.9f), Vector2.zero, size);
            SetTopLeftAnchor(bg.GetComponent<RectTransform>(), topLeftPos, size);

            GameObject fillGo = CreateUIImage(bg.transform, "Fill", squareSprite, primaryColor, Vector2.zero, Vector2.zero);
            RectTransform fillRt = fillGo.GetComponent<RectTransform>();
            fillRt.anchorMin = Vector2.zero;
            fillRt.anchorMax = Vector2.one;
            fillRt.offsetMin = new Vector2(2f, 2f);
            fillRt.offsetMax = new Vector2(-2f, -2f);
            Image fillImg = fillGo.GetComponent<Image>();
            fillImg.type = Image.Type.Filled;
            fillImg.fillMethod = Image.FillMethod.Horizontal;

            Image overlayImg = null;
            if (overlayColor.a > 0f)
            {
                GameObject ovGo = CreateUIImage(bg.transform, "ShieldOverlay", squareSprite, overlayColor, Vector2.zero, Vector2.zero);
                RectTransform ovRt = ovGo.GetComponent<RectTransform>();
                ovRt.anchorMin = Vector2.zero;
                ovRt.anchorMax = Vector2.one;
                ovRt.offsetMin = new Vector2(2f, 2f);
                ovRt.offsetMax = new Vector2(-2f, -2f);
                overlayImg = ovGo.GetComponent<Image>();
                overlayImg.type = Image.Type.Filled;
                overlayImg.fillMethod = Image.FillMethod.Horizontal;
                overlayImg.fillAmount = 0f;
            }

            Text txt = CreateUIText(bg.transform, "Label", font, 14, TextAnchor.MiddleCenter, Color.white, Vector2.zero, size);
            txt.fontStyle = FontStyle.Bold;
            return (fillImg, overlayImg, txt);
        }

        private static void SetTopLeftAnchor(RectTransform rt, Vector2 anchoredPos, Vector2 size)
        {
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;
        }

        private static GameObject CreateFullscreenOverlayPanel(Transform parent, string name, Sprite squareSprite, Color color)
        {
            GameObject panel = CreateUIImage(parent, name, squareSprite, color, Vector2.zero, Vector2.zero);
            RectTransform rt = panel.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            return panel;
        }

        private static Button CreateSimpleButton(
            Transform parent,
            string name,
            Sprite squareSprite,
            Font font,
            string label,
            Vector2 pos,
            Vector2 size,
            Color color)
        {
            GameObject btnGo = CreateUIImage(parent, name, squareSprite, color, pos, size);
            Button btn = btnGo.AddComponent<Button>();
            btn.targetGraphic = btnGo.GetComponent<Image>();
            Text txt = CreateUIText(btnGo.transform, "Text", font, 18, TextAnchor.MiddleCenter, Color.white, Vector2.zero, size);
            txt.fontStyle = FontStyle.Bold;
            txt.text = label;
            return btn;
        }

        private static GameObject CreateUIImage(Transform parent, string name, Sprite sprite, Color color, Vector2 pos, Vector2 size)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            Image img = go.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            return go;
        }

        private static Text CreateUIText(Transform parent, string name, Font font, int fontSize, TextAnchor anchor, Color color, Vector2 pos, Vector2 size)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            Text txt = go.AddComponent<Text>();
            txt.font = font;
            txt.fontSize = fontSize;
            txt.alignment = anchor;
            txt.color = color;
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            txt.verticalOverflow = VerticalWrapMode.Overflow;
            return txt;
        }

        private static void WireObject(Object target, string propertyName, Object value)
        {
            if (target == null)
            {
                return;
            }

            SerializedObject ser = new SerializedObject(target);
            SerializedProperty prop = ser.FindProperty(propertyName);
            if (prop != null)
            {
                prop.objectReferenceValue = value;
                ser.ApplyModifiedPropertiesWithoutUndo();
            }
            else
            {
                Debug.LogWarning($"[GameplaySceneSetupTool] Không tìm thấy property {propertyName} trên {target.GetType().Name}");
            }
        }

        private static void AddSceneToBuildSettings(string scenePath)
        {
            List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            foreach (EditorBuildSettingsScene existing in scenes)
            {
                if (existing.path == scenePath)
                {
                    return;
                }
            }

            scenes.Insert(0, new EditorBuildSettingsScene(scenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}
