using System;
using System.Collections.Generic;
using Swiping.Core.Localization;
using TMPro;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Swiping.Core
{
    /// <summary>
    /// Cấu hình hiển thị theo loại TextValue: màu chữ và màu viền (bình thường và chí mạng).
    /// </summary>
    [Serializable]
    public class TextValueVisualConfig
    {
        [Tooltip("Màu chữ.")]
        [SerializeField] private Color textColor = Color.white;

        [Tooltip("Màu viền chữ khi không chí mạng (mặc định đen).")]
        [SerializeField] private Color normalOutlineColor = Color.black;

        [Tooltip("Màu viền chữ khi chí mạng (mặc định đỏ).")]
        [SerializeField] private Color critOutlineColor = Color.red;

        public Color TextColor
        {
            get => textColor;
            set => textColor = value;
        }

        public Color NormalOutlineColor
        {
            get => normalOutlineColor;
            set => normalOutlineColor = value;
        }

        public Color CritOutlineColor
        {
            get => critOutlineColor;
            set => critOutlineColor = value;
        }

        public TextValueVisualConfig(Color textColor, Color normalOutlineColor, Color critOutlineColor)
        {
            this.textColor = textColor;
            this.normalOutlineColor = normalOutlineColor;
            this.critOutlineColor = critOutlineColor;
        }
    }

    /// <summary>
    /// Singleton hiển thị TextValue (sát thương, hồi máu, chí mạng,...) bằng pooling.
    /// </summary>
    [DisallowMultipleComponent]
    public class TextValueManager : MonoBehaviour
    {
        private enum TextValueType
        {
            CharacterDamageReceived,
            EnemyDamageReceived,
            CharacterHeal,
            EnemyHeal,
            ShieldDamageBlocked,
            StatusKnockback,
            StatusStun,
            StatusSlow,
            StatusPull
        }

        #region Inspector fields

        [Header("Pool")]
        [Tooltip("Số TextValue tạo sẵn lúc khởi tạo.")]
        [SerializeField, Min(0)] private int prewarmCount = 20;

        [Tooltip("Số TextValue hiển thị tối đa cùng lúc. Vượt quá sẽ tái sử dụng cái cũ nhất.")]
        [SerializeField, Min(1)] private int maxActiveCount = 64;

        [Header("Spawn")]
        [Tooltip("Bán kính vùng xuất hiện ngẫu nhiên quanh vị trí nguồn (world space).")]
        [SerializeField, Min(0f)] private float spawnRadius = 0.5f;

        [Header("Movement")]
        [Tooltip("Tốc độ di chuyển ra khỏi tâm (đơn vị / giây).")]
        [SerializeField, Min(0f)] private float moveSpeed = 1f;

        [Tooltip("Thời gian TextValue hiển thị trước khi trả về pool (giây).")]
        [SerializeField, Min(0.01f)] private float lifetime = 0.5f;

        [Header("Font Settings (Chung cho mọi loại)")]
        [Tooltip("Font hiển thị. Để trống sẽ dùng default font của TMP Settings (LiberationSans SDF).")]
        [SerializeField] private TMP_FontAsset font;

        [Tooltip("Sort order để TextValue hiện trên sprite (URP 2D).")]
        [SerializeField] private int sortingOrder = 500;

        [Header("Normal Styling (Không chí mạng)")]
        [Tooltip("Cỡ chữ thông thường.")]
        [SerializeField, Min(1)] private int normalFontSize = 14;

        [Tooltip("Độ dày viền chữ thông thường (0 = không viền, thường từ 0.1 - 0.5).")]
        [SerializeField, Range(0f, 1f)] private float normalOutlineThickness = 0.2f;

        [Header("Critical Styling (Chí mạng)")]
        [Tooltip("Cỡ chữ khi đánh chí mạng (thường lớn hơn cỡ chữ thông thường).")]
        [SerializeField, Min(1)] private int critFontSize = 18;

        [Tooltip("Độ dày viền chữ khi đánh chí mạng.")]
        [SerializeField, Range(0f, 1f)] private float critOutlineThickness = 0.35f;

        [Header("Color Configurations")]
        [Tooltip("Cấu hình màu cho Nhân vật nhận sát thương (Mặc định: chữ Trắng, viền thường Đen, viền chí mạng Đỏ).")]
        [SerializeField]
        private TextValueVisualConfig charDamageConfig = new TextValueVisualConfig(Color.white, Color.black, Color.red);

        [Tooltip("Cấu hình màu cho Enemy nhận sát thương (Mặc định: chữ Vàng, viền thường Đen, viền chí mạng Đỏ).")]
        [SerializeField]
        private TextValueVisualConfig enemyDamageConfig = new TextValueVisualConfig(Color.yellow, Color.black, Color.red);

        [Tooltip("Cấu hình màu cho Nhân vật hồi máu (Mặc định: chữ Xanh lá, viền thường Đen, viền chí mạng Đỏ).")]
        [SerializeField]
        private TextValueVisualConfig charHealConfig = new TextValueVisualConfig(Color.green, Color.black, Color.red);

        [Tooltip("Cấu hình màu cho Enemy hồi máu (Mặc định: chữ Xanh lá, viền thường Đen, viền chí mạng Đỏ).")]
        [SerializeField]
        private TextValueVisualConfig enemyHealConfig = new TextValueVisualConfig(Color.green, Color.black, Color.red);

        [Tooltip("Cấu hình màu cho Sát thương bị chặn bởi khiên (Mặc định: chữ Xanh dương, viền thường Đen, viền chí mạng Đỏ).")]
        [SerializeField]
        private TextValueVisualConfig shieldBlockConfig = new TextValueVisualConfig(new Color(0.2f, 0.6f, 1f), Color.black, Color.red);

        [Header("Crowd Control Color Configurations")]
        [Tooltip("Cấu hình màu cho hiệu ứng Đẩy lùi (Mặc định: chữ Cam).")]
        [SerializeField]
        private TextValueVisualConfig knockbackConfig = new TextValueVisualConfig(new Color(1f, 0.55f, 0.1f), Color.black, Color.red);

        [Tooltip("Cấu hình màu cho hiệu ứng Choáng (Mặc định: chữ Vàng đậm).")]
        [SerializeField]
        private TextValueVisualConfig stunConfig = new TextValueVisualConfig(new Color(1f, 0.85f, 0.1f), Color.black, Color.red);

        [Tooltip("Cấu hình màu cho hiệu ứng Làm chậm (Mặc định: chữ Xanh băng).")]
        [SerializeField]
        private TextValueVisualConfig slowConfig = new TextValueVisualConfig(new Color(0.35f, 0.85f, 1f), Color.black, Color.red);

        [Tooltip("Cấu hình màu cho hiệu ứng Hút / Kéo (Mặc định: chữ Tím).")]
        [SerializeField]
        private TextValueVisualConfig pullConfig = new TextValueVisualConfig(new Color(0.75f, 0.4f, 1f), Color.black, Color.red);

        [Header("Lifetime Curves")]
        [Tooltip("Alpha nhân (0..1) theo tiến độ lifetime: 0 = mới spawn, 1 = hết lifetime.")]
        [SerializeField] private AnimationCurve alphaOverLifetime = new AnimationCurve(
            new Keyframe(0f, 1f),
            new Keyframe(0.7f, 1f),
            new Keyframe(1f, 0f));

        [Tooltip("Scale nhân theo tiến độ lifetime: 0 = mới spawn, 1 = hết lifetime.")]
        [SerializeField] private AnimationCurve scaleOverLifetime = new AnimationCurve(
            new Keyframe(0f, 1f),
            new Keyframe(0.7f, 1f),
            new Keyframe(1f, 0f));

        #endregion

        #region Singleton

        private static TextValueManager m_Instance;

        /// <summary>Đảm bảo cảnh báo thiếu Outline chỉ in một lần cho cả phiên.</summary>
        private static bool s_OutlineWarningLogged;

        /// <summary>Instance duy nhất. Tự tạo GameObject nếu chưa có trong Scene.</summary>
        public static TextValueManager Instance
        {
            get
            {
                if (m_Instance == null)
                {
                    m_Instance = FindAnyObjectByType<TextValueManager>();
                    if (m_Instance == null)
                    {
                        var go = new GameObject(nameof(TextValueManager));
                        m_Instance = go.AddComponent<TextValueManager>();
                    }
                }

                return m_Instance;
            }
        }

        #endregion

        #region Pool state

        /// <summary>Trạng thái của 1 TextValue (cache component + trạng thái bay + màu).</summary>
        private struct ActiveItem
        {
            public GameObject Go;
            public Transform Transform;
            public TextMeshPro Text;
            public MeshRenderer Renderer;
            public Vector3 Direction;
            public Vector3 BaseScale;
            public Color BaseColor;
            public float Elapsed;
        }

        private readonly Stack<ActiveItem> m_Pool = new Stack<ActiveItem>();
        private readonly List<ActiveItem> m_Active = new List<ActiveItem>();

        private Transform m_Container;

        #endregion

        #region Lifecycle

        private void Awake()
        {
            if (m_Instance != null && m_Instance != this)
            {
                Debug.LogWarning($"[{nameof(TextValueManager)}] Có instance trùng, giữ instance đầu tiên.");
                Destroy(gameObject);
                return;
            }

            m_Instance = this;

            var container = new GameObject("TextValuePool");
            m_Container = container.transform;
            m_Container.SetParent(transform, false);

            Prewarm();
        }

        private void OnDestroy()
        {
            if (m_Instance == this) m_Instance = null;
        }

        private void Update()
        {
            float deltaTime = Time.deltaTime;

            for (int i = m_Active.Count - 1; i >= 0; i--)
            {
                ActiveItem item = m_Active[i];
                item.Elapsed += deltaTime;

                if (item.Elapsed >= lifetime)
                {
                    item.Go.SetActive(false);
                    m_Pool.Push(item);
                    m_Active.RemoveAt(i);
                    continue;
                }

                item.Transform.position += item.Direction * (moveSpeed * deltaTime);

                ApplyVisual(item, item.Elapsed / lifetime);

                m_Active[i] = item;
            }
        }

        private void OnValidate()
        {
            prewarmCount = Mathf.Max(0, prewarmCount);
            maxActiveCount = Mathf.Max(1, maxActiveCount);
            spawnRadius = Mathf.Max(0f, spawnRadius);
            moveSpeed = Mathf.Max(0f, moveSpeed);
            lifetime = Mathf.Max(0.01f, lifetime);
            normalFontSize = Mathf.Max(1, normalFontSize);
            critFontSize = Mathf.Max(1, critFontSize);
            normalOutlineThickness = Mathf.Clamp01(normalOutlineThickness);
            critOutlineThickness = Mathf.Clamp01(critOutlineThickness);
        }

        #endregion

        #region Public API

        public void ShowCharacterDamageReceived(float damage, Vector3 worldPosition, bool isCritical = false)
        {
            // Bước 1: Định dạng giá trị sát thương nhân vật nhận vào sang số nguyên và hiển thị
            SpawnTextInternal(TextValueType.CharacterDamageReceived, Mathf.RoundToInt(damage).ToString(), worldPosition, isCritical);
        }

        public void ShowEnemyDamageReceived(float damage, Vector3 worldPosition, bool isCritical = false)
        {
            // Bước 1: Định dạng giá trị sát thương quái nhận vào sang số nguyên và hiển thị
            SpawnTextInternal(TextValueType.EnemyDamageReceived, Mathf.RoundToInt(damage).ToString(), worldPosition, isCritical);
        }

        public void ShowCharacterHeal(float healAmount, Vector3 worldPosition, bool isCritical = false)
        {
            // Bước 1: Định dạng lượng máu nhân vật hồi phục sang số nguyên và hiển thị
            SpawnTextInternal(TextValueType.CharacterHeal, Mathf.RoundToInt(healAmount).ToString(), worldPosition, isCritical);
        }

        public void ShowEnemyHeal(float healAmount, Vector3 worldPosition, bool isCritical = false)
        {
            // Bước 1: Định dạng lượng máu quái hồi phục sang số nguyên và hiển thị
            SpawnTextInternal(TextValueType.EnemyHeal, Mathf.RoundToInt(healAmount).ToString(), worldPosition, isCritical);
        }

        public void ShowShieldDamageBlocked(float absorbedAmount,    Vector3 worldPosition, bool isCritical = false)
        {
            // Bước 1: Định dạng lượng sát thương bị khiên chặn sang số nguyên và hiển thị
            SpawnTextInternal(TextValueType.ShieldDamageBlocked, Mathf.RoundToInt(absorbedAmount).ToString(), worldPosition, isCritical);
        }

        public void ShowStatusKnockback(Vector3 worldPosition)
        {
            // Bước 1: Lấy chuỗi Đẩy lùi theo ngôn ngữ hiện tại và hiển thị
            SpawnTextInternal(TextValueType.StatusKnockback, LocalizationService.Get("Knockback", "Đẩy lùi"), worldPosition, false);
        }

        public void ShowStatusStun(Vector3 worldPosition)
        {
            // Bước 1: Lấy chuỗi Choáng theo ngôn ngữ hiện tại và hiển thị
            SpawnTextInternal(TextValueType.StatusStun, LocalizationService.Get("Stun", "Choáng"), worldPosition, false);
        }

        public void ShowStatusSlow(Vector3 worldPosition, float slowRatio = 0f)
        {
            // Bước 1: Định dạng chuỗi Làm chậm (kèm % làm chậm nếu > 0) theo ngôn ngữ hiện tại
            string message;
            if (slowRatio > 0f)
            {
                int percent = Mathf.RoundToInt(Mathf.Clamp01(slowRatio) * 100f);
                message = LocalizationService.Get($"Slow -{percent}%", $"Làm chậm -{percent}%");
            }
            else
            {
                message = LocalizationService.Get("Slow", "Làm chậm");
            }

            // Bước 2: Hiển thị chữ hiệu ứng Làm chậm
            SpawnTextInternal(TextValueType.StatusSlow, message, worldPosition, false);
        }

        public void ShowStatusPull(Vector3 worldPosition)
        {
            // Bước 1: Lấy chuỗi Hút theo ngôn ngữ hiện tại và hiển thị
            SpawnTextInternal(TextValueType.StatusPull, LocalizationService.Get("Pull", "Hút"), worldPosition, false);
        }

        private void SpawnTextInternal(TextValueType type, string displayText, Vector3 worldPosition, bool isCritical)
        {
            ActiveItem item = RentItem();

            // Vị trí xuất hiện ngẫu nhiên trong bán kính quanh tâm
            Vector2 offset = Random.insideUnitCircle * spawnRadius;
            Vector3 spawnPosition = worldPosition + new Vector3(offset.x, offset.y, 0f);

            // Hướng di chuyển ra ngoài
            Vector3 direction = spawnPosition - worldPosition;
            direction += Vector3.forward;
            if (direction.sqrMagnitude <= 0.0001f)
            {
                Vector2 randomDirection = Random.insideUnitCircle;
                direction = new Vector3(randomDirection.x, randomDirection.y, 0f);
            }
            if (direction.sqrMagnitude <= 0.0001f) direction = Vector3.right;
            direction.Normalize();

            item.Elapsed = 0f;
            item.Direction = direction;
            item.Transform.position = spawnPosition;

            // Xác định cấu hình hiển thị
            TextValueVisualConfig config = GetConfig(type);
            int targetFontSize = isCritical ? critFontSize : normalFontSize;
            float targetOutlineThickness = isCritical ? critOutlineThickness : normalOutlineThickness;
            Color targetOutlineColor = isCritical ? config.CritOutlineColor : config.NormalOutlineColor;
            Color targetTextColor = config.TextColor;

            item.BaseColor = targetTextColor;

            // Thiết lập Font & Text
            item.Text.font = font != null ? font : TMP_Settings.defaultFontAsset;
            item.Text.fontSize = targetFontSize;
            item.Text.text = displayText;

            item.Text.ForceMeshUpdate();

            Material textMaterial = item.Text.fontMaterial;

            if (textMaterial != null &&
                textMaterial.HasProperty(ShaderUtilities.ID_OutlineColor) &&
                textMaterial.HasProperty(ShaderUtilities.ID_OutlineWidth))
            {
                textMaterial.SetColor(ShaderUtilities.ID_OutlineColor, targetOutlineColor);
                textMaterial.SetFloat(ShaderUtilities.ID_OutlineWidth, targetOutlineThickness);

                if (targetOutlineThickness > 0f)
                    textMaterial.EnableKeyword("OUTLINE_ON");
                else
                    textMaterial.DisableKeyword("OUTLINE_ON");

                item.Text.fontMaterial = textMaterial;
                item.Text.SetMaterialDirty();
                item.Text.ForceMeshUpdate();
            }
            else
            {
                if (!s_OutlineWarningLogged)
                {
                    s_OutlineWarningLogged = true;
                    Debug.LogWarning(
                        $"[{nameof(TextValueManager)}] Font material không hỗ trợ Outline. " +
                        "Hãy dùng TMP Distance Field shader cho Font Asset.",
                        item.Go);
                }
            }

            item.Renderer.sortingOrder = sortingOrder;

            // Reset visual tại mốc 0 của lifetime
            ApplyVisual(item, 0f);

            if (!item.Go.activeSelf) item.Go.SetActive(true);
            m_Active.Add(item);
        }

        #endregion

        #region Helpers

        private TextValueVisualConfig GetConfig(TextValueType type)
        {
            switch (type)
            {
                case TextValueType.CharacterDamageReceived:
                    return charDamageConfig ?? (charDamageConfig = new TextValueVisualConfig(Color.white, Color.black, Color.red));
                case TextValueType.EnemyDamageReceived:
                    return enemyDamageConfig ?? (enemyDamageConfig = new TextValueVisualConfig(Color.yellow, Color.black, Color.red));
                case TextValueType.CharacterHeal:
                    return charHealConfig ?? (charHealConfig = new TextValueVisualConfig(Color.green, Color.black, Color.red));
                case TextValueType.EnemyHeal:
                    return enemyHealConfig ?? (enemyHealConfig = new TextValueVisualConfig(Color.green, Color.black, Color.red));
                case TextValueType.ShieldDamageBlocked:
                    return shieldBlockConfig ?? (shieldBlockConfig = new TextValueVisualConfig(new Color(0.2f, 0.6f, 1f), Color.black, Color.red));
                case TextValueType.StatusKnockback:
                    return knockbackConfig ?? (knockbackConfig = new TextValueVisualConfig(new Color(1f, 0.55f, 0.1f), Color.black, Color.red));
                case TextValueType.StatusStun:
                    return stunConfig ?? (stunConfig = new TextValueVisualConfig(new Color(1f, 0.85f, 0.1f), Color.black, Color.red));
                case TextValueType.StatusSlow:
                    return slowConfig ?? (slowConfig = new TextValueVisualConfig(new Color(0.35f, 0.85f, 1f), Color.black, Color.red));
                case TextValueType.StatusPull:
                    return pullConfig ?? (pullConfig = new TextValueVisualConfig(new Color(0.75f, 0.4f, 1f), Color.black, Color.red));
                default:
                    return enemyDamageConfig;
            }
        }

        #endregion

        #region Pool internals

        private void Prewarm()
        {
            for (int i = 0; i < prewarmCount; i++)
            {
                ActiveItem item = CreateItem();
                item.Go.SetActive(false);
                m_Pool.Push(item);
            }
        }

        private ActiveItem RentItem()
        {
            if (m_Pool.Count > 0) return m_Pool.Pop();

            if (m_Active.Count >= maxActiveCount)
            {
                ActiveItem oldest = m_Active[0];
                m_Active.RemoveAt(0);
                return oldest;
            }

            return CreateItem();
        }

        private ActiveItem CreateItem()
        {
            var go = new GameObject("TextValue");
            if (m_Container != null) go.transform.SetParent(m_Container, false);

            var text = go.AddComponent<TextMeshPro>();
            text.alignment = TextAlignmentOptions.Center;

            var meshRenderer = go.GetComponent<MeshRenderer>();

            return new ActiveItem
            {
                Go = go,
                Transform = go.transform,
                Text = text,
                Renderer = meshRenderer,
                BaseScale = Vector3.one,
                BaseColor = Color.white,
                Elapsed = 0f,
            };
        }

        private void ApplyVisual(ActiveItem item, float progress)
        {
            float alphaMultiplier = alphaOverLifetime != null
                ? Mathf.Clamp01(alphaOverLifetime.Evaluate(progress))
                : 1f;
            float scaleMultiplier = scaleOverLifetime != null
                ? Mathf.Clamp01(scaleOverLifetime.Evaluate(progress))
                : 1f;

            Color displayColor = item.BaseColor;
            displayColor.a *= alphaMultiplier;

            item.Text.color = displayColor;
            item.Transform.localScale = item.BaseScale * scaleMultiplier;
        }

        #endregion
    }
}
