using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace SwipeBound.Tiles
{
    /// <summary>
    /// Kiểu phân bổ ngẫu nhiên cho các Sprite có trọng số.
    /// </summary>
    public enum RandomDistributionType
    {
        [Tooltip("Phân bổ dạng sóng Perlin (Mặc định). Kéo thanh trượt Noise để điều khiển: Noise nhỏ = tạo thành từng cụm/khóm lớn; Noise lớn = xáo trộn rải rác.")]
        PerlinClustered,

        [Tooltip("Phân bổ ngẫu nhiên độc lập từng ô dựa theo hàm băm tọa độ (Độ chuẩn xác theo tỷ lệ % trọng số cao nhất).")]
        UniformScattered
    }

    /// <summary>
    /// Custom RuleTile mở rộng cho phép tùy chỉnh trọng số (Weights) cho từng Sprite trong Output: Random.
    /// Giúp phân bổ tỷ lệ xuất hiện không đồng đều (Ví dụ: Đất thường 80%, Đất có hoa 15%, Đất có đá 5%).
    /// </summary>
    [CreateAssetMenu(fileName = "New Weighted Rule Tile", menuName = "2D/Tiles/Weighted Rule Tile", order = 100)]
    public class WeightedRuleTile : RuleTile
    {
        [Header("Kiểu phân bổ ngẫu nhiên")]
        [Tooltip("PerlinClustered (Mặc định): Sử dụng thanh trượt Noise của từng Rule để tạo cụm hoặc rải rác.\nUniformScattered: Phân bổ hạt ngẫu nhiên đều đặn từng ô.")]
        public RandomDistributionType distributionType = RandomDistributionType.PerlinClustered;

        [Serializable]
        public class RuleWeightData
        {
            public int ruleId;
            public float[] weights = Array.Empty<float>();
        }

        [SerializeField, HideInInspector]
        public List<RuleWeightData> m_RuleWeights = new();

        /// <summary>
        /// Lấy mảng trọng số cho một Rule cụ thể.
        /// </summary>
        public float[] GetWeights(TilingRule rule)
        {
            if (rule == null) return null;
            for (int i = 0; i < m_RuleWeights.Count; i++)
            {
                if (m_RuleWeights[i].ruleId == rule.m_Id)
                    return m_RuleWeights[i].weights;
            }
            return null;
        }

        /// <summary>
        /// Gán hoặc cập nhật mảng trọng số cho một Rule.
        /// </summary>
        public void SetWeights(TilingRule rule, float[] newWeights)
        {
            if (rule == null) return;
            for (int i = 0; i < m_RuleWeights.Count; i++)
            {
                if (m_RuleWeights[i].ruleId == rule.m_Id)
                {
                    m_RuleWeights[i].weights = newWeights;
                    return;
                }
            }
            m_RuleWeights.Add(new RuleWeightData { ruleId = rule.m_Id, weights = newWeights });
        }

        /// <summary>
        /// Lấy hoặc khởi tạo mảng trọng số tương ứng với số lượng sprite trong Rule (mặc định trọng số = 1 cho mỗi sprite).
        /// </summary>
        public float[] GetOrCreateWeights(TilingRule rule)
        {
            if (rule == null || rule.m_Sprites == null) return null;

            int count = rule.m_Sprites.Length;
            for (int i = 0; i < m_RuleWeights.Count; i++)
            {
                if (m_RuleWeights[i].ruleId == rule.m_Id)
                {
                    var existing = m_RuleWeights[i].weights;
                    if (existing == null || existing.Length != count)
                    {
                        var resized = new float[count];
                        for (int j = 0; j < count; j++)
                        {
                            resized[j] = (existing != null && j < existing.Length) ? existing[j] : 1f;
                        }
                        m_RuleWeights[i].weights = resized;
                        return resized;
                    }
                    return existing;
                }
            }

            // Tạo mới với trọng số mặc định = 1f cho mọi sprite
            var defWeights = new float[count];
            for (int j = 0; j < count; j++) defWeights[j] = 1f;

            m_RuleWeights.Add(new RuleWeightData { ruleId = rule.m_Id, weights = defWeights });
            return defWeights;
        }

        /// <summary>
        /// Tính giá trị Perlin Noise chính xác cao theo tần số scale (thanh trượt Noise) và seed của Rule.
        /// Sử dụng offset số nguyên tố vừa phải để tránh lỗi mất độ chính xác số thực (Float Truncation) của Unity.
        /// </summary>
        public static float GetPerlinNoise01(Vector3Int position, float scale, int ruleId)
        {
            float offsetX = ((ruleId + 1) * 17.13f) % 500f;
            float offsetY = ((ruleId + 1) * 31.37f) % 500f;
            float rawPerlin = Mathf.PerlinNoise((position.x + offsetX) * scale, (position.y + offsetY) * scale);

            // Chuẩn hóa Perlin Noise (Vốn tập trung trong khoảng 0.2 - 0.8) để trải rộng toàn bộ dải [0, 1]
            float normalized = Mathf.Clamp01((rawPerlin - 0.20f) / 0.60f);
            return normalized;
        }

        /// <summary>
        /// Hàm băm tọa độ 2D kết hợp với giá trị thanh trượt Noise để xáo trộn hạt.
        /// </summary>
        public static float GetCoordinateHash01(Vector3Int position, float scale, int ruleId)
        {
            unchecked
            {
                int scaleSeed = Mathf.RoundToInt(scale * 10000f);
                uint h = (uint)(position.x * 73856093 ^ position.y * 19349663 ^ position.z * 83492791 ^ ruleId * 2654435761u ^ scaleSeed * 104729u);
                h = (h ^ (h >> 16)) * 0x45d9f3b;
                h = (h ^ (h >> 16)) * 0x45d9f3b;
                h = h ^ (h >> 16);
                return (float)(h & 0xFFFFFF) / 16777216f;
            }
        }

        /// <summary>
        /// Ghi đè lấy dữ liệu Tile để áp dụng thuật toán chọn Sprite theo trọng số khi Output là Random.
        /// </summary>
        public override void GetTileData(Vector3Int position, ITilemap tilemap, ref TileData tileData)
        {
            // Để lớp cha RuleTile xử lý trước toàn bộ logic (Transform, GameObject, Collider, Default Sprite)
            base.GetTileData(position, tilemap, ref tileData);

            // Tìm Rule đang khớp với ô hiện tại
            var transform = Matrix4x4.identity;
            foreach (var rule in m_TilingRules)
            {
                if (RuleMatches(rule, position, tilemap, ref transform))
                {
                    // Nếu Rule này được cấu hình Output: Random và có từ 2 sprite trở lên
                    if (rule.m_Output == TilingRuleOutput.OutputSprite.Random && rule.m_Sprites != null && rule.m_Sprites.Length > 1)
                    {
                        var weights = GetWeights(rule);
                        if (weights != null && weights.Length == rule.m_Sprites.Length)
                        {
                            float totalWeight = 0f;
                            for (int i = 0; i < weights.Length; i++)
                            {
                                if (weights[i] > 0f) totalWeight += weights[i];
                            }

                            if (totalWeight > 0.0001f)
                            {
                                // SỬ DỤNG TRỰC TIẾP THANH TRƯỢT NOISE (rule.m_PerlinScale)
                                float rollVal;
                                if (distributionType == RandomDistributionType.PerlinClustered)
                                {
                                    rollVal = GetPerlinNoise01(position, rule.m_PerlinScale, rule.m_Id);
                                }
                                else
                                {
                                    rollVal = GetCoordinateHash01(position, rule.m_PerlinScale, rule.m_Id);
                                }

                                float roll = rollVal * totalWeight;
                                float accumulated = 0f;
                                int chosenIndex = rule.m_Sprites.Length - 1;

                                for (int i = 0; i < weights.Length; i++)
                                {
                                    float w = Mathf.Max(0f, weights[i]);
                                    accumulated += w;
                                    if (roll <= accumulated)
                                    {
                                        chosenIndex = i;
                                        break;
                                    }
                                }

                                tileData.sprite = rule.m_Sprites[chosenIndex];
                            }
                        }
                    }
                    break;
                }
            }
        }
    }
}
