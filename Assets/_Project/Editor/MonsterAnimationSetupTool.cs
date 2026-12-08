using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Swiping.Core;
using Swiping.Enemies;
using Swiping.Player;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Swiping.Editor
{
    public static class MonsterAnimationSetupTool
    {
        private const string MonstersSpritesRoot = "Assets/_Sprites/Monsters";
        private const string EnemiesAnimRoot = "Assets/_Project/Animations/Enemies";
        private const string BaseAnimatorPath = EnemiesAnimRoot + "/EnemyBaseAnimator.controller";
        private const string EnemiesPrefabsDir = "Assets/_Project/Prefabs/Enemies";
        private const string EnemiesStatsDir = "Assets/_Project/ScriptableObjects/Enemies";
        private const string Sprite25DLitMatPath = "Assets/_Project/Materials/M_Sprite25D_Lit.mat";
        private const string CircleSpritePath = "Packages/com.unity.2d.sprite/Editor/ObjectMenuCreation/DefaultAssets/Textures/v2/Circle.png";
        private const string SquareSpritePath = "Packages/com.unity.2d.sprite/Editor/ObjectMenuCreation/DefaultAssets/Textures/v2/Square.png";
        private const string GameplayScenePath = "Assets/Scenes/GameplayScene.unity";

        private struct MonsterSpec
        {
            public string Name;
            public bool IsRanged;
            public float BaseHP;
            public float BaseATK;
            public float BaseArmor;
            public float MoveSpeed;
            public float AttackRange;
        }

        private static readonly MonsterSpec[] MonsterSpecs =
        {
            new MonsterSpec { Name = "KappaGreen", IsRanged = false, BaseHP = 85f, BaseATK = 10f, BaseArmor = 6f, MoveSpeed = 2.2f, AttackRange = 1.35f },
            new MonsterSpec { Name = "KappaRed", IsRanged = false, BaseHP = 100f, BaseATK = 13f, BaseArmor = 8f, MoveSpeed = 2.4f, AttackRange = 1.35f },
            new MonsterSpec { Name = "Larva", IsRanged = false, BaseHP = 60f, BaseATK = 8f, BaseArmor = 3f, MoveSpeed = 2.6f, AttackRange = 1.25f },
            new MonsterSpec { Name = "Larva2", IsRanged = false, BaseHP = 75f, BaseATK = 10f, BaseArmor = 4f, MoveSpeed = 2.7f, AttackRange = 1.25f },
            new MonsterSpec { Name = "Mollusc", IsRanged = false, BaseHP = 110f, BaseATK = 11f, BaseArmor = 12f, MoveSpeed = 1.7f, AttackRange = 1.35f },
            new MonsterSpec { Name = "Mollusc2", IsRanged = false, BaseHP = 130f, BaseATK = 14f, BaseArmor = 15f, MoveSpeed = 1.8f, AttackRange = 1.35f },
            new MonsterSpec { Name = "LanternGreen", IsRanged = true, BaseHP = 70f, BaseATK = 11f, BaseArmor = 4f, MoveSpeed = 1.6f, AttackRange = 7.5f },
            new MonsterSpec { Name = "LanternRed", IsRanged = true, BaseHP = 85f, BaseATK = 14f, BaseArmor = 5f, MoveSpeed = 1.7f, AttackRange = 8.0f }
        };

        private class GeneratedMonsterClips
        {
            public AnimationClip IdleDown;
            public AnimationClip IdleUp;
            public AnimationClip IdleLeft;
            public AnimationClip IdleRight;
            public AnimationClip RunDown;
            public AnimationClip RunUp;
            public AnimationClip RunLeft;
            public AnimationClip RunRight;
            public Sprite DefaultSprite;
        }

        [MenuItem("Swiping/Build 8 Monsters (Animations, Prefabs & Scene Test)")]
        public static void BuildAllMonsters()
        {
            // Bước 1: Đảm bảo thư mục Animations, Prefabs và ScriptableObjects tồn tại
            EnsureFolders();

            Material sprite25DMat = AssetDatabase.LoadAssetAtPath<Material>(Sprite25DLitMatPath);
            Sprite circleSprite = AssetDatabase.LoadAssetAtPath<Sprite>(CircleSpritePath);
            Sprite squareSprite = AssetDatabase.LoadAssetAtPath<Sprite>(SquareSpritePath);
            Font defaultFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            // Bước 2: Sinh 64 Animation Clip (8 clip x 8 quái)
            Dictionary<string, GeneratedMonsterClips> allClips = new Dictionary<string, GeneratedMonsterClips>();
            foreach (MonsterSpec spec in MonsterSpecs)
            {
                GeneratedMonsterClips clips = GenerateClipsForMonster(spec.Name);
                if (clips != null)
                {
                    allClips[spec.Name] = clips;
                }
            }

            if (allClips.Count == 0)
            {
                Debug.LogError("[MonsterAnimationSetupTool] Không tạo được clip nào cho quái vật.");
                return;
            }

            // Bước 3: Tạo EnemyBaseAnimator.controller (chung cho toàn bộ quái)
            GeneratedMonsterClips firstClips = allClips[MonsterSpecs[0].Name];
            AnimatorController baseController = CreateBaseAnimatorController(firstClips);

            // Bước 4: Tạo Prefab đạn thật EnemyProjectile.prefab
            EnemyProjectile projectilePrefab = CreateProjectilePrefab(circleSprite, sprite25DMat);

            // Bước 5: Tạo AnimatorOverrideController, EnemyBaseStatsSO và Prefab cho từng quái
            Dictionary<string, GameObject> monsterPrefabs = new Dictionary<string, GameObject>();
            foreach (MonsterSpec spec in MonsterSpecs)
            {
                if (!allClips.TryGetValue(spec.Name, out GeneratedMonsterClips clips))
                {
                    continue;
                }

                AnimatorOverrideController overrideCtrl = CreateOverrideController(spec.Name, baseController, firstClips, clips);
                EnemyBaseStatsSO statsSO = CreateMonsterStatsSO(spec);
                GameObject prefab = CreateMonsterPrefab(spec, clips.DefaultSprite, overrideCtrl, statsSO, projectilePrefab, sprite25DMat, squareSprite, defaultFont);
                monsterPrefabs[spec.Name] = prefab;
            }

            AssetDatabase.SaveAssets();

            // Bước 6: Đặt 1 quái Cận chiến (KappaGreen) và 1 quái Tầm xa (LanternGreen) vào GameplayScene để test
            PlaceTestMonstersInScene(monsterPrefabs);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[MonsterAnimationSetupTool] Đã hoàn thành 64 Animation Clip, 8 AnimatorOverrideController, EnemyProjectile và 8 Monster Prefab!");
        }

        private static void EnsureFolders()
        {
            string[] folders =
            {
                "Assets/_Project/Animations",
                EnemiesAnimRoot,
                EnemiesPrefabsDir,
                EnemiesStatsDir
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

        private static GeneratedMonsterClips GenerateClipsForMonster(string monsterName)
        {
            string monsterDir = $"{MonstersSpritesRoot}/{monsterName}";
            if (!Directory.Exists(monsterDir))
            {
                Debug.LogWarning($"[MonsterAnimationSetupTool] Không tìm thấy thư mục {monsterDir}");
                return null;
            }

            string[] pngFiles = Directory.GetFiles(monsterDir, "*.png")
                .Where(f => !Path.GetFileName(f).Equals("Faceset.png", StringComparison.OrdinalIgnoreCase))
                .ToArray();

            if (pngFiles.Length == 0)
            {
                Debug.LogWarning($"[MonsterAnimationSetupTool] Không tìm thấy spritesheet chính trong {monsterDir}");
                return null;
            }

            string assetPath = pngFiles[0].Replace('\\', '/');
            // Sắp xếp theo từng cột (trái -> phải), mỗi cột từ trên xuống dưới -> [0..3] Down, [4..7] Up, [8..11] Left, [12..15] Right
            List<Sprite> sorted = AssetDatabase.LoadAllAssetsAtPath(assetPath)
                .OfType<Sprite>()
                .OrderBy(s => Mathf.RoundToInt(s.rect.x))
                .ThenByDescending(s => Mathf.RoundToInt(s.rect.y))
                .ToList();

            if (sorted.Count < 16)
            {
                Debug.LogWarning($"[MonsterAnimationSetupTool] {assetPath} chỉ có {sorted.Count} sprite (cần 16).");
                return null;
            }

            string animFolder = $"{EnemiesAnimRoot}/{monsterName}";
            if (!AssetDatabase.IsValidFolder(animFolder))
            {
                AssetDatabase.CreateFolder(EnemiesAnimRoot, monsterName);
            }

            // Thứ tự 16 sprite: [0..3] Down, [4..7] Up, [8..11] Left, [12..15] Right
            return new GeneratedMonsterClips
            {
                DefaultSprite = sorted[0],
                RunDown = CreateSpriteClip($"{animFolder}/Run_Down.anim", new[] { sorted[0], sorted[1], sorted[2], sorted[3] }, 8f),
                RunUp = CreateSpriteClip($"{animFolder}/Run_Up.anim", new[] { sorted[4], sorted[5], sorted[6], sorted[7] }, 8f),
                RunLeft = CreateSpriteClip($"{animFolder}/Run_Left.anim", new[] { sorted[8], sorted[9], sorted[10], sorted[11] }, 8f),
                RunRight = CreateSpriteClip($"{animFolder}/Run_Right.anim", new[] { sorted[12], sorted[13], sorted[14], sorted[15] }, 8f),
                IdleDown = CreateSpriteClip($"{animFolder}/Idle_Down.anim", new[] { sorted[0] }, 2f),
                IdleUp = CreateSpriteClip($"{animFolder}/Idle_Up.anim", new[] { sorted[4] }, 2f),
                IdleLeft = CreateSpriteClip($"{animFolder}/Idle_Left.anim", new[] { sorted[8] }, 2f),
                IdleRight = CreateSpriteClip($"{animFolder}/Idle_Right.anim", new[] { sorted[12] }, 2f)
            };
        }

        private static AnimationClip CreateSpriteClip(string clipPath, Sprite[] frames, float fps)
        {
            AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath);
            bool isNew = clip == null;
            if (isNew)
            {
                clip = new AnimationClip();
            }
            else
            {
                clip.ClearCurves();
            }

            clip.frameRate = fps;
            float frameDuration = 1f / fps;
            ObjectReferenceKeyframe[] keyframes = new ObjectReferenceKeyframe[frames.Length + 1];

            for (int i = 0; i < frames.Length; i++)
            {
                keyframes[i] = new ObjectReferenceKeyframe
                {
                    time = i * frameDuration,
                    value = frames[i]
                };
            }

            keyframes[frames.Length] = new ObjectReferenceKeyframe
            {
                time = frames.Length * frameDuration,
                value = frames[0]
            };

            EditorCurveBinding binding = EditorCurveBinding.PPtrCurve(string.Empty, typeof(SpriteRenderer), "m_Sprite");
            AnimationUtility.SetObjectReferenceCurve(clip, binding, keyframes);

            AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = true;
            settings.stopTime = frames.Length * frameDuration;
            AnimationUtility.SetAnimationClipSettings(clip, settings);

            if (isNew)
            {
                AssetDatabase.CreateAsset(clip, clipPath);
            }
            else
            {
                EditorUtility.SetDirty(clip);
            }

            return clip;
        }

        private static AnimatorController CreateBaseAnimatorController(GeneratedMonsterClips baseClips)
        {
            if (File.Exists(BaseAnimatorPath))
            {
                AssetDatabase.DeleteAsset(BaseAnimatorPath);
            }

            AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(BaseAnimatorPath);
            controller.AddParameter("MoveX", AnimatorControllerParameterType.Float);
            controller.AddParameter("MoveY", AnimatorControllerParameterType.Float);
            controller.AddParameter("IsMoving", AnimatorControllerParameterType.Bool);

            AnimatorStateMachine sm = controller.layers[0].stateMachine;
            AnimatorState idleState = controller.CreateBlendTreeInController("Idle", out BlendTree idleTree, 0);
            ConfigureBlendTree(idleTree, "IdleBlendTree", baseClips.IdleDown, baseClips.IdleUp, baseClips.IdleLeft, baseClips.IdleRight);

            AnimatorState runState = controller.CreateBlendTreeInController("Run", out BlendTree runTree, 0);
            ConfigureBlendTree(runTree, "RunBlendTree", baseClips.RunDown, baseClips.RunUp, baseClips.RunLeft, baseClips.RunRight);

            sm.defaultState = idleState;

            AnimatorStateTransition toRun = idleState.AddTransition(runState);
            toRun.hasExitTime = false;
            toRun.duration = 0f;
            toRun.AddCondition(AnimatorConditionMode.If, 0f, "IsMoving");

            AnimatorStateTransition toIdle = runState.AddTransition(idleState);
            toIdle.hasExitTime = false;
            toIdle.duration = 0f;
            toIdle.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsMoving");

            EditorUtility.SetDirty(controller);
            return controller;
        }

        private static void ConfigureBlendTree(
            BlendTree tree,
            string treeName,
            AnimationClip down,
            AnimationClip up,
            AnimationClip left,
            AnimationClip right)
        {
            tree.name = treeName;
            tree.blendType = BlendTreeType.SimpleDirectional2D;
            tree.blendParameter = "MoveX";
            tree.blendParameterY = "MoveY";
            tree.useAutomaticThresholds = false;

            tree.AddChild(down, new Vector2(0f, -1f));
            tree.AddChild(up, new Vector2(0f, 1f));
            tree.AddChild(left, new Vector2(-1f, 0f));
            tree.AddChild(right, new Vector2(1f, 0f));
        }

        private static AnimatorOverrideController CreateOverrideController(
            string monsterName,
            AnimatorController baseController,
            GeneratedMonsterClips baseClips,
            GeneratedMonsterClips targetClips)
        {
            string path = $"{EnemiesAnimRoot}/{monsterName}/{monsterName}_Override.overrideController";
            AnimatorOverrideController overrideCtrl = AssetDatabase.LoadAssetAtPath<AnimatorOverrideController>(path);
            bool isNew = overrideCtrl == null;
            if (isNew)
            {
                overrideCtrl = new AnimatorOverrideController(baseController);
            }
            else
            {
                overrideCtrl.runtimeAnimatorController = baseController;
            }

            List<KeyValuePair<AnimationClip, AnimationClip>> overrides = new List<KeyValuePair<AnimationClip, AnimationClip>>
            {
                new KeyValuePair<AnimationClip, AnimationClip>(baseClips.IdleDown, targetClips.IdleDown),
                new KeyValuePair<AnimationClip, AnimationClip>(baseClips.IdleUp, targetClips.IdleUp),
                new KeyValuePair<AnimationClip, AnimationClip>(baseClips.IdleLeft, targetClips.IdleLeft),
                new KeyValuePair<AnimationClip, AnimationClip>(baseClips.IdleRight, targetClips.IdleRight),
                new KeyValuePair<AnimationClip, AnimationClip>(baseClips.RunDown, targetClips.RunDown),
                new KeyValuePair<AnimationClip, AnimationClip>(baseClips.RunUp, targetClips.RunUp),
                new KeyValuePair<AnimationClip, AnimationClip>(baseClips.RunLeft, targetClips.RunLeft),
                new KeyValuePair<AnimationClip, AnimationClip>(baseClips.RunRight, targetClips.RunRight)
            };
            overrideCtrl.ApplyOverrides(overrides);

            if (isNew)
            {
                AssetDatabase.CreateAsset(overrideCtrl, path);
            }
            else
            {
                EditorUtility.SetDirty(overrideCtrl);
            }

            return overrideCtrl;
        }

        private static EnemyProjectile CreateProjectilePrefab(Sprite circleSprite, Material sprite25DMat)
        {
            string prefabPath = EnemiesPrefabsDir + "/EnemyProjectile.prefab";
            GameObject root = new GameObject("EnemyProjectile");
            root.layer = LayerMask.NameToLayer("Enemy");

            Rigidbody rb = root.AddComponent<Rigidbody>();
            rb.useGravity = false;
            rb.constraints = RigidbodyConstraints.FreezePositionY | RigidbodyConstraints.FreezeRotation;
            rb.interpolation = RigidbodyInterpolation.Interpolate;

            SphereCollider col = root.AddComponent<SphereCollider>();
            col.isTrigger = true;
            col.radius = 0.25f;

            // Đạn thật bay trong không gian 3D (dựng đứng 2.5D trên mặt phẳng XZ ở độ cao bắn, có đổ bóng)
            GameObject visual = new GameObject("ProjectileSprite25D");
            visual.transform.SetParent(root.transform, false);
            visual.transform.localScale = new Vector3(0.45f, 0.45f, 1f);
            SpriteRenderer sr = visual.AddComponent<SpriteRenderer>();
            sr.sprite = circleSprite;
            sr.sharedMaterial = sprite25DMat;
            sr.color = new Color(1f, 0.45f, 0.12f, 1f);
            sr.shadowCastingMode = ShadowCastingMode.On;
            sr.receiveShadows = true;

            EnemyProjectile projectile = root.AddComponent<EnemyProjectile>();
            SerializedObject ser = new SerializedObject(projectile);
            ser.FindProperty("_rb").objectReferenceValue = rb;
            ser.FindProperty("_triggerCollider").objectReferenceValue = col;
            ser.FindProperty("_playerLayerMask").intValue = LayerMask.GetMask("Player");
            ser.FindProperty("_obstacleLayerMask").intValue = LayerMask.GetMask("Obstacle");
            ser.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            UnityEngine.Object.DestroyImmediate(root);
            return AssetDatabase.LoadAssetAtPath<EnemyProjectile>(prefabPath);
        }

        private static EnemyBaseStatsSO CreateMonsterStatsSO(MonsterSpec spec)
        {
            string path = $"{EnemiesStatsDir}/Stats_{spec.Name}.asset";
            EnemyBaseStatsSO so = AssetDatabase.LoadAssetAtPath<EnemyBaseStatsSO>(path);
            bool isNew = so == null;
            if (isNew)
            {
                so = ScriptableObject.CreateInstance<EnemyBaseStatsSO>();
                AssetDatabase.CreateAsset(so, path);
            }

            SerializedObject ser = new SerializedObject(so);
            ser.FindProperty("_enemyName").stringValue = spec.Name;
            ser.FindProperty("_baseHP").floatValue = spec.BaseHP;
            ser.FindProperty("_baseATK").floatValue = spec.BaseATK;
            ser.FindProperty("_baseArmor").floatValue = spec.BaseArmor;
            ser.FindProperty("_moveSpeed").floatValue = spec.MoveSpeed;
            ser.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(so);
            return so;
        }

        private static GameObject CreateMonsterPrefab(
            MonsterSpec spec,
            Sprite defaultSprite,
            AnimatorOverrideController overrideController,
            EnemyBaseStatsSO statsSO,
            EnemyProjectile projectilePrefab,
            Material sprite25DMat,
            Sprite squareSprite,
            Font font)
        {
            string prefabPath = $"{EnemiesPrefabsDir}/{spec.Name}.prefab";
            GameObject root = new GameObject(spec.Name);
            root.layer = LayerMask.NameToLayer("Enemy");

            Rigidbody rb = root.AddComponent<Rigidbody>();
            rb.useGravity = false;
            rb.constraints = RigidbodyConstraints.FreezePositionY | RigidbodyConstraints.FreezeRotation;
            rb.interpolation = RigidbodyInterpolation.Interpolate;

            CapsuleCollider bodyCol = root.AddComponent<CapsuleCollider>();
            bodyCol.center = new Vector3(0f, 0.5f, 0f);
            bodyCol.radius = 0.4f;
            bodyCol.height = 1.0f;

            // VisualSprite25D đứng vuông góc mặt phẳng XZ
            GameObject visual = new GameObject("VisualSprite25D");
            visual.transform.SetParent(root.transform, false);
            float pivotOffsetY = defaultSprite != null && defaultSprite.pivot.y <= 0.1f ? 0f : 0.5f;
            visual.transform.localPosition = new Vector3(0f, pivotOffsetY, 0f);
            visual.transform.localScale = Vector3.one;

            SpriteRenderer sr = visual.AddComponent<SpriteRenderer>();
            sr.sprite = defaultSprite;
            sr.sharedMaterial = sprite25DMat;
            sr.color = Color.white;
            sr.shadowCastingMode = ShadowCastingMode.On;
            sr.receiveShadows = true;

            Animator anim = visual.AddComponent<Animator>();
            anim.runtimeAnimatorController = overrideController;

            // Child cảm biến tầm đánh (Trigger 3D)
            GameObject sensorGo = new GameObject("AttackRangeSensor");
            sensorGo.transform.SetParent(root.transform, false);
            SphereCollider rangeCol = sensorGo.AddComponent<SphereCollider>();
            rangeCol.isTrigger = true;
            rangeCol.radius = spec.AttackRange;
            EnemyAttackRangeSensor sensor = sensorGo.AddComponent<EnemyAttackRangeSensor>();
            SerializedObject sensorSer = new SerializedObject(sensor);
            sensorSer.FindProperty("_rangeCollider").objectReferenceValue = rangeCol;
            sensorSer.FindProperty("_targetLayerMask").intValue = LayerMask.GetMask("Player");
            sensorSer.ApplyModifiedPropertiesWithoutUndo();

            // World-Space HP Bar nhỏ gọn phía trên đầu quái
            GameObject canvasGo = new GameObject("WorldCanvas");
            canvasGo.transform.SetParent(root.transform, false);
            canvasGo.transform.localPosition = new Vector3(0f, 1.35f, 0f);
            canvasGo.transform.localRotation = Quaternion.Euler(25f, 0f, 0f);
            canvasGo.transform.localScale = Vector3.one * 0.008f;
            Canvas canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvasGo.GetComponent<RectTransform>().sizeDelta = new Vector2(200f, 60f);
            canvasGo.AddComponent<WorldCurveVisualFollower>();

            GameObject hpBg = new GameObject("HpBg");
            hpBg.transform.SetParent(canvasGo.transform, false);
            RectTransform bgRt = hpBg.AddComponent<RectTransform>();
            bgRt.anchoredPosition = new Vector2(0f, -14f);
            bgRt.sizeDelta = new Vector2(140f, 14f);
            Image bgImg = hpBg.AddComponent<Image>();
            bgImg.sprite = squareSprite;
            bgImg.color = new Color(0.1f, 0.1f, 0.1f, 0.85f);

            GameObject hpFill = new GameObject("HpFill");
            hpFill.transform.SetParent(hpBg.transform, false);
            RectTransform fillRt = hpFill.AddComponent<RectTransform>();
            fillRt.anchorMin = Vector2.zero;
            fillRt.anchorMax = Vector2.one;
            fillRt.pivot = new Vector2(0f, 0.5f);
            fillRt.offsetMin = new Vector2(2f, 2f);
            fillRt.offsetMax = new Vector2(-2f, -2f);
            Image fillImg = hpFill.AddComponent<Image>();
            fillImg.sprite = squareSprite;
            fillImg.color = new Color(0.90f, 0.25f, 0.25f, 1f);

            GameObject infoGo = new GameObject("InfoText");
            infoGo.transform.SetParent(canvasGo.transform, false);
            RectTransform infoRt = infoGo.AddComponent<RectTransform>();
            infoRt.anchoredPosition = new Vector2(0f, 8f);
            infoRt.sizeDelta = new Vector2(200f, 30f);
            Text infoTxt = infoGo.AddComponent<Text>();
            infoTxt.font = font;
            infoTxt.fontSize = 18;
            infoTxt.alignment = TextAnchor.MiddleCenter;
            infoTxt.color = Color.white;

            // Gắn các component điều phối độc lập lên Root
            EnemyController enemyCtrl = root.AddComponent<EnemyController>();
            CharacterAnimatorController charAnim = root.AddComponent<CharacterAnimatorController>();
            EnemyMovement movement = root.AddComponent<EnemyMovement>();
            EnemyAttackLungeMotion lunge = root.AddComponent<EnemyAttackLungeMotion>();

            SerializedObject ctrlSer = new SerializedObject(enemyCtrl);
            ctrlSer.FindProperty("_baseStats").objectReferenceValue = statsSO;
            ctrlSer.FindProperty("_bodyCollider").objectReferenceValue = bodyCol;
            ctrlSer.FindProperty("_spriteRenderer").objectReferenceValue = sr;
            ctrlSer.FindProperty("_hpFillTransform").objectReferenceValue = hpFill.transform;
            ctrlSer.FindProperty("_worldInfoText").objectReferenceValue = infoTxt;
            ctrlSer.ApplyModifiedPropertiesWithoutUndo();

            SerializedObject animSer = new SerializedObject(charAnim);
            animSer.FindProperty("_animator").objectReferenceValue = anim;
            animSer.ApplyModifiedPropertiesWithoutUndo();

            SerializedObject moveSer = new SerializedObject(movement);
            moveSer.FindProperty("_enemyController").objectReferenceValue = enemyCtrl;
            moveSer.FindProperty("_rb").objectReferenceValue = rb;
            moveSer.FindProperty("_characterAnimator").objectReferenceValue = charAnim;
            moveSer.FindProperty("_rangeSensor").objectReferenceValue = sensor;
            moveSer.ApplyModifiedPropertiesWithoutUndo();

            SerializedObject lungeSer = new SerializedObject(lunge);
            lungeSer.FindProperty("_lungeTransform").objectReferenceValue = visual.transform;
            lungeSer.ApplyModifiedPropertiesWithoutUndo();

            if (spec.IsRanged)
            {
                EnemyRangedShotAttack ranged = root.AddComponent<EnemyRangedShotAttack>();
                SerializedObject rSer = new SerializedObject(ranged);
                rSer.FindProperty("_enemyController").objectReferenceValue = enemyCtrl;
                rSer.FindProperty("_rangeSensor").objectReferenceValue = sensor;
                rSer.FindProperty("_lungeMotion").objectReferenceValue = lunge;
                rSer.FindProperty("_characterAnimator").objectReferenceValue = charAnim;
                rSer.FindProperty("_projectilePrefab").objectReferenceValue = projectilePrefab;
                rSer.FindProperty("_obstacleLayerMask").intValue = LayerMask.GetMask("Obstacle");
                rSer.ApplyModifiedPropertiesWithoutUndo();
            }
            else
            {
                EnemyMeleeLungeAttack melee = root.AddComponent<EnemyMeleeLungeAttack>();
                SerializedObject mSer = new SerializedObject(melee);
                mSer.FindProperty("_enemyController").objectReferenceValue = enemyCtrl;
                mSer.FindProperty("_rangeSensor").objectReferenceValue = sensor;
                mSer.FindProperty("_lungeMotion").objectReferenceValue = lunge;
                mSer.FindProperty("_characterAnimator").objectReferenceValue = charAnim;
                mSer.ApplyModifiedPropertiesWithoutUndo();
            }

            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            UnityEngine.Object.DestroyImmediate(root);
            return AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
        }

        private static void PlaceTestMonstersInScene(Dictionary<string, GameObject> prefabs)
        {
            Scene scene = EditorSceneManager.OpenScene(GameplayScenePath, OpenSceneMode.Single);
            GameObject systemsObj = GameObject.Find("GameSystems");
            GameObject playerObj = GameObject.Find("Player");
            if (systemsObj == null || playerObj == null)
            {
                Debug.LogWarning("[MonsterAnimationSetupTool] Không tìm thấy GameSystems hoặc Player trong GameplayScene.");
                return;
            }

            MatchStateController matchState = systemsObj.GetComponent<MatchStateController>();
            PlayerHealthAndShield playerHealth = playerObj.GetComponent<PlayerHealthAndShield>();
            PlayerExperience playerExp = playerObj.GetComponent<PlayerExperience>();

            SpawnOrReplaceTestMonster(prefabs, "KappaGreen", "Test_KappaGreen", new Vector3(-4.5f, 0f, 3.5f), matchState, playerHealth, playerExp);
            SpawnOrReplaceTestMonster(prefabs, "LanternGreen", "Test_LanternGreen", new Vector3(5.5f, 0f, -3.5f), matchState, playerHealth, playerExp);

            EditorSceneManager.SaveScene(scene);
        }

        private static void SpawnOrReplaceTestMonster(
            Dictionary<string, GameObject> prefabs,
            string prefabKey,
            string instanceName,
            Vector3 position,
            MatchStateController matchState,
            PlayerHealthAndShield playerHealth,
            PlayerExperience playerExp)
        {
            if (!prefabs.TryGetValue(prefabKey, out GameObject prefab) || prefab == null)
            {
                return;
            }

            GameObject existing = GameObject.Find(instanceName);
            if (existing != null)
            {
                UnityEngine.Object.DestroyImmediate(existing);
            }

            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            instance.name = instanceName;
            instance.transform.position = position;

            EnemyController ctrl = instance.GetComponent<EnemyController>();
            if (ctrl != null)
            {
                SerializedObject ser = new SerializedObject(ctrl);
                ser.FindProperty("_matchStateController").objectReferenceValue = matchState;
                ser.FindProperty("_targetPlayerHealth").objectReferenceValue = playerHealth;
                ser.FindProperty("_playerExperience").objectReferenceValue = playerExp;
                ser.ApplyModifiedPropertiesWithoutUndo();
            }
        }
    }
}
