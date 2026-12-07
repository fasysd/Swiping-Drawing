using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Swiping.Core;
using Swiping.Player;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Swiping.Editor
{
    public static class CharacterAnimationSetupTool
    {
        private const string CharacterSpriteSheetPath = "Assets/_Sprites/Character.png";
        private const string AnimationsRootDir = "Assets/_Project/Animations";
        private const string PlayerAnimationsDir = AnimationsRootDir + "/Player";
        private const string AnimatorControllerPath = PlayerAnimationsDir + "/PlayerAnimator.controller";
        private const string PlayerPrefabPath = "Assets/_Project/Prefabs/Player/Player.prefab";
        private const string GameplayScenePath = "Assets/Scenes/GameplayScene.unity";

        [MenuItem("Swiping/Build Player Animations & Animator")]
        public static void BuildPlayerAnimations()
        {
            // Bước 1: Tạo thư mục Assets/_Project/Animations/Player nếu chưa có
            EnsureFolders();

            // Bước 2: Nạp toàn bộ 24 sprite từ Assets/_Sprites/Character.png theo đúng thứ tự Character_0..Character_23
            List<Sprite> sprites = LoadSortedCharacterSprites();
            if (sprites.Count < 24)
            {
                Debug.LogError($"[CharacterAnimationSetupTool] Cần đủ 24 sprite trong {CharacterSpriteSheetPath}, hiện chỉ tìm thấy {sprites.Count}.");
                return;
            }

            // Bước 3: Tạo 4 clip Idle (2 frame) và 4 clip Run (4 frame) theo thứ tự Dưới, Trên, Trái, Phải
            AnimationClip idleDown = CreateSpriteClip("Idle_Down", new[] { sprites[0], sprites[1] }, 4f);
            AnimationClip idleUp = CreateSpriteClip("Idle_Up", new[] { sprites[2], sprites[3] }, 4f);
            AnimationClip idleLeft = CreateSpriteClip("Idle_Left", new[] { sprites[4], sprites[5] }, 4f);
            AnimationClip idleRight = CreateSpriteClip("Idle_Right", new[] { sprites[6], sprites[7] }, 4f);

            AnimationClip runDown = CreateSpriteClip("Run_Down", new[] { sprites[8], sprites[9], sprites[10], sprites[11] }, 8f);
            AnimationClip runUp = CreateSpriteClip("Run_Up", new[] { sprites[12], sprites[13], sprites[14], sprites[15] }, 8f);
            AnimationClip runLeft = CreateSpriteClip("Run_Left", new[] { sprites[16], sprites[17], sprites[18], sprites[19] }, 8f);
            AnimationClip runRight = CreateSpriteClip("Run_Right", new[] { sprites[20], sprites[21], sprites[22], sprites[23] }, 8f);

            // Bước 4: Tạo Animator Controller với Parameter (MoveX, MoveY, IsMoving) và 2 Blend Tree (Idle, Run)
            AnimatorController controller = CreateOrUpdateAnimatorController(
                idleDown, idleUp, idleLeft, idleRight,
                runDown, runUp, runLeft, runRight);

            // Bước 5: Cập nhật Player.prefab gắn Sprite, Animator và CharacterAnimatorController
            UpdatePlayerPrefab(sprites[0], controller);

            // Bước 6: Cập nhật lại tham chiếu trong GameplayScene.unity
            UpdatePlayerInGameplayScene();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[CharacterAnimationSetupTool] Đã tạo hoàn chỉnh 8 Animation Clip, PlayerAnimator.controller và cập nhật Player.prefab!");
        }

        private static void EnsureFolders()
        {
            if (!AssetDatabase.IsValidFolder(AnimationsRootDir))
            {
                AssetDatabase.CreateFolder("Assets/_Project", "Animations");
            }

            if (!AssetDatabase.IsValidFolder(PlayerAnimationsDir))
            {
                AssetDatabase.CreateFolder(AnimationsRootDir, "Player");
            }
        }

        private static List<Sprite> LoadSortedCharacterSprites()
        {
            UnityEngine.Object[] assets = AssetDatabase.LoadAllAssetsAtPath(CharacterSpriteSheetPath);
            return assets
                .OfType<Sprite>()
                .OrderBy(s => ExtractSpriteIndex(s.name))
                .ToList();
        }

        private static int ExtractSpriteIndex(string spriteName)
        {
            int underscore = spriteName.LastIndexOf('_');
            if (underscore >= 0 && int.TryParse(spriteName.Substring(underscore + 1), out int index))
            {
                return index;
            }

            return int.MaxValue;
        }

        private static AnimationClip CreateSpriteClip(string clipName, Sprite[] frames, float fps)
        {
            string clipPath = $"{PlayerAnimationsDir}/{clipName}.anim";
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

            // Tạo ObjectReferenceKeyframe cho SpriteRenderer.m_Sprite, lặp lại frame đầu ở cuối để mỗi frame giữ đúng 1/fps giây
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

        private static AnimatorController CreateOrUpdateAnimatorController(
            AnimationClip idleDown,
            AnimationClip idleUp,
            AnimationClip idleLeft,
            AnimationClip idleRight,
            AnimationClip runDown,
            AnimationClip runUp,
            AnimationClip runLeft,
            AnimationClip runRight)
        {
            if (File.Exists(AnimatorControllerPath))
            {
                AssetDatabase.DeleteAsset(AnimatorControllerPath);
            }

            AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(AnimatorControllerPath);
            controller.AddParameter("MoveX", AnimatorControllerParameterType.Float);
            controller.AddParameter("MoveY", AnimatorControllerParameterType.Float);
            controller.AddParameter("IsMoving", AnimatorControllerParameterType.Bool);

            AnimatorStateMachine rootSm = controller.layers[0].stateMachine;

            // Blend Tree cho trạng thái Idle
            AnimatorState idleState = controller.CreateBlendTreeInController("Idle", out BlendTree idleTree, 0);
            ConfigureDirectionalBlendTree(idleTree, "IdleBlendTree", idleDown, idleUp, idleLeft, idleRight);

            // Blend Tree cho trạng thái Run
            AnimatorState runState = controller.CreateBlendTreeInController("Run", out BlendTree runTree, 0);
            ConfigureDirectionalBlendTree(runTree, "RunBlendTree", runDown, runUp, runLeft, runRight);

            rootSm.defaultState = idleState;

            // Transition Idle -> Run khi IsMoving == true
            AnimatorStateTransition toRun = idleState.AddTransition(runState);
            toRun.hasExitTime = false;
            toRun.duration = 0f;
            toRun.AddCondition(AnimatorConditionMode.If, 0f, "IsMoving");

            // Transition Run -> Idle khi IsMoving == false
            AnimatorStateTransition toIdle = runState.AddTransition(idleState);
            toIdle.hasExitTime = false;
            toIdle.duration = 0f;
            toIdle.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsMoving");

            EditorUtility.SetDirty(controller);
            return controller;
        }

        private static void ConfigureDirectionalBlendTree(
            BlendTree tree,
            string treeName,
            AnimationClip downClip,
            AnimationClip upClip,
            AnimationClip leftClip,
            AnimationClip rightClip)
        {
            tree.name = treeName;
            tree.blendType = BlendTreeType.SimpleDirectional2D;
            tree.blendParameter = "MoveX";
            tree.blendParameterY = "MoveY";
            tree.useAutomaticThresholds = false;

            tree.AddChild(downClip, new Vector2(0f, -1f));
            tree.AddChild(upClip, new Vector2(0f, 1f));
            tree.AddChild(leftClip, new Vector2(-1f, 0f));
            tree.AddChild(rightClip, new Vector2(1f, 0f));
        }

        private static void UpdatePlayerPrefab(Sprite defaultSprite, AnimatorController controller)
        {
            GameObject prefabRoot = PrefabUtility.LoadPrefabContents(PlayerPrefabPath);
            if (prefabRoot == null)
            {
                Debug.LogError($"[CharacterAnimationSetupTool] Không tìm thấy {PlayerPrefabPath}.");
                return;
            }

            try
            {
                Transform visualTf = prefabRoot.transform.Find("VisualSprite25D");
                if (visualTf == null)
                {
                    Debug.LogError("[CharacterAnimationSetupTool] Không tìm thấy child VisualSprite25D trên Player.prefab.");
                    return;
                }

                // Cập nhật SpriteRenderer từ Character.png (pivot 0,0 -> dịch trái nửa chiều rộng để đứng cân tâm)
                SpriteRenderer sr = visualTf.GetComponent<SpriteRenderer>();
                if (sr != null)
                {
                    sr.sprite = defaultSprite;
                    sr.color = Color.white;
                }

                visualTf.localPosition = new Vector3(-0.60f, 0.02f, 0f);
                visualTf.localScale = new Vector3(5.5f, 5.5f, 1f);

                Animator animator = visualTf.GetComponent<Animator>();
                if (animator == null)
                {
                    animator = visualTf.gameObject.AddComponent<Animator>();
                }
                animator.runtimeAnimatorController = controller;

                CharacterAnimatorController charAnimCtrl = prefabRoot.GetComponent<CharacterAnimatorController>();
                if (charAnimCtrl == null)
                {
                    charAnimCtrl = prefabRoot.AddComponent<CharacterAnimatorController>();
                }

                SerializedObject charAnimSer = new SerializedObject(charAnimCtrl);
                charAnimSer.FindProperty("_animator").objectReferenceValue = animator;
                charAnimSer.ApplyModifiedPropertiesWithoutUndo();

                PlayerMovement movement = prefabRoot.GetComponent<PlayerMovement>();
                if (movement != null)
                {
                    SerializedObject moveSer = new SerializedObject(movement);
                    moveSer.FindProperty("_characterAnimator").objectReferenceValue = charAnimCtrl;
                    moveSer.ApplyModifiedPropertiesWithoutUndo();
                }

                PrefabUtility.SaveAsPrefabAsset(prefabRoot, PlayerPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(prefabRoot);
            }
        }

        private static void UpdatePlayerInGameplayScene()
        {
            Scene scene = EditorSceneManager.OpenScene(GameplayScenePath, OpenSceneMode.Single);
            GameObject playerObj = GameObject.Find("Player");
            if (playerObj != null)
            {
                PlayerMovement movement = playerObj.GetComponent<PlayerMovement>();
                CharacterAnimatorController charAnim = playerObj.GetComponent<CharacterAnimatorController>();
                GameObject systemsObj = GameObject.Find("GameSystems");
                MatchStateController matchState = systemsObj != null ? systemsObj.GetComponent<MatchStateController>() : null;

                if (movement != null && charAnim != null)
                {
                    SerializedObject moveSer = new SerializedObject(movement);
                    moveSer.FindProperty("_characterAnimator").objectReferenceValue = charAnim;
                    if (matchState != null)
                    {
                        moveSer.FindProperty("_matchStateController").objectReferenceValue = matchState;
                    }
                    moveSer.ApplyModifiedPropertiesWithoutUndo();
                }
            }

            EditorSceneManager.SaveScene(scene);
        }
    }
}
