# Technical Design Document (TDD) — Gameplay Scene

> **Tham chiếu:** [GDD_Gameplay_Scene.md](file:///f:/Leaning/Project/Swiping/docs/GDD_Gameplay_Scene.md) · [AGENTS.md](file:///f:/Leaning/Project/Swiping/AGENTS.md)  
> **Engine:** Unity 6.6 (URP 3D — 2.5D Top-Down trên mặt phẳng `XZ`)  
> **Phạm vi:** Kiến trúc kỹ thuật, cấu trúc lớp, luồng dữ liệu, thiết lập scene và kế hoạch triển khai cho **Gameplay Scene**, bao gồm **Enemy Bao Cát (`DummyEnemy`)** tích hợp `[ContextMenu]` để kiểm thử toàn bộ cơ chế nhân vật.

---

## 1. Cấu trúc Thư mục & Thiết lập Nền tảng (Unity 6.6)

### 1.1. Quy hoạch Thư mục `Assets/_Project/`

```text
Assets/_Project/
├── Animations/
│   ├── Player/                 # 8 clip (Idle/Run 4 hướng) + PlayerAnimator.controller
│   └── Enemies/                # EnemyBaseAnimator.controller + thư mục con cho 8 quái (8 clip + AnimatorOverrideController)
├── Editor/                     # CharacterAnimationSetupTool, MonsterAnimationSetupTool, GameplaySceneSetupTool
├── Materials/                  # Material 2.5D Sprite Lit (Alpha Clipping, Cast/Receive Shadows), Ground, Trail
├── Prefabs/
│   ├── Player/                 # Player.prefab, SlashHitbox.prefab
│   ├── Skills/                 # 5 Prefab kỹ năng Vẽ độc lập (InkWard, TriBladeSeal, ThunderstrikeZ, AstralStarfall, InkSingularity)
│   ├── Enemies/                # DummyEnemy.prefab, EnemyProjectile.prefab + 8 Prefab Quái thường
│   └── UI/                     # GameplayCanvas.prefab, BuffCardItem.prefab
├── ScriptableObjects/
│   ├── Player/                 # DefaultPlayerStatsConfig.asset
│   ├── Gestures/               # 5 GestureTemplateSO (Circle, Triangle, ZShape, Star, Ampersand)
│   ├── Skills/                 # 5 DrawSkillDataSO
│   ├── Buffs/                  # 11 StatBuffCardSO + 5 SkillBuffCardSO + 1 RerollUtilityCardSO
│   └── Enemies/                # DummyEnemyBaseStats.asset + 8 EnemyBaseStatsSO cho Quái thường
├── Scripts/
│   ├── Core/                   # MatchState, MatchStateController, CombatFormula, XZPlanePointerUtility
│   ├── Combat/                 # IDamageable, IStatusReceiver, DamagePayload, DamageResult
│   ├── Player/                 # PlayerStatsConfigSO, PlayerStats, PlayerHealthAndShield, PlayerInk, PlayerExperience, PlayerMovement, CharacterAnimatorController
│   ├── Drawing/                # GestureTemplateSO, DollarOneRecognizer, DrawingController, DrawTrailView
│   ├── Skills/                 # DrawSkillDataSO, SkillCastContext, DrawSkillInstanceBase, DrawSkillExecutor + 5 Skill Scripts
│   ├── Buffs/                  # BuffCardCategory, BuffCardSO, StatBuffCardSO, SkillBuffCardSO, RerollUtilityCardSO, BuffDeckController
│   ├── Enemies/                # EnemyBaseStatsSO, DummyEnemy, EnemyController, EnemyMovement, EnemyAttackRangeSensor, EnemyAttackLungeMotion, EnemyAttackBehaviourBase, EnemyMeleeLungeAttack, EnemyRangedShotAttack, EnemyProjectile
│   └── UI/                     # GameplayHudController, BuffSelectionUI, BuffCardItemView, GameOverUI
└── Shaders/                    # (Tùy chọn) Custom Sprite 2.5D Shadow/Outline Shader
```

### 1.2. Checklist Chuyển đổi & Cấu hình Dự án cho 2.5D (`XZ`)

> **Lưu ý hiện trạng:** Dự án hiện đang có `Assets/Settings/Renderer2D.asset` từ template 2D. Trước khi dựng `GameplayScene`, cần thực hiện cấu hình nền sau trong Unity Editor:

1. **URP 3D Renderer (`Assets/Settings/UniversalRP.asset`):**
   - Tạo mới `Universal Renderer Data` (3D) trong `Assets/Settings/` và đặt làm Default Renderer của `UniversalRP.asset`.
   - Bật **Shadows** trên URP Asset và `Directional Light` trong Scene.
   - Tạo Material dùng shader `Universal Render Pipeline/Lit` hoặc `URP/Simple Lit` bật **Alpha Clipping** + `Cast Shadows = On` + `Receive Shadows = On` cho SpriteRenderer 2.5D (cây, đá, nhân vật, quái dựng đứng vuông góc mặt phẳng `XZ`).
2. **Camera 3D (Cinemachine):**
   - Dùng `CinemachineCamera` theo dõi `Player` với góc nghiêng cố định nhìn xuống mặt phẳng `XZ`: `Rotation = (25°, 0°, 0°)`, `CinemachineFollow.FollowOffset = (0, 6, -15)`, `TrackerSettings.PositionDamping = (1, 1, 1)`, `Main Camera FOV = 50`. Depth Buffer (Z-Buffer) tự xử lý che khuất, **không** cần script sort theo trục Y.
3. **Physics 3D Layers & Collision Matrix:**
   - Khai báo các Layer: `Player`, `Enemy`, `PlayerAttack` (Slash & Draw Skill Triggers), `Ground`, `Obstacle`.
   - Bật va chạm `PlayerAttack ↔ Enemy`, `Player ↔ Obstacle`, `Enemy ↔ Obstacle`; tắt các cặp không cần thiết để tối ưu hiệu năng.
4. **Input System (`Assets/Settings/InputSystem_Actions.inputactions`):**
   - Action Map `Gameplay`:
     - `Move` (`Value` / `Vector2`): WASD / Arrow Keys.
     - `PointerPosition` (`Value` / `Vector2`): `<Pointer>/position`.
     - `Slash` (`Button`): `<Mouse>/leftButton`.
     - `ToggleAutoSlash` (`Button` với Interaction `MultiTap(tapCount=2)`): `<Mouse>/leftButton` (Double Click chuột trái bật/tắt chém thường liên tục).
     - `Draw` (`Button`): `<Mouse>/rightButton`.
     - `OpenBuffUI` (`Button`): `<Keyboard>/tab` hoặc `<Keyboard>/e`.
     - `Pause` (`Button`): `<Keyboard>/escape`.

---

## 2. Kiến trúc Tổng thể & Luồng Dữ liệu

Toàn bộ Gameplay Scene được tách thành các module độc lập, giao tiếp thông qua **tham chiếu tường minh (`[SerializeField]`)**, **Interface** và **C# `event`**. Không dùng Singleton ẩn, không dùng `[RequireComponent]`, không dùng `GetComponent` tự sửa lỗi trong code.

```mermaid
flowchart TB
    Input["Unity Input System"] --> Move["PlayerMovement<br/>(Rigidbody XZ)"]
    Input --> Slash["ManualSlashController<br/>-> SlashHitbox (OnTriggerEnter)"]
    Input --> Draw["DrawingController<br/>(Anchor Sampling + Ink)"]

    Draw -- "Pause/Consume Ink" --> Ink["PlayerInk"]
    Draw -- "Anchor Points" --> Recog["DollarOneRecognizer<br/>($1 + >=75% + Closed/Open)"]
    Recog -- "Matched Templates" --> Exec["DrawSkillExecutor<br/>(Check Unlocked + Cooldown)"]
    Exec -- "Spawn + SkillCastContext (cardCount)" --> SkillObj["DrawSkillInstanceBase<br/>(5 Independent Prefabs)"]

    Slash -- "IDamageable.TakeDamage" --> Dummy["DummyEnemy<br/>(Bao cát + ContextMenu)"]
    SkillObj -- "IDamageable / IStatusReceiver" --> Dummy
    Dummy -- "OnDeath -> Grant EXP" --> Exp["PlayerExperience"]
    Dummy -- "[ContextMenu] Attack / Strip Shield" --> Health["PlayerHealthAndShield"]

    Exp -- "OnLevelUp (+1 PendingPick)" --> BuffDeck["BuffDeckController<br/>(75% / 20% / 5% + Reroll)"]
    Exp -- "OnLevelUp" --> Stats["PlayerStats"]
    BuffDeck -- "Apply Stat / Skill / Reroll" --> Stats
    BuffDeck -- "Unlock/Upgrade Skill" --> Exec
    BuffDeck -- "Request Pause/Resume" --> Match["MatchStateController"]
    Health -- "OnPlayerDied" --> Match

    Stats & Health & Ink & Exp & Exec & BuffDeck & Match -- "C# Events" --> UI["HUD / BuffSelectionUI / GameOverUI"]
```

---

## 3. Thiết kế Chi tiết từng Module

### 3.1. Core (`Scripts/Core/`)

#### `MatchState` & `MatchStateController`
- `public enum MatchState { Playing, BuffSelection, Paused, GameOver }`
- **Trách nhiệm:** Giữ trạng thái duy nhất của trận đấu, đồng bộ `Time.timeScale` (`1f` khi `Playing && !_isDrawingPaused`, `0f` khi đang vẽ hoặc ở 3 trạng thái còn lại) thông qua `SetDrawingPaused(bool)` và `IsSimulationPaused`, và phát sự kiện `event Action<MatchState> OnStateChanged`.
- **Quy tắc chuyển trạng thái:** Khi đang ở `GameOver` thì chặn mọi yêu cầu chuyển về `Playing`/`BuffSelection`/`Paused`.

#### `CombatFormula` (Static Pure C# Class)
Gom toàn bộ công thức toán học từ GDD để đảm bảo tính nhất quán tuyệt đối và dễ viết Unit Test:
- `CalculateLevelModifier(int attackerLevel, int targetLevel)` → `Mathf.Clamp(1f - 0.03f * (attackerLevel - targetLevel), 0.40f, 1.80f)`
- `CalculateDamageReduction(float targetArmor, int attackerLevel, int targetLevel)` → `Mathf.Min(0.75f, armorEff / (armorEff + 80f))`
- `CalculateSlashDamage(float atk, float critMultiplier, float drEnemy)` → `atk * critMultiplier * (1f - drEnemy)`
- `CalculateSkillDamage(float atk, float skillPower, float skillCoeff, float scaleBonus, float drEnemy, float critMultiplier)`
- `CalculateEnemyDamageToPlayer(float enemyAtk, float drPlayer)` → `Mathf.Max(1f, enemyAtk * (1f - drPlayer))`
- `CalculateScaleBonus(float drawnSize, float minSize, float maxSize)` → `1f + 0.30f * Mathf.Clamp01((drawnSize - minSize) / (maxSize - minSize))`
- `CalculateExpNext(int currentLevel)` → `Mathf.FloorToInt(40f + 14f * (currentLevel - 1) + 0.12f * (currentLevel - 1) * (currentLevel - 1))`
- `CalculateEnemyStats(EnemyBaseStatsSO baseStats, int enemyLevel)` → trả về struct `(MaxHP, ATK, Armor)`.
- `CalculateEnemyExpReward(int enemyLevel, bool isElite)` → `(6f + 1.2f * (enemyLevel - 1)) * (isElite ? 5f : 1f)`.

#### `XZPlanePointerUtility` (Static Helper)
- Dùng `Plane _groundPlane = new Plane(Vector3.up, Vector3.zero);` và `Camera.ScreenPointToRay(screenPos)` để chiếu chính xác tọa độ con trỏ chuột xuống mặt phẳng `XZ` (`y = 0`) mà không cần phụ thuộc Raycast vào Collider mặt đất.

---

### 3.2. Combat Contracts (`Scripts/Combat/`)

```csharp
public struct DamagePayload
{
    public float RawDamage;
    public int AttackerLevel;
    public bool IsCritical;
    public float ArmorPenetrationRatio; // Mặc định 0f; dùng cho kỹ năng & cấp 5
}

public struct DamageResult
{
    public float FinalDamage;
    public float ShieldAbsorbed;
    public float HealthLost;
    public bool TargetKilled;
}

public interface IDamageable
{
    int CurrentLevel { get; }
    bool IsDead { get; }
    DamageResult TakeDamage(DamagePayload payload);
}

public interface IStatusReceiver
{
    void ApplyKnockback(Vector3 directionXZ, float force);
    void ApplyStun(float duration);
    void ApplySlow(float slowRatio, float duration);
    void ApplyPull(Vector3 targetCenterXZ, float pullSpeed, float deltaTime);
}
```

---

### 3.3. Hệ thống Nhân vật (`Scripts/Player/`)

Mỗi component chỉ phụ trách 1 nhiệm vụ, nhận tham chiếu qua `[SerializeField]` và kiểm tra hợp lệ trong `Awake()`:

| Script | Dữ liệu & Trách nhiệm chính | Sự kiện (`event`) |
| :--- | :--- | :--- |
| `PlayerStatsConfigSO` | `ScriptableObject` lưu 11 giá trị Level 1, mức tăng trưởng/cấp, trần cứng `MaxCDR = 0.50f`, `MaxCritChance = 1.00f`, `PixelsPerUnit`. | — |
| `PlayerStats` | Tính toán 11 chỉ số hiện tại = `Base(Lv) + FlatBuffTotal`. Cung cấp API `AddStatBonus(StatType, float amount)` và `IsStatAtCap(StatType)` (kiểm tra `CDR >= 50%`, `CritChance >= 100%`). | `OnStatsChanged` |
| `PlayerHealthAndShield` | Lưu `CurrentHP` và **1 bể Khiên duy nhất `CurrentShield`** (vĩnh viễn đến khi vỡ/xóa). Hồi HP mỗi giây theo `HPRegen` khi `MatchState == Playing`. Cung cấp `TakeDamage(DamagePayload)` (trừ `CurrentShield` trước → tràn sang `CurrentHP`), `AddShield(float)`, `StripAllShield()`, `Heal(float)`. | `OnHealthChanged`, `OnShieldChanged`, `OnPlayerDied` |
| `PlayerInk` | Lưu `CurrentInk`. Tự hồi mỗi giây theo `InkRegen` khi `MatchState == Playing` và `!IsRegenPaused`. Cung cấp `SetRegenPaused(bool)`, `TryConsumeInk(float amount)` (trả về trạng thái còn mực / báo cạn mực) và `RestoreInk(float amount)` (hoàn lại mực, kẹp theo `MaxInk`). | `OnInkChanged`, `OnInkDepleted` |
| `PlayerExperience` | Lưu `Level` (khởi đầu `1`) và `CurrentEXP`. `AddExp(float)` dùng vòng lặp `while (CurrentEXP >= EXP_next(Level))` để hỗ trợ lên nhiều cấp liên tiếp. | `OnExpChanged`, `OnLevelUp(int newLevel)` |
| `PlayerMovement` | Đọc `Move` từ Input System (khóa khi `MatchStateController.IsSimulationPaused == true`), tính `MoveSpeed / PPU`, áp dụng vận tốc lên `Rigidbody.linearVelocity` trên mặt phẳng `XZ` trong `FixedUpdate()`, truyền hướng & trạng thái di chuyển qua `CharacterAnimatorController`. Validate `_rb != null` và cảnh báo nếu `_rb.useGravity == true` trong `Awake()`. | — |
| `CharacterAnimatorController` | Thành phần trung gian điều khiển `Animator` (`PlayerAnimator`, 2 Blend Tree `Idle`/`Run` với parameter `MoveX`, `MoveY`, `IsMoving`) thông qua `SetDirection`, `SetAction`, `UpdateLocomotion`. | — |

- **Cấu hình `VisualSprite25D` (child của `Player`):** `localPosition = (0, 0, 0)`, `localRotation = (0, 0, 0)`, `localScale = (1, 1, 1)`, `Sprite = Character_0` (`Assets/_Sprites/Character.png`), `Material = M_Sprite25D_Lit`, `Cast Shadows = On`, `Receive Shadows = True`, `Animator = PlayerAnimator`.

---

### 3.4. Kiểu tấn công 1: Vuốt Thủ Công (`Scripts/Combat/`)

- **`ManualSlashController`:**
  - Khi nhấn giữ `Slash` (Chuột trái) ở trạng thái `Playing`: kích hoạt `SlashHitbox`, di chuyển `SlashHitbox.transform.position` theo tọa độ chuột chiếu xuống mặt phẳng `XZ` (`XZPlanePointerUtility`).
  - Hỗ trợ chế độ **AutoSlash** qua `ToggleAutoSlash` (Double Click chuột trái): bật/tắt trạng thái chém thường liên tục mà không cần giữ chuột trái (logic va chạm giữ nguyên như vuốt thủ công).
  - Lắng nghe `DrawingController.OnDrawingStateChanged`: khi người chơi đang Vẽ (`IsDrawing == true`) thì tạm tắt `SlashHitbox`; khi Vẽ xong, nếu trước đó đang bật `AutoSlash` thì tự động khôi phục lại chém liên tục.
  - Mỗi lần bắt đầu 1 nhát vuốt mới, gọi `SlashHitbox.BeginStroke(...)` truyền `ATK`, `CritChance`, `CritDamage`, `PlayerLevel`.
  - Khi thả chuột trái (nếu không bật `AutoSlash`) hoặc rời trạng thái `Playing`: gọi `SlashHitbox.EndStroke()` để tắt Collider.
- **`SlashHitbox`:**
  - Gắn 3D `SphereCollider` / `CapsuleCollider` (`isTrigger = true`) + `Rigidbody` (`isKinematic = true`) + `TrailRenderer`.
  - Trong `OnTriggerEnter(Collider other)`:
    1. Kiểm tra `other.TryGetComponent<IDamageable>(out var target)` và `!target.IsDead`.
    2. Tung xác suất chí mạng → gọi `target.TakeDamage(payload)` theo công thức `Damage_slash` (không lưu `HashSet` chặn mục tiêu, mỗi lần vùng chém đi vào hitbox qua `OnTriggerEnter` đều gây sát thương).
  - **Không dùng** `Physics.Overlap*`.

---

### 3.5. Kiểu tấn công 2: Vẽ & Thuật toán `$1` (`Scripts/Drawing/` & `Scripts/Skills/`)

#### Luồng Vẽ (`DrawingController`)
1. **Bắt đầu (`Draw` started):** Kiểm tra `MatchState == Playing` và `CurrentInk > 0` → đặt `IsDrawing = true`, reset `_consumedInkThisStroke = 0f` → gọi `_playerInk.SetRegenPaused(true)` và `_matchStateController.SetDrawingPaused(true)` (`Time.timeScale = 0f`) → ghi điểm neo đầu tiên trên mặt phẳng `XZ` (lưu song song cả `List<Vector2>` chiếu 2D để phân tích `$1` và `List<Vector3>` trên `XZ` để tính tâm/kích cỡ World Space).
2. **Đang vẽ (`Update`):**
   - Chiếu con trỏ chuột xuống `XZ`. Tính `distance = Vector3.Distance(currentPoint, lastAnchor)`.
   - Nếu `distance >= _minAnchorDistance`:
     - Tiêu hao mực `cost = distance * _inkCostPerUnit` qua `_playerInk.TryConsumeInk(cost)` và cộng dồn lượng mực thực tế đã trừ vào `_consumedInkThisStroke`.
     - Thêm điểm neo mới vào danh sách và cập nhật `LineRenderer` hiển thị nét vẽ.
     - Nếu `CurrentInk <= 0` → tự động kết thúc vẽ ngay lập tức.
3. **Kết thúc (`Draw` canceled hoặc hết mực):**
   - Đặt `IsDrawing = false`, gọi `_playerInk.SetRegenPaused(false)`, gọi `_matchStateController.SetDrawingPaused(false)` (khôi phục `Time.timeScale = 1f`), xóa nét vẽ tạm.
   - Tổng kết nét vẽ: kiểm tra `_minAnchorCount`, gọi `DollarOneRecognizer.Recognize(...)` và truyền danh sách kết quả khớp (`>= 75%`) sang `DrawSkillExecutor.TryCastFromCandidates(...)`.
   - Nếu **không có kỹ năng phù hợp được thi triển** (nét quá ngắn, `< 75%`, hoặc kỹ năng chưa mở khóa/đang hồi chiêu) → hoàn lại `50%` (`_failedDrawInkRefundRatio = 0.5f`) lượng mực thực tế đã tiêu thụ qua `_playerInk.RestoreInk(...)`.

#### Thuật toán `$1` (`DollarOneRecognizer` — Pure C# Class)
- Cài đặt đúng chuẩn `$1 Unistroke Recognizer` (Wobbrock et al.):
  1. `Resample(points, N = 64)` — lấy mẫu lại thành `64` điểm cách đều.
  2. `RotateToZero(points)` — xoay về góc chuẩn theo tâm khối (centroid).
  3. `ScaleToSquare(points, size = 250)` — chuẩn hóa về khung vuông `250 × 250`.
  4. `TranslateToOrigin(points)` — tịnh tiến tâm về `(0, 0)`.
  5. So khớp với toàn bộ `GestureTemplateSO` bằng `DistanceAtBestAngle` (Golden Section Search `[-45°, +45°]`), tính điểm chính xác `score = 1 - d / (0.5 * sqrt(250^2 + 250^2))`.
- **Kiểm tra quy tắc Đóng / Mở:** Với mỗi template có `RequireClosedShape == true`, kiểm tra khoảng cách giữa điểm đầu và điểm cuối trên nét vẽ gốc so với đường chéo bounding box (`endGap / diagonal <= template.MaxClosedGapRatio`).
- Trả về danh sách ứng viên thỏa `score >= 0.75f`, sắp xếp giảm dần theo `score`.

#### Thực thi Kỹ năng (`DrawSkillExecutor` & 5 Lớp Kỹ năng Độc lập)
- **`DrawSkillDataSO` (`ScriptableObject`):** Chứa `SkillId`, `DisplayName`, `GestureTemplateSO`, `BaseCooldown`, `MinWorldSize`, `MaxWorldSize`, và `DrawSkillInstanceBase SkillPrefab`.
- **`DrawSkillExecutor`:**
  - Không hardcode danh sách kỹ năng cố định — nhận danh sách kỹ năng đã mở khóa thông qua API runtime `AddSkillCard(DrawSkillDataSO skill)` (được gọi bởi `BuffDeckController`).
  - Lưu `Dictionary<DrawSkillDataSO, int> _skillCardCounts` (`1..5`) và `Dictionary<DrawSkillDataSO, float> _cooldownRemaining`.
  - Khi nhận danh sách template khớp từ `$1`:
    1. Duyệt từng template khớp theo thứ tự ưu tiên → tìm kỹ năng đã mở khóa (`cardCount >= 1`) và `cooldownRemaining <= 0`.
    2. Chọn kỹ năng hợp lệ **đầu tiên**, tính `clampedSize = Mathf.Clamp(drawnWorldSize, data.MinWorldSize, data.MaxWorldSize)` và `scaleBonus = CombatFormula.CalculateScaleBonus(...)`.
    3. `Instantiate(data.SkillPrefab, drawnCenterXZ, Quaternion.identity)` và gọi `instance.Initialize(SkillCastContext)` (truyền `cardCount`, `clampedSize`, `scaleBonus`, chỉ số nhân vật, tham chiếu `PlayerHealthAndShield`).
    4. Đặt cooldown = `data.BaseCooldown * (1f - playerStats.CooldownReduction)` và **kết thúc duyệt**.
- **`DrawSkillInstanceBase` (Abstract `MonoBehaviour`):**
  - Định nghĩa `public abstract void Initialize(SkillCastContext context);`
  - **5 Prefab + 5 Script kế thừa độc lập** (tất cả dùng 3D `Collider` Trigger `OnTriggerEnter` / `OnTriggerExit`, tự xử lý thông số theo `context.CardCount` từ `1..5`):
    1. `InkWardSkill` (**Tròn**): `SphereCollider` trigger theo bán kính `clampedSize * 0.5f`; gây sát thương 1 đợt, đẩy lùi `IStatusReceiver.ApplyKnockback`, cộng Khiên qua `context.PlayerHealth.AddShield(...)`.
    2. `TriBladeSealSkill` (**Tam Giác**): Trigger collider theo kích cỡ vẽ; theo dõi `HashSet<IDamageable>` đang trong vùng qua `OnTriggerEnter`/`OnTriggerExit`, gây sát thương đa nhịp (`2–3` đợt tùy `cardCount`), thẻ `5` cộng thêm tỉ lệ chí mạng.
    3. `ThunderstrikeZSkill` (**Chữ Z**): Trigger collider theo vùng chữ Z; nổ sát thương bùng nổ + `ApplyStun`; từ thẻ `3+` kích hoạt thêm 1 đợt sét dư chấn sau độ trễ.
    4. `AstralStarfallSkill` (**Ngôi Sao**): Trigger collider vùng ngôi sao; `ApplySlow` các mục tiêu bên trong, gây các đợt nổ sao theo lịch rồi kết thúc bằng vụ nổ lớn.
    5. `InkSingularitySkill` (**Ký tự `&`**): Trigger collider vùng hố đen; trong `FixedUpdate`/`Update` gọi `ApplyPull` kéo các mục tiêu đang trong vùng về tâm, gây sát thương theo chu kỳ và kết thúc bằng vụ nổ cực đại (thẻ `5` truyền `ArmorPenetrationRatio > 0`).

---

### 3.6. Hệ thống Thẻ Buff & Làm mới (`Scripts/Buffs/`)

#### Phân cấp `ScriptableObject` (Không dùng switch/enum khổng lồ)
- **`BuffCardCategory`:** `Stat`, `Skill`, `Utility`.
- **`BuffCardSO` (Abstract `ScriptableObject`):**
  - Chung: `CardId`, `Title`, `Description`, `Icon`, `BuffCardCategory Category`.
  - `public abstract bool IsEligible(BuffContext context);`
  - `public abstract void Apply(BuffContext context);`
- **3 lớp con độc lập:**
  1. `StatBuffCardSO`: Chứa `StatType` & `float FixedBonus`. `IsEligible` trả `false` nếu `CDR >= 50%` hoặc `CritChance >= 100%`. `Apply` gọi `PlayerStats.AddStatBonus(...)` *(nếu là `MaxHP`, đồng thời cộng `+25` vào `CurrentHP`)*.
  2. `SkillBuffCardSO`: Chứa `DrawSkillDataSO TargetSkill` & `MaxStacks = 5`. `IsEligible` trả `true` khi `GetSkillCardCount(TargetSkill) < 5`. `Apply` gọi `DrawSkillExecutor.AddSkillCard(TargetSkill)`.
  3. `RerollUtilityCardSO`: Chứa `int BonusRerolls = 3`. `IsEligible` luôn `true`. `Apply` cộng `+3` vào `RemainingRerolls`.

#### `BuffDeckController`
- **Trạng thái quản lý:**
  - `int PendingPicks` (mỗi lần `PlayerExperience.OnLevelUp` → `PendingPicks++`).
  - `int RemainingRerolls` (khởi đầu `5`).
  - `List<BuffCardSO> CurrentOfferedCards` (3 thẻ hiện tại; giữ nguyên khi đóng/mở chưa chọn).
  - `bool HasSpentPickInCurrentSession` (reset về `false` mỗi khi mở giao diện).
- **Quy tắc Ngưỡng & Mở/Đóng:**
  - `PendingPicks >= 1`: Cho phép gọi `OpenBuffSelection()`.
  - `PendingPicks >= 5`: Phát sự kiện `OnPendingPicksAlertStateChanged(true)` để HUD bật hiệu ứng nổi bật.
  - `PendingPicks >= 8`: Tự động gọi `OpenBuffSelection(forced: true)`.
  - `TryCloseBuffSelection()`: Chỉ cho phép đóng và quay về `Playing` khi `HasSpentPickInCurrentSession == true` **và** `PendingPicks < 8` (hoặc `PendingPicks == 0`).
- **Thuật toán Roll 2 tầng (`RollThreeDistinctCards()`):**
  - Với mỗi ô `i = 0..2`:
    1. Lọc danh sách các `BuffCardCategory` còn ít nhất 1 thẻ thỏa `IsEligible` và chưa xuất hiện trong các ô `0..i-1`.
    2. **Tầng 1:** Quay ngẫu nhiên theo trọng số gốc (`Stat = 75`, `Skill = 20`, `Utility = 5`), tự chuẩn hóa tổng trọng số trên các nhóm còn hợp lệ (fallback tự động).
    3. **Tầng 2:** Chọn ngẫu nhiên **đồng đều (`Random.Range(0, eligibleInCategory.Count)`)** trong nhóm vừa quay → thêm vào kết quả.

---

### 3.7. Enemy Bao Cát (`Scripts/Enemies/DummyEnemy.cs`) — Bộ Test `[ContextMenu]`

Vì quái thật chưa có thiết kế cụ thể, `DummyEnemy` đóng vai trò **đối tượng kiểm thử toàn diện** trên mặt phẳng `XZ`:
- **Thành phần trên Prefab `DummyEnemy`:** `Rigidbody` (`useGravity = false`, khóa trục `Y` & xoay), `CapsuleCollider` / `BoxCollider`, `SpriteRenderer` dựng đứng 2.5D, thanh máu World Space đơn giản + text hiển thị `Lv`, `HP`, `Armor`, trạng thái (`STUN` / `SLOW`).
- **Hành vi thụ động:**
  - Cài đặt `IDamageable` và `IStatusReceiver`: nhận sát thương từ Vuốt & 5 Kỹ năng Vẽ, tính đúng `M_level`, `Armor_effective`, `DR_enemy`, hiển thị log chi tiết từng đòn đánh (`RawDamage`, `DR`, `FinalDamage`, `IsCrit`, `HP còn lại`).
  - Phản hồi trực quan với Knockback, Stun, Slow, Pull để kiểm chứng 5 kỹ năng Vẽ.
  - Khi `CurrentHP <= 0`: gọi `PlayerExperience.AddExp(CombatFormula.CalculateEnemyExpReward(Level, IsElite))` và (nếu bật `_autoRespawnWhenDead` trong Inspector) tự hồi đầy HP sau độ trễ ngắn để tiếp tục test.

#### Bảng Chức năng `[ContextMenu]` trên `DummyEnemy`

| Tên `[ContextMenu]` | Hành động thực thi trong Play Mode | Mục đích kiểm thử |
| :--- | :--- | :--- |
| `Test/Attack Player Once` | Gọi `PlayerHealthAndShield.TakeDamage(...)` với `ATK_enemy` & `Level` hiện tại của Dummy | Kiểm chứng `M_level`, `DR_player`, `Damage_taken >= 1`, thứ tự trừ Khiên trước → HP sau |
| `Test/Attack Player x5 (Burst)` | Tấn công Player 5 lần liên tiếp | Kiểm chứng vỡ Khiên tràn sát thương sang HP |
| `Test/Deal Lethal Damage to Player` | Gây sát thương cực lớn đủ xuyên Khiên và đưa HP Player về `0` | Kiểm chứng chuyển trạng thái sang `GameOver` |
| `Test/Strip Player Shield` | Gọi `PlayerHealthAndShield.StripAllShield()` | Kiểm chứng cơ chế tước bỏ bể Khiên dùng chung |
| `Test/Level +1` | Tăng `DummyEnemy.Level` thêm `1` và tính lại `MaxHP / ATK / Armor` | Kiểm chứng công thức tăng trưởng chỉ số quái |
| `Test/Level +10` | Tăng `DummyEnemy.Level` thêm `10` và tính lại chỉ số | Kiểm chứng `M_level` khi quái cao hơn Player nhiều cấp |
| `Test/Level -10` | Giảm `DummyEnemy.Level` đi `10` (tối thiểu `1`) và tính lại chỉ số | Kiểm chứng `M_level` khi Player cao hơn quái nhiều cấp |
| `Test/Reset Level to 1` | Đặt `DummyEnemy.Level = 1` và hồi đầy HP | Đưa về mốc chuẩn nhanh |
| `Test/Toggle Normal - Elite` | Chuyển đổi `IsElite` (`false ↔ true`) | Kiểm chứng thưởng EXP `1x` vs `5x` |
| `Test/Kill Dummy (Grant EXP)` | Giết ngay Dummy để cộng EXP cho Player | Test nhanh lên cấp, tích lũy `PendingPicks`, ngưỡng `>= 5` & `>= 8` |
| `Test/Restore Full HP` | Hồi đầy máu và xóa trạng thái Stun/Slow của Dummy | Chuẩn bị test lại kỹ năng mới |

---

### 3.7.2. Hệ thống Quái vật Thường (`Scripts/Enemies/` & `Editor/MonsterAnimationSetupTool.cs`)

Áp dụng cho **8 quái vật thường** trong `Assets/_Sprites/Monsters/` (6 Cận chiến: `KappaGreen`, `KappaRed`, `Larva`, `Larva2`, `Mollusc`, `Mollusc2`; 2 Tầm xa: `LanternGreen`, `LanternRed`).

#### A. Tự động hóa Animation Clip & Animator (`MonsterAnimationSetupTool.cs`)
- **Đầu vào:** Tự động quét 8 thư mục con trong `Assets/_Sprites/Monsters/`, nạp file spritesheet chính (bỏ qua `Faceset.png`), sắp xếp 16 sprite theo thứ tự từ trên xuống dưới, từ trái sang phải (`[0..3]` Down, `[4..7]` Up, `[8..11]` Left, `[12..15]` Right).
- **Animation Clips sinh ra cho mỗi quái** (`Assets/_Project/Animations/Enemies/<MonsterName>/`):
  - `Run_Down`, `Run_Up`, `Run_Left`, `Run_Right` (`4 frame`, loop).
  - `Idle_Down`, `Idle_Up`, `Idle_Left`, `Idle_Right` (`1 frame` lấy sprite đầu tiên của mỗi hướng Run).
- **Animator & Component điều khiển:**
  - Dùng chung cấu trúc Blend Tree giống `PlayerAnimator.controller` (`MoveX`, `MoveY`, `IsMoving` + 2 state `Idle`, `Run`) thông qua `EnemyBaseAnimator.controller` và 8 `AnimatorOverrideController` tương ứng từng quái.
  - **Tái sử dụng trực tiếp** component `CharacterAnimatorController` (từ `Swiping.Player`) gắn trên Prefab quái để điều khiển hướng và chuyển `Idle ↔ Run`.

#### B. Kiến trúc Module Runtime (Tách biệt, không Monolithic)
1. **`EnemyController` (`IDamageable`, `IStatusReceiver`):**
   - Quản lý chỉ số theo cấp (`CombatFormula.CalculateEnemyStats`), `CurrentHP`, trạng thái `IsDead`, `IsStunned`, `SlowRatio`, `KnockbackVelocity`, `IsAttacking`, và thưởng EXP khi chết (`Normal` / `Elite x5`).
   - Giữ tham chiếu mục tiêu (`PlayerHealthAndShield` / `Transform`) và điều phối vòng đời cho `EnemyMovement` cùng `EnemyAttackBehaviourBase`.
2. **`EnemyMovement`:**
   - Di chuyển thẳng về phía mục tiêu trên mặt phẳng `XZ` bằng `Rigidbody` (`useGravity = false`, khóa trục `Y` & xoay) theo tốc độ `MoveSpeed * (1 - SlowRatio)`.
   - Tạm dừng di chuyển khi `MatchState != Playing`, `IsDead`, `IsStunned`, `IsAttacking` hoặc đang chịu lực `Knockback`.
   - Gọi `CharacterAnimatorController.UpdateLocomotion(dir2D, isMoving)` mỗi frame.
   - *(Ghi chú: Tạm thời di chuyển thẳng chưa tìm đường; sau này nâng cấp Pathfinding chỉ cần thay/mở rộng riêng component này.)*
3. **`EnemyAttackRangeSensor`:**
   - Gắn trên child GameObject có 3D `SphereCollider` (`isTrigger = true`) — bán kính nhỏ cho Cận chiến, bán kính lớn cho Tầm xa.
   - Dùng `OnTriggerEnter` / `OnTriggerExit` để theo dõi mục tiêu đang ở trong tầm đánh (`HasTargetInRange`, `CurrentTarget`) — **tuyệt đối không dùng `Physics.Overlap*`**.
4. **`EnemyAttackLungeMotion` (Procedural Attack Animation):**
   - Thực hiện hiệu ứng lao nhanh một `Transform` (thân hoặc visual child) từ vị trí gốc tới `targetPointXZ` trong `lungeDuration` theo `AnimationCurve`, kích hoạt callback `onReachApex` tại đỉnh cú lao, rồi rụt mượt về vị trí gốc trong `returnDuration`.
5. **`EnemyAttackBehaviourBase` (Abstract Strategy) & 2 Lớp con Độc lập:**
   - **`EnemyMeleeLungeAttack`** *(6 quái cận chiến)*:
     - Điều kiện: `HasTargetInRange && Cooldown <= 0 && !IsStunned && !IsAttacking`.
     - Hành vi: Cập nhật hướng nhìn về mục tiêu → kích hoạt `EnemyAttackLungeMotion` với đích là vị trí mục tiêu → tại `onReachApex` gọi `target.TakeDamage(payload)` theo công thức `Damage_taken` → rụt về vị trí cũ và đặt cooldown.
   - **`EnemyRangedShotAttack`** *(`LanternGreen`, `LanternRed`)*:
     - Điều kiện: `HasTargetInRange && Cooldown <= 0 && !IsStunned && !IsAttacking` **và không có vật cản** giữa quái và mục tiêu (kiểm tra bằng `Physics.Linecast` với `LayerMask _obstacleLayerMask`).
     - Hành vi: Cập nhật hướng nhìn về mục tiêu → kích hoạt `EnemyAttackLungeMotion` lao một đoạn ngắn (`_lungeDistance`) về hướng mục tiêu → tại `onReachApex` sinh `EnemyProjectile` bay thẳng theo hướng mục tiêu → rụt về vị trí cũ và đặt cooldown.
6. **`EnemyProjectile`:**
   - Bay thẳng đều trên mặt phẳng `XZ` bằng `Rigidbody` (`useGravity = false`) + 3D `SphereCollider` (`isTrigger = true`), **không truy đuổi**.
   - `OnTriggerEnter`: nếu chạm `Player` (`IDamageable`) → gây sát thương `Damage_taken` và `Destroy(gameObject)`; nếu chạm `Obstacle` → `Destroy(gameObject)`.
   - Tự hủy khi vượt quá `_maxLifetime` (chỉ đếm thời gian khi `MatchState == Playing`).

---

### 3.8. Giao diện trong trận (`Scripts/UI/`)

Toàn bộ UI hoạt động theo mô hình **Event-Driven** (đăng ký sự kiện trong `OnEnable()`, hủy trong `OnDisable()`, không đọc liên tục trong `Update()`):
- **`GameplayHudController`:** Cập nhật thanh HP + lớp phủ Khiên, thanh Mực (+ trạng thái tạm dừng hồi mực khi Vẽ), thanh EXP & Level, danh sách slot Cooldown của các kỹ năng Vẽ đã mở khóa, đồng hồ trận đấu, và nút/badge `PendingPicks` (bật hiệu ứng nổi bật khi `>= 5`).
- **`BuffSelectionUI`:** Hiển thị 3 `BuffCardItemView`, số lượt chọn còn lại, nút **Làm mới** kèm `RemainingRerolls`, và nút **Đóng** (disable cho đến khi `HasSpentPickInCurrentSession == true && PendingPicks < 8`).
- **`GameOverUI`:** Bật khi `MatchState == GameOver`, hiển thị thống kê trận đấu và nút Restart Scene.

---

## 4. Lộ trình Triển khai theo Milestone

Chia nhỏ thành **6 Milestone** để xây dựng, gắn Inspector và nghiệm thu từng bước trong Play Mode:

| Milestone | Phạm vi triển khai | Tiêu chí nghiệm thu trong Play Mode |
| :---: | :--- | :--- |
| **M1 — Core, 2.5D & Player** | Setup URP 3D + mặt phẳng `XZ` + Cinemachine; `MatchStateController`, `CombatFormula`, `PlayerStats`, `PlayerHealthAndShield`, `PlayerInk`, `PlayerExperience`, `PlayerMovement`. | Nhân vật Sprite 2D đứng trên `XZ` có đổ bóng 3D, di chuyển mượt `350 px/s`, HP/Ink hồi đúng tốc độ. |
| **M2 — DummyEnemy & Manual Slash** | `IDamageable`, `IStatusReceiver`, `DummyEnemy` (đủ 11 nút `[ContextMenu]`), `ManualSlashController`, `SlashHitbox`. | Vuốt chuột trái gây sát thương mỗi lần vùng chém đi vào hitbox Dummy qua `OnTriggerEnter`; test được toàn bộ `[ContextMenu]` (nhận sát thương, Giáp, Khiên, chênh lệch cấp, EXP, Game Over). |
| **M3 — Buff Deck & Reroll UI** | `BuffCardSO` (11 Stat + 5 Skill + 1 Reroll), `BuffDeckController`, `GameplayHudController`, `BuffSelectionUI`, `GameOverUI`. | Lên cấp cộng `PendingPicks`; `>= 5` bật cảnh báo; `>= 8` ép mở; bắt buộc tiêu `>= 1` lượt mới cho đóng; Reroll 5 lần + thẻ `+3`; roll 2 tầng `75%/20%/5%`. |
| **M4 — Drawing & `$1` Recognizer** | `DrawingController`, `GestureTemplateSO` (5 hình), `DollarOneRecognizer`, `DrawSkillExecutor`. | Giữ chuột phải vẽ nét liền, tạm dừng hồi mực, tiêu mực theo khoảng cách, nhận diện `>= 75%` đúng 5 hình + đóng/mở, lọc kỹ năng mở khóa & cooldown. |
| **M5 — 5 Kỹ năng Vẽ Độc lập** | 5 Prefab & Script (`InkWard`, `TriBladeSeal`, `ThunderstrikeZ`, `AstralStarfall`, `InkSingularity`) nhận `cardCount (1..5)`. | Mỗi kỹ năng xuất hiện đúng tâm & kích cỡ vẽ (`[MinSize, MaxSize]`), tính đúng `Scale_Bonus (1.0..1.3)`, đầy đủ hiệu ứng Khiên / Đa nhịp / Stun / Slow / Pull trên `DummyEnemy`. |
| **M6 — 8 Quái vật Thường (Anim, Move & Attack)** | `MonsterAnimationSetupTool` (64 clip + 8 Override Animator); `EnemyController`, `EnemyMovement`, `EnemyAttackRangeSensor`, `EnemyAttackLungeMotion`, `EnemyMeleeLungeAttack`, `EnemyRangedShotAttack`, `EnemyProjectile` + 8 Prefab Quái. | 8 quái hiển thị đúng Idle/Run 4 hướng; di chuyển thẳng về Player; 6 quái cận chiến lao tới mục tiêu gây sát thương rồi rụt về; 2 Lantern kiểm tra không vật cản, lao ngắn, bắn đạn bay thẳng tự hủy khi trúng Player/Obstacle/hết hạn. |
