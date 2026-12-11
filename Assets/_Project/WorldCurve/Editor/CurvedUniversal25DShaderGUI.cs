using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Swiping.WorldCurve.Editor
{
    public class CurvedUniversal25DShaderGUI : ShaderGUI
    {
        private static readonly string[] SurfaceModeLabels =
        {
            "Opaque (Đục)",
            "Alpha Cutout (Sprite 2.5D / Tilemap)",
            "Transparent (AoE / Trail / Mờ)"
        };

        public override void OnGUI(MaterialEditor materialEditor, MaterialProperty[] properties)
        {
            // Bước 1: Tìm các property cần thiết trên Material
            MaterialProperty surfaceModeProp = FindProperty("_SurfaceMode", properties, false);
            MaterialProperty receiveLightingProp = FindProperty("_ReceiveLighting", properties, false);
            MaterialProperty receiveShadowsProp = FindProperty("_ReceiveShadows", properties, false);
            MaterialProperty castShadowsProp = FindProperty("_CastShadows", properties, false);
            MaterialProperty cullProp = FindProperty("_Cull", properties, false);
            MaterialProperty mainTexProp = FindProperty("_MainTex", properties, false);
            MaterialProperty colorProp = FindProperty("_Color", properties, false);
            MaterialProperty cutoffProp = FindProperty("_Cutoff", properties, false);
            MaterialProperty minLightWrapProp = FindProperty("_MinLightWrap", properties, false);
            MaterialProperty zWriteProp = FindProperty("_ZWrite", properties, false);
            MaterialProperty gridEnabledProp = FindProperty("_GridEnabled", properties, false);
            MaterialProperty gridColorProp = FindProperty("_GridColor", properties, false);
            MaterialProperty gridScaleProp = FindProperty("_GridScale", properties, false);
            MaterialProperty gridWidthProp = FindProperty("_GridLineWidth", properties, false);
            MaterialProperty emissionEnabledProp = FindProperty("_EmissionEnabled", properties, false);
            MaterialProperty emissionColorProp = FindProperty("_EmissionColor", properties, false);
            MaterialProperty emissionStrengthProp = FindProperty("_EmissionStrength", properties, false);

            int previousSurface = surfaceModeProp != null ? Mathf.Clamp(Mathf.RoundToInt(surfaceModeProp.floatValue), 0, 2) : 1;
            bool surfaceChanged = false;

            EditorGUI.BeginChangeCheck();

            // Bước 2: Hiển thị Surface Type, Cull Mode và 3 tùy chọn Ánh sáng / Bóng đổ độc lập
            EditorGUILayout.LabelField("Chế độ Hiển thị (2.5D Curved)", EditorStyles.boldLabel);
            if (surfaceModeProp != null)
            {
                int nextSurface = EditorGUILayout.Popup("Surface Type", previousSurface, SurfaceModeLabels);
                if (nextSurface != previousSurface)
                {
                    surfaceModeProp.floatValue = nextSurface;
                    surfaceChanged = true;
                }
            }

            if (cullProp != null)
            {
                materialEditor.ShaderProperty(cullProp, "Cull Mode");
            }

            EditorGUILayout.Space(4);
            EditorGUILayout.LabelField("Ánh sáng & Bóng đổ", EditorStyles.boldLabel);
            DrawFloatToggle(receiveLightingProp, "Receive Lighting (Nhận ánh sáng)");
            DrawFloatToggle(receiveShadowsProp, "Receive Shadows (Nhận bóng từ đối tượng khác)");
            DrawFloatToggle(castShadowsProp, "Cast Shadows (Tạo bóng)");

            // Tùy chọn nâng cao khi ở chế độ Transparent: ZWrite & Alpha Clip vùng rỗng
            int activeSurface = surfaceModeProp != null ? Mathf.Clamp(Mathf.RoundToInt(surfaceModeProp.floatValue), 0, 2) : 1;
            bool transparentAlphaClipChanged = false;
            bool nextTransparentAlphaClip = false;

            if (activeSurface == 2 && materialEditor.target is Material activeMat)
            {
                EditorGUILayout.Space(4);
                EditorGUILayout.LabelField("Tùy chọn Transparent Nâng cao", EditorStyles.miniBoldLabel);

                if (zWriteProp != null)
                {
                    bool zWriteOn = zWriteProp.floatValue > 0.5f;
                    bool nextZWrite = EditorGUILayout.Toggle("ZWrite (Ghi Depth Buffer)", zWriteOn);
                    if (nextZWrite != zWriteOn)
                    {
                        zWriteProp.floatValue = nextZWrite ? 1f : 0f;
                    }
                }

                bool currentAlphaClip = activeMat.IsKeywordEnabled("_ALPHATEST_ON");
                nextTransparentAlphaClip = EditorGUILayout.Toggle("Alpha Clip Vùng Rỗng", currentAlphaClip);
                if (nextTransparentAlphaClip != currentAlphaClip)
                {
                    transparentAlphaClipChanged = true;
                }
            }

            EditorGUILayout.Space(6);
            EditorGUILayout.LabelField("Bề mặt & Màu sắc", EditorStyles.boldLabel);
            if (mainTexProp != null)
            {
                materialEditor.TexturePropertySingleLine(new GUIContent("Main Texture"), mainTexProp, colorProp);
                materialEditor.TextureScaleOffsetProperty(mainTexProp);
            }
            else if (colorProp != null)
            {
                materialEditor.ShaderProperty(colorProp, "Tint Color");
            }

            // Hiện Alpha Cutoff khi ở Alpha Cutout hoặc khi Transparent có bật Alpha Clip
            bool showCutoff = (activeSurface == 1) || (activeSurface == 2 && materialEditor.target is Material m && (transparentAlphaClipChanged ? nextTransparentAlphaClip : m.IsKeywordEnabled("_ALPHATEST_ON")));
            if (showCutoff && cutoffProp != null)
            {
                materialEditor.ShaderProperty(cutoffProp, "Alpha Cutoff");
            }

            // Chỉ hiện Sprite Light Wrap khi đang bật Receive Lighting
            if (receiveLightingProp != null && receiveLightingProp.floatValue > 0.5f && minLightWrapProp != null)
            {
                materialEditor.ShaderProperty(minLightWrapProp, "Sprite Light Wrap");
            }

            EditorGUILayout.Space(6);
            EditorGUILayout.LabelField("Phát Sáng HDR / Bloom (Emission)", EditorStyles.boldLabel);
            if (emissionEnabledProp != null)
            {
                DrawFloatToggle(emissionEnabledProp, "Enable HDR Bloom Emission");
                if (emissionEnabledProp.floatValue > 0.5f)
                {
                    if (emissionColorProp != null) materialEditor.ShaderProperty(emissionColorProp, "Emission Color");
                    if (emissionStrengthProp != null) materialEditor.ShaderProperty(emissionStrengthProp, "Emission Strength");
                }
            }

            EditorGUILayout.Space(6);
            EditorGUILayout.LabelField("Lưới Đất Tùy chọn (Grid)", EditorStyles.boldLabel);
            if (gridEnabledProp != null)
            {
                materialEditor.ShaderProperty(gridEnabledProp, "Enable Subtle Grid");
                if (gridEnabledProp.floatValue > 0.5f)
                {
                    if (gridColorProp != null) materialEditor.ShaderProperty(gridColorProp, "Grid Color");
                    if (gridScaleProp != null) materialEditor.ShaderProperty(gridScaleProp, "Grid Scale");
                    if (gridWidthProp != null) materialEditor.ShaderProperty(gridWidthProp, "Grid Line Width");
                }
            }

            // Bước 3: Đồng bộ Blend, ZWrite, RenderQueue, Keywords và Pass khi người dùng thay đổi
            if (EditorGUI.EndChangeCheck())
            {
                foreach (Object target in materialEditor.targets)
                {
                    if (target is Material mat)
                    {
                        if (surfaceChanged && activeSurface == 2)
                        {
                            // Khi mới chuyển sang Transparent, đặt mặc định ZWrite Off & tắt Alpha Clip
                            mat.SetFloat("_ZWrite", 0f);
                            mat.DisableKeyword("_ALPHATEST_ON");
                        }
                        else if (transparentAlphaClipChanged && activeSurface == 2)
                        {
                            if (nextTransparentAlphaClip)
                            {
                                mat.EnableKeyword("_ALPHATEST_ON");
                                if (mat.GetFloat("_Cutoff") >= 0.49f)
                                {
                                    mat.SetFloat("_Cutoff", 0.01f);
                                }
                            }
                            else
                            {
                                mat.DisableKeyword("_ALPHATEST_ON");
                            }
                        }

                        ApplyModeSettings(mat);
                    }
                }
            }
        }

        private static void DrawFloatToggle(MaterialProperty prop, string label)
        {
            if (prop == null)
            {
                return;
            }

            bool current = prop.floatValue > 0.5f;
            bool next = EditorGUILayout.Toggle(label, current);
            if (next != current)
            {
                prop.floatValue = next ? 1f : 0f;
            }
        }

        public static void ApplyModeSettings(Material mat)
        {
            if (mat == null)
            {
                return;
            }

            // Bước 1: Đồng bộ thông số Render State theo Surface Mode (0 = Opaque, 1 = Cutout, 2 = Transparent)
            int surfaceMode = Mathf.Clamp(Mathf.RoundToInt(mat.GetFloat("_SurfaceMode")), 0, 2);
            switch (surfaceMode)
            {
                case 0: // Opaque
                    mat.SetFloat("_SrcBlend", (float)BlendMode.One);
                    mat.SetFloat("_DstBlend", (float)BlendMode.Zero);
                    mat.SetFloat("_ZWrite", 1f);
                    mat.DisableKeyword("_ALPHATEST_ON");
                    mat.SetOverrideTag("RenderType", "Opaque");
                    mat.renderQueue = (int)RenderQueue.Geometry;
                    mat.SetShaderPassEnabled("DepthOnly", true);
                    break;

                case 1: // Alpha Cutout
                    mat.SetFloat("_SrcBlend", (float)BlendMode.One);
                    mat.SetFloat("_DstBlend", (float)BlendMode.Zero);
                    mat.SetFloat("_ZWrite", 1f);
                    mat.EnableKeyword("_ALPHATEST_ON");
                    mat.SetOverrideTag("RenderType", "TransparentCutout");
                    mat.renderQueue = (int)RenderQueue.AlphaTest;
                    mat.SetShaderPassEnabled("DepthOnly", true);
                    break;

                case 2: // Transparent (giữ nguyên _ZWrite và _ALPHATEST_ON theo lựa chọn trên Inspector)
                    bool zWriteOn = mat.GetFloat("_ZWrite") > 0.5f;
                    mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                    mat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                    mat.SetOverrideTag("RenderType", "Transparent");
                    mat.renderQueue = (int)RenderQueue.Transparent;
                    mat.SetShaderPassEnabled("DepthOnly", zWriteOn);
                    break;
            }

            // Bước 2: Đồng bộ 3 tùy chọn độc lập: Nhận ánh sáng, Nhận bóng, Tạo bóng
            bool receiveLighting = !mat.HasProperty("_ReceiveLighting") || mat.GetFloat("_ReceiveLighting") > 0.5f;
            if (receiveLighting)
            {
                mat.DisableKeyword("_UNLIT_ON");
            }
            else
            {
                mat.EnableKeyword("_UNLIT_ON");
            }

            bool receiveShadows = !mat.HasProperty("_ReceiveShadows") || mat.GetFloat("_ReceiveShadows") > 0.5f;
            if (receiveShadows)
            {
                mat.DisableKeyword("_RECEIVE_SHADOWS_OFF");
            }
            else
            {
                mat.EnableKeyword("_RECEIVE_SHADOWS_OFF");
            }

            bool castShadows = !mat.HasProperty("_CastShadows") || mat.GetFloat("_CastShadows") > 0.5f;
            mat.SetShaderPassEnabled("ShadowCaster", castShadows);

            // Bước 3: Đồng bộ từ khóa lưới mờ trên mặt đất
            if (mat.GetFloat("_GridEnabled") > 0.5f)
            {
                mat.EnableKeyword("_GRID_ON");
            }
            else
            {
                mat.DisableKeyword("_GRID_ON");
            }

            // Bước 4: Đồng bộ từ khóa phát sáng HDR / Bloom
            if (mat.HasProperty("_EmissionEnabled") && mat.GetFloat("_EmissionEnabled") > 0.5f)
            {
                mat.EnableKeyword("_EMISSION_ON");
            }
            else
            {
                mat.DisableKeyword("_EMISSION_ON");
            }

            EditorUtility.SetDirty(mat);
        }
    }
}
