# Tài liệu Kỹ thuật & Hướng dẫn Sử dụng — Hệ thống Thế giới Cong (World Curve System)

> **Tham chiếu:** [TDD_Gameplay_Scene.md](file:///f:/Leaning/Project/Swiping/docs/TDD_Gameplay_Scene.md) · [AGENTS.md](file:///f:/Leaning/Project/Swiping/AGENTS.md)  
> **Engine:** Unity 6.6 (URP 3D — 2.5D Top-Down trên mặt phẳng `XZ`)  
> **Mục đích:** Mô tả nguyên lý, kiến trúc dạng module (package), workflow từng class/shader và checklist cấu hình hiệu ứng **thế giới cong** (1 phía, đối xứng, 2 trục) mà vẫn giữ nguyên 100% tọa độ World Space và vật lý 3D phẳng.

---

## 1. Tổng quan & Nguyên lý Toán học

### 1.1. Tách biệt Hiển thị và World Space
- **World Space & vật lý 3D giữ nguyên phẳng:** Mọi `Transform`, `Rigidbody`, `Collider` đều hoạt động trên mặt phẳng `XZ` (`y = 0`).
- **Biến dạng chỉ ở tầng hiển thị (Vertex Shader) và chiếu ngược cho chuột.** Tâm cong lăn theo điểm Camera đang nhìn.

### 1.2. Hệ trục cục bộ theo Camera
Hệ thống **không khóa cứng trục `X`/`Z`**. Mỗi frame `WorldCurveController` tính:
- `ForwardXZ`: hướng `camera.forward` chiếu xuống `XZ` (fallback `camera.up` nếu nhìn thẳng xuống, hoặc `CustomYaw`).
- `RightXZ = (Forward.y, -Forward.x)`.
- `OriginXZ`: tâm cong trên mặt phẳng `y = 0`.

Tọa độ cục bộ của một đỉnh: $u = (P_{xz}-O)\cdot F$ (tiến/lùi), $v = (P_{xz}-O)\cdot R$ (trái/phải).

### 1.3. Công thức uốn một trục
Mỗi trục có `Mode`, bán kính $R$, `StartOffset` $s$, góc tối đa $\theta_{max}$. Với tọa độ $c$ (là $u$ hoặc $v$) và độ cao $y$, đặt $d = c - s$:

- Vùng được uốn theo `Mode`: `Symmetric` (mọi $d$), `PositiveOnly` ($d>0$), `NegativeOnly` ($d<0$), `Disabled` (không uốn). Vùng còn lại giữ phẳng.
- Trong vùng uốn:
  $$\theta = \text{clamp}\left(\frac{d}{R},\,-\theta_{max},\,\theta_{max}\right),\quad r = R + y$$
  $$c' = s + r\sin\theta,\qquad y' = r\cos\theta - R$$

### 1.4. Hai trục kết hợp
Trục **Forward** (trước/sau, tạo đường chân trời) áp dụng trước, kết quả độ cao $y_1$ được đưa tiếp vào trục **Lateral** (trái/phải) để ra $(v', y_2)$. Khi cả hai bật cho dạng **vòm**. Sau đó đổi về World: $P' = O + F\,u' + R\,v'$, độ cao $y_2$.

### 1.5. Xoay pháp tuyến
Pháp tuyến được chiếu lên $(F, R, Y)$ rồi xoay lần lượt theo góc cong trục Forward và trục Lateral, nên vật dựng đứng luôn vuông góc tiếp tuyến mặt cong, ánh sáng và bóng đổ chính xác.

### 1.6. Các kiểu cong hỗ trợ
| Kiểu | Forward | Lateral | Preset |
| :--- | :--- | :--- | :--- |
| Cong 1 phía (chân trời trước mặt) | `PositiveOnly` | `Disabled` | `WorldCurve_OneSidedHorizon` |
| Cong đối xứng trụ (kiểu cũ) | `Symmetric` | `Disabled` | `WorldCurve_SymmetricCylinder` |
| Vòm 2 trục | `PositiveOnly` | `Symmetric` | `WorldCurve_DualAxisDome` |

---

## 2. Kiến trúc Tổng thể

```mermaid
flowchart TB
    Cam["Main Camera"] --> Ctrl["WorldCurveController<br/>(Profile/Inline + hệ trục camera + tâm cong)"]
    Prof["WorldCurveProfileSO<br/>(ForwardAxis, LateralAxis)"] --> Ctrl
    Ctrl -- "Shader.SetGlobal*<br/>(_WorldCurveEnabled, Basis0/1, ForwardParams, LateralParams)" --> HLSL["WorldCurve.hlsl"]
    HLSL --> ShUniversal["CurvedUniversal25D.shader<br/>(Opaque / Cutout / Transparent · Lit / Unlit)"]
    GUI["CurvedUniversal25DShaderGUI<br/>(Custom Material Inspector)"] -.-> ShUniversal
    Ctrl -- "CurrentState (WorldCurveState)" --> Math["WorldCurveMath<br/>(ApplyCurve, RotateNormal, TryRaycastSurface)"]
    Math --> Follower["WorldCurveVisualFollower"]
    Math --> Pointer["XZPlanePointerUtility"]
    Pointer --> Gameplay["ManualSlashController & DrawingController"]
```

> **Package Folder:** `Assets/_Project/WorldCurve/` · **Namespace:** `Swiping.WorldCurve` (Runtime) & `Swiping.WorldCurve.Editor` (Shader GUI)

| File | Vai trò |
| :--- | :--- |
| [WorldCurveTypes.cs](file:///f:/Leaning/Project/Swiping/Assets/_Project/WorldCurve/Scripts/WorldCurveTypes.cs) | Enum `WorldCurveAxisMode`, `WorldCurveFocusMode`, `WorldCurveAxisAlignment`; struct `WorldCurveAxisSettings`. |
| [WorldCurveProfileSO.cs](file:///f:/Leaning/Project/Swiping/Assets/_Project/WorldCurve/Scripts/WorldCurveProfileSO.cs) | `ScriptableObject` preset 2 trục (`Create > Swiping > World Curve > Curve Profile`). |
| [WorldCurveMath.cs](file:///f:/Leaning/Project/Swiping/Assets/_Project/WorldCurve/Scripts/WorldCurveMath.cs) | `WorldCurveState` + toán CPU khớp 1-1 với HLSL. |
| [WorldCurveController.cs](file:///f:/Leaning/Project/Swiping/Assets/_Project/WorldCurve/Scripts/WorldCurveController.cs) | Component trên Camera, đẩy dữ liệu GPU, giữ `CurrentState`. |
| [WorldCurveVisualFollower.cs](file:///f:/Leaning/Project/Swiping/Assets/_Project/WorldCurve/Scripts/WorldCurveVisualFollower.cs) | Đồng bộ vị trí `WorldCanvas` (thanh máu). |
| [XZPlanePointerUtility.cs](file:///f:/Leaning/Project/Swiping/Assets/_Project/WorldCurve/Scripts/XZPlanePointerUtility.cs) | Chuột → điểm mặt đất `XZ`. |

---

## 3. Chi tiết từng Class / Shader

### 3.1. `WorldCurveAxisSettings` & `WorldCurveProfileSO`
`WorldCurveAxisSettings` (struct serializable):
| Trường | Ý nghĩa |
| :--- | :--- |
| `Mode` | `Disabled` / `Symmetric` / `PositiveOnly` / `NegativeOnly`. |
| `Radius` | Bán kính $R$ (tối thiểu `5`); nhỏ → cong gắt. |
| `StartOffset` | Dời điểm bắt đầu cong so với tâm theo trục này. |
| `MaxAngleDegrees` | Góc cong tối đa mỗi phía (`5–89`, mặc định `88.8`). |

`WorldCurveProfileSO` chứa `ForwardAxis` và `LateralAxis`, có `Configure`, `SetForwardAxis`, `SetLateralAxis`; `OnValidate` tự chuẩn hóa giá trị.

### 3.2. `WorldCurveMath` / `WorldCurveState`
- `WorldCurveState`: snapshot bất biến (`IsEnabled`, `OriginXZ`, `ForwardXZ`, `RightXZ`, `ForwardAxis`, `LateralAxis`, `HasAnyActiveAxis`).
- `ComputeCameraHorizontalBasis(...)`: tính `ForwardXZ`/`RightXZ` từ Camera.
- `ApplyCurve(...)` và `RotateNormal(...)`: uốn đỉnh / xoay pháp tuyến (giống HLSL).
- `TryRaycastSurface(Ray, state, planeHeightY, out worldPointXZ)`:
  - Không có trục nào bật → giao mặt phẳng phẳng.
  - **Một trục:** nghiệm đóng (giao nửa phẳng + phương trình bậc 2 với mặt trụ, lọc theo `Mode`/góc tối đa).
  - **Hai trục:** dò theo tia (96 bước) + chia đôi (24 lần), kiểm chứng lại bằng `ApplyCurve`.
  - Trả `false` khi tia trỏ lên bầu trời.

### 3.3. `WorldCurveController`
Gắn trên `Main Camera` (`[ExecuteAlways]`).

| Tham số | Mặc định | Ý nghĩa |
| :--- | :---: | :--- |
| `_targetCamera` | — | Camera áp dụng cong. Bắt buộc gán. |
| `_useProfile` / `_profile` | `true` / — | Dùng `WorldCurveProfileSO`; nếu bật mà thiếu profile thì Play Mode báo lỗi và tắt component. |
| `_inlineForwardAxis` / `_inlineLateralAxis` | 1 phía / tắt | Cấu hình trực tiếp khi tắt `_useProfile`. |
| `_curveEnabled` | `true` | Bật/tắt toàn bộ hiệu ứng. |
| `_axisAlignment` / `_customYawDegrees` | `CameraAligned` / `0` | Trục bám Camera hoặc khóa theo góc Yaw. |
| `_focusMode` | `CameraRayGroundIntersection` | Cách chọn tâm: giao tia camera với `y=0`, lệch theo camera (`CameraOffset`), hoặc điểm cố định (`WorldPoint`). |
| `_manualCameraOffset` | `(0, 15)` | (Right, Forward) lệch so với camera cho `CameraOffset` và fallback. |
| `_fixedWorldOriginXZ` | `(0,0)` | Tâm cho `WorldPoint`. |
| `_originFocusBias` | `(0,0)` | Tinh chỉnh tâm theo (Right, Forward). |
| `_applyInSceneView` | `false` | Xem cong trong Scene View. |
| `_drawGizmos` | `true` | Vẽ Gizmo tâm, hai trục và đường cong mẫu khi chọn object. |

**API tĩnh:** `CurrentState`, `IsActiveCurve`, sự kiện `OnCurveStateChanged`.  
**API runtime:** `SetProfile`, `SetCurveEnabled`, `SetInlineAxes`, `SetFocusMode`, `SetAxisAlignment`.

**Shader globals:** `_WorldCurveEnabled`, `_WorldCurveBasis0` (Origin.xy, Forward.zw), `_WorldCurveBasis1` (Right.xy), `_WorldCurveForwardParams`, `_WorldCurveLateralParams` (x=Mode, y=Radius, z=StartOffset, w=MaxAngleRad).

**Workflow:** `Awake` kiểm tra tham chiếu → `OnEnable` đăng ký `beginCameraRendering`/`endCameraRendering` → `LateUpdate`/`OnValidate` gọi `SyncActiveCurveState` (lấy 2 trục, tính basis, tính origin, tạo `WorldCurveState`, đẩy globals) → khi render chỉ bật cong cho `_targetCamera` (hoặc Scene View nếu cho phép), sau render khôi phục.

### 3.4. `WorldCurveVisualFollower`
- Gắn trên **GameObject con** (ví dụ `WorldCanvas`) — vì Canvas dùng shader UI không qua Vertex Shader cong. Gắn lên root sẽ báo lỗi và tự tắt khi Play.
- Mỗi `LateUpdate` và trước khi Game Camera render: tính vị trí phẳng từ `parent.TransformPoint(baseLocalPosition)` rồi gọi `WorldCurveMath.ApplyCurve`; nếu không cong thì khôi phục vị trí gốc.
- `_alignRotationWithSurface` (mặc định `false`): nghiêng theo pháp tuyến mặt cong (dành cho vật 3D không dùng shader cong); tắt để thanh máu giữ hướng gốc.
- **Không** gắn lên `VisualSprite25D` (đã uốn bằng shader, tránh uốn 2 lần).

### 3.5. `XZPlanePointerUtility`
- `TryGetWorldPointOnXZ(cam, screenPos, out point)` (`planeHeightY = 0`) và overload có `planeHeightY`.
- Tạo `Ray` rồi gọi `WorldCurveMath.TryRaycastSurface(ray, WorldCurveController.CurrentState, planeHeightY, ...)`. Luôn kiểm tra giá trị trả về `bool`.

### 3.6. Đặc tả Hệ thống Shader URP (`Assets/_Project/WorldCurve/Shaders/` & `Editor/`)

Hệ thống hiển thị cong chỉ dùng **1 file thư viện HLSL**, **1 Shader URP hợp nhất** và **1 Custom Material Inspector** để phục vụ đồng thời `SpriteRenderer`, `TilemapRenderer`, `LineRenderer`, `TrailRenderer` và `MeshRenderer` 3D.

#### A. Thư viện [WorldCurve.hlsl](file:///f:/Leaning/Project/Swiping/Assets/_Project/WorldCurve/Shaders/WorldCurve.hlsl)

**1. Giao diện biến toàn cục (Global Shader Properties do `WorldCurveController` đẩy mỗi frame):**

| Biến HLSL | Kiểu | Ý nghĩa từng kênh `(x, y, z, w)` |
| :--- | :---: | :--- |
| `_WorldCurveEnabled` | `float` | `1.0` = bật uốn cong, `0.0` = giữ phẳng (ví dụ Scene View khi `_applyInSceneView = false`). |
| `_WorldCurveBasis0` | `float4` | `xy` = `OriginXZ` (tâm cong), `zw` = `ForwardXZ` (vector đơn vị hướng tiến của hệ trục). |
| `_WorldCurveBasis1` | `float4` | `xy` = `RightXZ` (vector đơn vị hướng phải vuông góc `ForwardXZ`), `zw` = dự phòng (`0`). |
| `_WorldCurveForwardParams` | `float4` | `x` = `Mode` (`0`: Disabled, `1`: Symmetric, `2`: PositiveOnly, `3`: NegativeOnly), `y` = `Radius`, `z` = `StartOffset`, `w` = `MaxAngleRad`. |
| `_WorldCurveLateralParams` | `float4` | Cấu trúc giống `_WorldCurveForwardParams` nhưng áp dụng cho trục trái/phải (`RightXZ`). |

**2. Nguyên lý & Workflow của 3 hàm chính:**
1. **`EvaluateAxisBend(coord, height, axisParams, out outCoord, out outHeight, out angleRad)`:**
   - Tính khoảng cách tương đối từ điểm bắt đầu uốn: `shifted = coord - startOffset`.
   - Kiểm tra `mode`: chỉ uốn khi `mode == 1` (2 phía), `mode == 2 && shifted > 0` (chỉ phía dương), hoặc `mode == 3 && shifted < 0` (chỉ phía âm). Nếu ngoài vùng uốn → giữ nguyên `(coord, height)` và trả `angleRad = 0`.
   - Trong vùng uốn: kẹp góc $\theta = \text{clamp}(\text{shifted} / R,\; -\theta_{\max},\; +\theta_{\max})$, tính bán kính hiệu dụng $r_{\text{eff}} = \max(0.01,\; R + \text{height})$, sau đó ánh xạ lên cung tròn:
     - `outCoord = startOffset + r_eff * sin(theta)`
     - `outHeight = r_eff * cos(theta) - R`
2. **`ApplyWorldCurveWS(positionWS, out forwardAngleRad, out lateralAngleRad)`:**
   - *Bước 1:* Thoát sớm trả về `positionWS` nếu `_WorldCurveEnabled < 0.5`.
   - *Bước 2:* Chiếu `positionWS.xz - originXZ` lên hệ trục cục bộ `(ForwardXZ, RightXZ)` để thu tọa độ phẳng `(u, v)`.
   - *Bước 3:* Gọi `EvaluateAxisBend` cho trục `u` (Forward) ra `(u1, y1, forwardAngleRad)`, sau đó gọi tiếp cho trục `v` (Lateral) với độ cao `y1` ra `(v2, y2, lateralAngleRad)`.
   - *Bước 4:* Dựng lại tọa độ World Space đã uốn: `curvedXZ = originXZ + forwardXZ * u1 + rightXZ * v2`, trả về `(curvedXZ.x, y2, curvedXZ.y)`.
3. **`RotateWorldNormalWS(normalWS, forwardAngleRad, lateralAngleRad)`:**
   - Chiếu `normalWS.xz` lên `(ForwardXZ, RightXZ)` thành `(nu, nv, ny)`.
   - Xoay `(nu, ny)` theo `forwardAngleRad` rồi xoay tiếp `(nv, ny)` theo `lateralAngleRad` (khớp ma trận Jacobian của phép uốn trụ) → chuẩn hóa và trả về pháp tuyến World Space mới. Nhờ vậy ánh sáng và bóng đổ trên vật dựng đứng lẫn mặt đất cong luôn đồng nhất.

---

#### B. Shader Hợp nhất [CurvedUniversal25D.shader](file:///f:/Leaning/Project/Swiping/Assets/_Project/WorldCurve/Shaders/CurvedUniversal25D.shader) (`Swiping/CurvedUniversal25D`)

**1. Kiến trúc 3 Pass URP & Luồng xử lý GPU:**

```mermaid
flowchart TD
    In["Vertex Input<br/>(positionOS, normalOS, uv, color)"] --> ToWS["TransformObjectToWorld<br/>& TransformObjectToWorldNormal"]
    ToWS --> Curve["WorldCurve.hlsl:<br/>ApplyWorldCurveWS & RotateWorldNormalWS"]

    Curve --> P1["Pass 1: UniversalForward<br/>(Blend [_SrcBlend] [_DstBlend], ZWrite [_ZWrite])"]
    Curve --> P2["Pass 2: ShadowCaster<br/>(ApplyShadowBias + kẹp UNITY_REVERSED_Z)"]
    Curve --> P3["Pass 3: DepthOnly<br/>(Ghi Z-Buffer theo hình dạng đã cong)"]

    P1 --> Tex["Sample [PerRendererData] _MainTex (TRANSFORM_TEX)<br/>× IN.color × _Color"]
    Tex --> Clip{"_ALPHATEST_ON?"}
    Clip -- "Bật" --> DoClip["clip(tex.a - _Cutoff)"]
    Clip -- "Tắt" --> Grid{"_GRID_ON?"}
    DoClip --> Grid
    Grid -- "Bật" --> DrawGrid["Kẻ lưới mờ chống răng cưa fwidth<br/>theo tọa độ phẳng flatXZ"]
    Grid -- "Tắt" --> Light{"_UNLIT_ON?"}
    DrawGrid --> Light
    Light -- "Bật (Unlit)" --> OutUnlit["MixFog -> xuất (albedo, tex.a)"]
    Light -- "Tắt (Lit)" --> OutLit["GetMainLight(shadowCoord) + SampleSH<br/>+ VFACE (2 mặt) + _MinLightWrap + MixFog"]
```

**2. Giải thích chức năng của từng Pass & Kỹ thuật:**
- **Hỗ trợ đa loại Renderer (`[PerRendererData] _MainTex` + `TRANSFORM_TEX`):**
  - `SpriteRenderer` và `TilemapRenderer` tự truyền texture atlas vào `_MainTex` theo từng đối tượng và truyền màu tint vào `IN.color`.
  - `LineRenderer` / `TrailRenderer` truyền gradient màu vào `IN.color`.
  - `MeshRenderer` 3D dùng texture gán trực tiếp trên Material kèm `Tiling/Offset` (`_MainTex_ST`).
- **Pass `UniversalForward`:**
  - *Ánh sáng 2.5D (`Lit`):* Dùng `VFACE` đảo pháp tuyến mặt sau khi bật `Cull Off` (vẽ 2 mặt không bị tối mặt sau), kết hợp `_MinLightWrap` (`ndotl = saturate(abs(dot(N, L)) * (1 - wrap) + wrap)`) giúp sprite 2D dựng đứng không bị tối đen khi quay ngang hướng mặt trời nhưng vẫn nhận đầy đủ bóng đổ URP (`_MAIN_LIGHT_SHADOWS`, `_SHADOWS_SOFT`) và ánh sáng môi trường (`SampleSH`).
  - *Lưới mờ (`_GRID_ON`):* Tính trên `flatXZ` (tọa độ phẳng trước khi uốn) với `fwidth` chống răng cưa, giúp lưới bám cố định vào đất và cuộn theo hình trụ khi Camera di chuyển.
- **Pass `ShadowCaster`:**
  - Áp dụng cùng hàm `ApplyWorldCurveWS` và `RotateWorldNormalWS` trước khi gọi `ApplyShadowBias(..., _LightDirection)` nên bóng đổ khớp chính xác với vị trí cong của nhân vật/cây/quái trên mặt đất cong.
  - Khi bật `_ALPHATEST_ON`, fragment cắt alpha `clip(tex.a - _Cutoff)` để bóng đổ giữ đúng hình dáng sprite PNG thay vì bóng hình chữ nhật.
- **Pass `DepthOnly`:**
  - Ghi độ sâu vào Depth Buffer theo vị trí đã uốn cong giúp Z-Buffer xếp lớp trước/sau chính xác. Tự động tắt khi Material ở chế độ `Transparent`.

**3. Bảng Properties & Local Keywords:**

| Property / Keyword | Kiểu | Tác dụng |
| :--- | :---: | :--- |
| `_MainTex` / `_Color` | `2D` / `Color` | Texture chính (hỗ trợ `[PerRendererData]` & `Tiling/Offset`) và màu tint tổng. |
| `_SurfaceMode` | `Float (0/1/2)` | `0`: Opaque, `1`: Alpha Cutout, `2`: Transparent (điều khiển qua ShaderGUI). |
| `_ReceiveLighting` | `Toggle (0/1)` | Bật/tắt nhận ánh sáng từ `Directional Light` & `SampleSH` (điều khiển `_UNLIT_ON`). |
| `_ReceiveShadows` | `Toggle (0/1)` | Bật/tắt nhận bóng đổ từ đối tượng khác (điều khiển `_RECEIVE_SHADOWS_OFF`, hoạt động cả khi tắt `Receive Lighting`). |
| `_CastShadows` | `Toggle (0/1)` | Bật/tắt pass `ShadowCaster` tạo bóng đổ cho đối tượng (hỗ trợ cắt alpha vùng rỗng ở cả `Cutout` và `Transparent`). |
| `_Cull` | `CullMode` | `Off` (2 mặt — mặc định cho Sprite 2.5D), `Back`, `Front`. |
| `_Cutoff` | `Range(0..1)` | Ngưỡng cắt alpha khi ở chế độ `Alpha Cutout` (mặc định `0.5`). |
| `_MinLightWrap` | `Range(0..1)` | Độ sáng nền tối thiểu của mặt sprite trước khi nhân bóng (mặc định `0.35`). |
| `_GridEnabled` (`_GRID_ON`) | `Toggle` | Bật/tắt lưới kẻ mờ (`_GridColor`, `_GridScale`, `_GridLineWidth`). |
| `_ALPHATEST_ON` / `_UNLIT_ON` | Local Keyword | Bật/tắt nhánh `clip()` và nhánh Unlit tại thời điểm biên dịch biến thể shader (không tốn nhánh động trên GPU). |

---

#### C. Custom Material Inspector [CurvedUniversal25DShaderGUI.cs](file:///f:/Leaning/Project/Swiping/Assets/_Project/WorldCurve/Editor/CurvedUniversal25DShaderGUI.cs) (`Swiping.WorldCurve.Editor.CurvedUniversal25DShaderGUI`)

- **Workflow:** `OnGUI` vẽ giao diện phân nhóm (ẩn/hiện có điều kiện `_Cutoff`, `_MinLightWrap`, nhóm Grid theo chế độ đang chọn). Khi người dùng đổi bất kỳ chế độ nào (`EditorGUI.EndChangeCheck()`), `ApplyModeSettings(Material)` tự động đồng bộ toàn bộ Render State:

| Surface Type | `_SrcBlend` / `_DstBlend` | `_ZWrite` | `_ALPHATEST_ON` | `RenderType` / `RenderQueue` | `ShadowCaster` & `DepthOnly` |
| :--- | :---: | :---: | :---: | :---: | :---: |
| **0 — Opaque** | `One` / `Zero` | `1` (On) | Tắt | `Opaque` / `2000` | `DepthOnly`: Bật (`ShadowCaster` theo `_CastShadows`) |
| **1 — Alpha Cutout** | `One` / `Zero` | `1` (On) | Bật | `TransparentCutout` / `2450` | `DepthOnly`: Bật (`ShadowCaster` theo `_CastShadows`) |
| **2 — Transparent** | `SrcAlpha` / `OneMinusSrcAlpha` | Tùy chọn (`0` mặc định, có thể bật `1`) | Tùy chọn (`Alpha Clip Vùng Rỗng`, mặc định `Cutoff = 0.01`) | `Transparent` / `3000` | `DepthOnly`: theo `ZWrite` (`ShadowCaster` theo `_CastShadows`, tự cắt `alpha <= 0.01`) |

> **Lưu ý khi bật `ZWrite On` ở chế độ `Transparent`:** Dùng cho vật thể 3D bán trong suốt (như mặt nước nhìn xuyên đáy hồ, khối pha lê) để không bị vẽ mặt sau đè lên mặt trước. Nên bật kèm **`Alpha Clip Vùng Rỗng`** (`Cutoff = 0.01`) nếu texture có nền trong suốt `alpha = 0` để tránh pixel rỗng ghi vào Z-Buffer.

**3 Material mẫu tạo sẵn trong `Assets/_Project/WorldCurve/Materials/`:**
- [M_Sprite25D_Lit.mat](file:///f:/Leaning/Project/Swiping/Assets/_Project/WorldCurve/Materials/M_Sprite25D_Lit.mat): `Alpha Cutout` + `Lit` + `Cull Off` (`Cutoff = 0.5`, `Queue = 2450`, `Cast Shadows = On`) — dùng cho `SpriteRenderer` (Player, Quái, Cây, Hoa, Đạn).
- [M_Sprite25D_Lit_Ground.mat](file:///f:/Leaning/Project/Swiping/Assets/_Project/WorldCurve/Materials/M_Sprite25D_Lit_Ground.mat): Material riêng cho mặt đất / `TilemapRenderer` (Ground, Water), tách biệt thiết lập ánh sáng/bóng đổ mặt đất với các sprite dựng đứng.
- [M_Effect25D_Transparent.mat](file:///f:/Leaning/Project/Swiping/Assets/_Project/WorldCurve/Materials/M_Effect25D_Transparent.mat): `Transparent` + `Unlit` + `Cull Off` (`ZWrite = Off`, `Queue = 3000`, `Cast Shadows = Off`) — dùng cho AoE kỹ năng, `LineRenderer`, `TrailRenderer` hoặc vật thể cần mờ bán trong suốt (có thể chuyển sang `Lit` nếu muốn vật thể mờ vẫn nhận sáng).

---

## 4. Hướng dẫn Cấu hình & Checklist

### 4.1. Preset có sẵn
Trong `Assets/_Project/WorldCurve/ScriptableObjects/`:
- `WorldCurve_OneSidedHorizon.asset`: Forward `PositiveOnly` (`R=60`, `StartOffset=5`), Lateral tắt — **đang gán cho Main Camera trong `GameplayScene`**.
- `WorldCurve_SymmetricCylinder.asset`: Forward `Symmetric` (`R=45`).
- `WorldCurve_DualAxisDome.asset`: Forward `PositiveOnly` (`R=60`, `StartOffset=5`) + Lateral `Symmetric` (`R=75`).

Đổi kiểu cong: kéo preset vào `_profile` (hoặc gọi `SetProfile` lúc runtime). Tạo preset mới bằng menu `Create > Swiping > World Curve > Curve Profile`.

### 4.2. Camera
- Góc nhìn chuẩn: `Rotation = (25°, 0°, 0°)`, `FollowOffset = (0, 6, -15)`, `FOV = 50`; tránh nhìn quá dốc (~90°) vì không thấy chân trời.
- Trên `Main Camera`: gắn `WorldCurveController` (đang bật), gán `_targetCamera`, `_profile`.
- `_manualCameraOffset` chỉ dùng khi chọn `CameraOffset` hoặc camera không nhìn xuống.

### 4.3. Mặt đất
- Với `Tilemap` (Ground / Water): dùng `M_Sprite25D_Lit` (`Alpha Cutout + Lit`), đặt `Cast Shadows = Off` và `Receive Shadows = On` trên `TilemapRenderer`.
- Với 3D Mesh nền (nếu có): dùng mesh chia lưới mịn như `Mesh_CurvedGround60x60.asset` (`80×80` ô, mở rộng `Mesh.bounds` theo `Y`), gán Material dùng shader `Swiping/CurvedUniversal25D` chế độ `Opaque + Lit` (có thể bật `Enable Subtle Grid`), giữ `BoxCollider` phẳng tại `y = 0`.

### 4.4. Sprite, Quái, Cây, Đạn
Transform/`Rigidbody`/`Collider` giữ như game 2.5D phẳng; Material dùng `M_Sprite25D_Lit` (`Swiping/CurvedUniversal25D` chế độ `Alpha Cutout + Lit`). Mô hình 3D dài cần đủ đốt (edge loops) để uốn mượt.

### 4.5. AoE, vệt chém, vệt vẽ
Dùng `M_Effect25D_Transparent` (`Swiping/CurvedUniversal25D` chế độ `Transparent + Unlit`); lấy mẫu `LineRenderer`/`TrailRenderer` đủ mịn (`_minAnchorDistance = 0.25`).

### 4.6. Thanh máu World-Space
`WorldCanvas` con của quái gắn `WorldCurveVisualFollower` (không gắn lên root hay `VisualSprite25D`).

### 4.7. Tương tác chuột
Gọi `XZPlanePointerUtility.TryGetWorldPointOnXZ(...)` và bỏ qua khi trả `false` (trỏ lên bầu trời).

### 4.8. Kiểm tra trong Play Mode
1. Di chuyển xa gốc `(0,0)`: tâm cong bám theo điểm camera nhìn.
2. Đổi `_profile` sang `DualAxisDome`: hai mép trái/phải cong xuống.
3. Xoay camera theo trục `Y`: hướng cong xoay theo camera (khi `CameraAligned`).
4. Trỏ chuột lên bầu trời không tạo điểm chém/vẽ.

---

## 5. Xử lý Sự cố

| Hiện tượng | Nguyên nhân | Cách khắc phục |
| :--- | :--- | :--- |
| Không cong / cong đứng yên quanh `(0,0)` | `WorldCurveController` bị tắt hoặc thiếu `_targetCamera` | Bật component và gán `_targetCamera`. |
| Log lỗi "Use Profile nhưng chưa gán `_profile`" | `_useProfile` bật nhưng profile null | Gán preset hoặc tắt `_useProfile`. |
| Mặt đất gãy khúc | Mesh ít đỉnh | Dùng mesh lưới mịn (≥ `60×60`). |
| Thanh máu bay lơ lửng ở xa | `WorldCanvas` thiếu `WorldCurveVisualFollower` | Gắn lên `WorldCanvas`. |
| Log lỗi follower "phải là GameObject con" | Follower gắn lên root | Gỡ khỏi root, gắn lên `WorldCanvas`. |
| Sprite/đường vẽ lệch độ cao so với đất | Material dùng shader mặc định | Đổi sang shader cong tương ứng. |
| Quái ở xa bị ẩn sau chân trời | Bán kính quá nhỏ so với `_maxRadius` spawn | Tăng `Radius` hoặc `StartOffset`. |
| Điểm chọn lệch ở vùng gần chân trời khi bật 2 trục | Tia lướt sát rìa mặt cong | Bình thường: bộ giải trả `false` nếu không kiểm chứng được; giảm độ cong nếu cần. |
