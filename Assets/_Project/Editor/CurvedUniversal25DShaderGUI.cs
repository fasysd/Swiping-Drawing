using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Swiping.Editor
{
    public class CurvedUniversal25DShaderGUI : ShaderGUI
    {
        private static readonly string[] SurfaceModeLabels =
        {
            "Opaque (Đục)",
            "Alpha Cutout (Sprite 2.5D / Tilemap)",
            "Transparent (AoE / Trail / Mờ)"
        };

        private static readonly string[] LightingModeLabels =
        {
            "Lit (Nhận ánh sáng & bóng)",
            "Unlit (Không nhận ánh sáng)"
        };

        public override void OnGUI(MaterialEditor materialEditor, MaterialProperty[] properties)
        {
            // Bước 1: Tìm các property cần thiết trên Material
            MaterialProperty surfaceModeProp = FindProperty("_SurfaceMode", properties, false);
            MaterialProperty lightingModeProp = FindProperty("_LightingMode", properties, false);
            MaterialProperty cullProp = FindProperty("_Cull", properties, false);
            MaterialProperty mainTexProp = FindProperty("_MainTex", properties, false);
            MaterialProperty colorProp = FindProperty("_Color", properties, false);
            MaterialProperty cutoffProp = FindProperty("_Cutoff", properties, false);
            MaterialProperty minLightWrapProp = FindProperty("_MinLightWrap", properties, false);
            MaterialProperty gridEnabledProp = FindProperty("_GridEnabled", properties, false);
            MaterialProperty gridColorProp = FindProperty("_GridColor", properties, false);
            MaterialProperty gridScaleProp = FindProperty("_GridScale", properties, false);
            MaterialProperty gridWidthProp = FindProperty("_GridLineWidth", properties, false);

            EditorGUI.BeginChangeCheck();

            // Bước 2: Hiển thị các tùy chọn chế độ hiển thị chính (Surface Mode, Lighting Mode, Cull)
            EditorGUILayout.LabelField("Chế độ Hiển thị (2.5D Curved)", EditorStyles.boldLabel);
            if (surfaceModeProp != null)
            {
                int currentSurface = Mathf.Clamp(Mathf.RoundToInt(surfaceModeProp.floatValue), 0, 2);
                int nextSurface = EditorGUILayout.Popup("Surface Type", currentSurface, SurfaceModeLabels);
                if (nextSurface != currentSurface)
                {
                    surfaceModeProp.floatValue = nextSurface;
                }
            }

            if (lightingModeProp != null)
            {
                int currentLighting = Mathf.Clamp(Mathf.RoundToInt(lightingModeProp.floatValue), 0, 1);
                int nextLighting = EditorGUILayout.Popup("Lighting", currentLighting, LightingModeLabels);
                if (nextLighting != currentLighting)
                {
                    lightingModeProp.floatValue = nextLighting;
                }
            }

            if (cullProp != null)
            {
                materialEditor.ShaderProperty(cullProp, "Cull Mode");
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

            // Chỉ hiện Alpha Cutoff khi đang ở chế độ Alpha Cutout
            if (surfaceModeProp != null && Mathf.RoundToInt(surfaceModeProp.floatValue) == 1 && cutoffProp != null)
            {
                materialEditor.ShaderProperty(cutoffProp, "Alpha Cutoff");
            }

            // Chỉ hiện Sprite Light Wrap khi đang bật Lit
            if (lightingModeProp != null && Mathf.RoundToInt(lightingModeProp.floatValue) == 0 && minLightWrapProp != null)
            {
                materialEditor.ShaderProperty(minLightWrapProp, "Sprite Light Wrap");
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

            // Bước 3: Đồng bộ Blend, ZWrite, RenderQueue, Keywords và ShadowCaster khi người dùng thay đổi
            if (EditorGUI.EndChangeCheck())
            {
                foreach (Object target in materialEditor.targets)
                {
                    if (target is Material mat)
                    {
                        ApplyModeSettings(mat);
                    }
                }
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
                    mat.SetShaderPassEnabled("ShadowCaster", true);
                    mat.SetShaderPassEnabled("DepthOnly", true);
                    break;

                case 1: // Alpha Cutout
                    mat.SetFloat("_SrcBlend", (float)BlendMode.One);
                    mat.SetFloat("_DstBlend", (float)BlendMode.Zero);
                    mat.SetFloat("_ZWrite", 1f);
                    mat.EnableKeyword("_ALPHATEST_ON");
                    mat.SetOverrideTag("RenderType", "TransparentCutout");
                    mat.renderQueue = (int)RenderQueue.AlphaTest;
                    mat.SetShaderPassEnabled("ShadowCaster", true);
                    mat.SetShaderPassEnabled("DepthOnly", true);
                    break;

                case 2: // Transparent
                    mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                    mat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                    mat.SetFloat("_ZWrite", 0f);
                    mat.DisableKeyword("_ALPHATEST_ON");
                    mat.SetOverrideTag("RenderType", "Transparent");
                    mat.renderQueue = (int)RenderQueue.Transparent;
                    mat.SetShaderPassEnabled("ShadowCaster", false);
                    mat.SetShaderPassEnabled("DepthOnly", false);
                    break;
            }

            // Bước 2: Đồng bộ từ khóa Lit / Unlit
            int lightingMode = Mathf.Clamp(Mathf.RoundToInt(mat.GetFloat("_LightingMode")), 0, 1);
            if (lightingMode == 1)
            {
                mat.EnableKeyword("_UNLIT_ON");
            }
            else
            {
                mat.DisableKeyword("_UNLIT_ON");
            }

            // Bước 3: Đồng bộ từ khóa lưới mờ trên mặt đất
            if (mat.GetFloat("_GridEnabled") > 0.5f)
            {
                mat.EnableKeyword("_GRID_ON");
            }
            else
            {
                mat.DisableKeyword("_GRID_ON");
            }

            EditorUtility.SetDirty(mat);
        }
    }
}
