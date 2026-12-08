using SwipeBound.Tiles;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace SwipeBound.EditorTools
{
    /// <summary>
    /// Custom Editor cho WeightedRuleTile, bổ sung ô nhập Weight và hiển thị tỷ lệ %
    /// cho từng Sprite trong các Rule có Output = Random.
    /// </summary>
    [CustomEditor(typeof(WeightedRuleTile))]
    [CanEditMultipleObjects]
    public class WeightedRuleTileEditor : RuleTileEditor
    {
        public override void OnInspectorGUI()
        {
            // Bước 1: Vẽ giao diện chuẩn của RuleTile
            base.OnInspectorGUI();

            WeightedRuleTile tile = target as WeightedRuleTile;
            if (tile == null || tile.m_TilingRules == null)
            {
                return;
            }

            // Bước 2: Vẽ khu vực chỉnh sửa Weight cho các Rule dùng Output: Random
            EditorGUILayout.Space(10f);
            EditorGUILayout.LabelField("Sprite Weights (Output: Random)", EditorStyles.boldLabel);

            bool hasRandomRule = false;

            for (int i = 0; i < tile.m_TilingRules.Count; i++)
            {
                RuleTile.TilingRule rule = tile.m_TilingRules[i];
                if (rule.m_Output != RuleTile.TilingRuleOutput.OutputSprite.Random ||
                    rule.m_Sprites == null ||
                    rule.m_Sprites.Length == 0)
                {
                    continue;
                }

                hasRandomRule = true;
                float[] weights = tile.GetOrCreateWeights(rule);
                if (weights == null)
                {
                    continue;
                }

                // Tính tổng weight để hiển thị % tỷ lệ xuất hiện
                float totalWeight = 0f;
                for (int j = 0; j < weights.Length; j++)
                {
                    totalWeight += Mathf.Max(0f, weights[j]);
                }

                EditorGUILayout.BeginVertical(EditorStyles.helpBox);
                EditorGUILayout.LabelField($"Rule #{i + 1} ({rule.m_Sprites.Length} Sprites)", EditorStyles.miniBoldLabel);

                EditorGUI.BeginChangeCheck();
                for (int j = 0; j < rule.m_Sprites.Length; j++)
                {
                    Sprite sprite = rule.m_Sprites[j];
                    string spriteName = sprite != null ? sprite.name : $"Sprite {j}";
                    float percent = totalWeight > 0f ? (Mathf.Max(0f, weights[j]) / totalWeight) * 100f : 0f;

                    EditorGUILayout.BeginHorizontal();
                    EditorGUILayout.LabelField(spriteName, GUILayout.MinWidth(100f));
                    weights[j] = Mathf.Max(0f, EditorGUILayout.FloatField(weights[j], GUILayout.Width(70f)));
                    EditorGUILayout.LabelField($"({percent:F1}%)", GUILayout.Width(55f));
                    EditorGUILayout.EndHorizontal();
                }

                if (EditorGUI.EndChangeCheck())
                {
                    Undo.RecordObject(tile, "Update WeightedRuleTile Weights");
                    tile.SetWeights(rule, weights);
                    EditorUtility.SetDirty(tile);
                }

                EditorGUILayout.EndVertical();
            }

            if (!hasRandomRule)
            {
                EditorGUILayout.HelpBox("Chưa có Rule nào đặt Output = Random.", MessageType.Info);
            }
        }
    }
}
