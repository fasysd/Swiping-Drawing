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
    HLSL --> ShGround["CurvedGroundLit"]
    HLSL --> ShSprite["CurvedSprite25DLit"]
    HLSL --> ShUnlit["CurvedUnlitTransparent"]
    Ctrl -- "CurrentState (WorldCurveState)" --> Math["WorldCurveMath<br/>(ApplyCurve, RotateNormal, TryRaycastSurface)"]
    Math --> Follower["WorldCurveVisualFollower"]
    Math --> Pointer["XZPlanePointerUtility"]
    Pointer --> Gameplay["ManualSlashController & DrawingController"]
```

| File | Vai trò |
| :--- | :--- |
| [WorldCurveTypes.cs](file:///f:/Leaning/Project/Swiping/Assets/_Project/Scripts/WorldCurve/WorldCurveTypes.cs) | Enum `WorldCurveAxisMode`, `WorldCurveFocusMode`, `WorldCurveAxisAlignment`; struct `WorldCurveAxisSettings`. |
| [WorldCurveProfileSO.cs](file:///f:/Leaning/Project/Swiping/Assets/_Project/Scripts/WorldCurve/WorldCurveProfileSO.cs) | `ScriptableObject` preset 2 trục (`Create > Swiping > World Curve > Curve Profile`). |
| [WorldCurveMath.cs](file:///f:/Leaning/Project/Swiping/Assets/_Project/Scripts/WorldCurve/WorldCurveMath.cs) | `WorldCurveState` + toán CPU khớp 1-1 với HLSL. |
| [WorldCurveController.cs](file:///f:/Leaning/Project/Swiping/Assets/_Project/Scripts/Core/WorldCurveController.cs) | Component trên Camera, đẩy dữ liệu GPU, giữ `CurrentState`. |
| [WorldCurveVisualFollower.cs](file:///f:/Leaning/Project/Swiping/Assets/_Project/Scripts/Core/WorldCurveVisualFollower.cs) | Đồng bộ vị trí `WorldCanvas` (thanh máu). |
| [XZPlanePointerUtility.cs](file:///f:/Leaning/Project/Swiping/Assets/_Project/Scripts/Core/XZPlanePointerUtility.cs) | Chuột → điểm mặt đất `XZ`. |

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

### 3.6. Shader URP (`Assets/_Project/Shaders/`)
| File | Vật liệu | Chức năng |
| :--- | :--- | :--- |
| [WorldCurve.hlsl](file:///f:/Leaning/Project/Swiping/Assets/_Project/Shaders/WorldCurve.hlsl) | Include chung | `ApplyWorldCurveWS(positionWS, out forwardAngle, out lateralAngle)`, `RotateWorldNormalWS(...)`. |
| [CurvedGroundLit.shader](file:///f:/Leaning/Project/Swiping/Assets/_Project/Shaders/CurvedGroundLit.shader) | `M_Ground25D` | `UniversalForward` + `DepthOnly`, nhận bóng, kẻ lưới theo tọa độ phẳng. |
| [CurvedSprite25DLit.shader](file:///f:/Leaning/Project/Swiping/Assets/_Project/Shaders/CurvedSprite25DLit.shader) | `M_Sprite25D_Lit` | `UniversalForward` + `ShadowCaster` + `DepthOnly`, Alpha Clip, `Cull Off`. |
| [CurvedUnlitTransparent.shader](file:///f:/Leaning/Project/Swiping/Assets/_Project/Shaders/CurvedUnlitTransparent.shader) | `M_SkillAoeSprite`, `M_DrawInkTrail`, `M_SlashTrail` | Trong suốt, uốn AoE / `LineRenderer` / `TrailRenderer`. |

---

## 4. Hướng dẫn Cấu hình & Checklist

### 4.1. Preset có sẵn
Trong `Assets/_Project/ScriptableObjects/WorldCurve/`:
- `WorldCurve_OneSidedHorizon.asset`: Forward `PositiveOnly` (`R=60`, `StartOffset=5`), Lateral tắt — **đang gán cho Main Camera trong `GameplayScene`**.
- `WorldCurve_SymmetricCylinder.asset`: Forward `Symmetric` (`R=45`).
- `WorldCurve_DualAxisDome.asset`: Forward `PositiveOnly` (`R=60`, `StartOffset=5`) + Lateral `Symmetric` (`R=75`).

Đổi kiểu cong: kéo preset vào `_profile` (hoặc gọi `SetProfile` lúc runtime). Tạo preset mới bằng menu `Create > Swiping > World Curve > Curve Profile`.

### 4.2. Camera
- Góc nhìn chuẩn: `Rotation = (25°, 0°, 0°)`, `FollowOffset = (0, 6, -15)`, `FOV = 50`; tránh nhìn quá dốc (~90°) vì không thấy chân trời.
- Trên `Main Camera`: gắn `WorldCurveController` (đang bật), gán `_targetCamera`, `_profile`.
- `_manualCameraOffset` chỉ dùng khi chọn `CameraOffset` hoặc camera không nhìn xuống.

### 4.3. Mặt đất
- Dùng mesh chia lưới mịn như `Mesh_CurvedGround60x60.asset` (`80×80` ô); không dùng `Plane` mặc định.
- Mở rộng `Mesh.bounds` theo `Y` (hiện `(60, 30, 60)`) để tránh bị cull; nếu bật cong trục trái/phải mạnh, kiểm tra thêm bounds theo `X`.
- Material `M_Ground25D`; `BoxCollider` phẳng tại `y = 0`.

### 4.4. Sprite, Quái, Cây, Đạn
Transform/`Rigidbody`/`Collider` giữ như game 2.5D phẳng; Material dùng `M_Sprite25D_Lit`. Mô hình 3D dài cần đủ đốt (edge loops) để uốn mượt.

### 4.5. AoE, vệt chém, vệt vẽ
Dùng Material shader `Swiping/CurvedUnlitTransparent`; lấy mẫu `LineRenderer`/`TrailRenderer` đủ mịn (`_minAnchorDistance = 0.25`).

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
