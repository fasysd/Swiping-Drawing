# AGENTS.md — 2.5D Top-Down Survival Game Rules (Unity 6.6)

## 1\. Project Context & Scope

* **Role:** Solo developer (final-year IT student building a complete, portfolio-grade graduation project).
* **Genre & Platform:** **2.5D Top-Down Survival** game (flat 2D sprites on a 3D `XZ` ground plane with URP 3D shadows, reflections, and automatic Depth/Z-Buffer sorting), targeting **PC (Windows)**.
* **Engine:** **Unity 6.6**.
* **Core Philosophy:**
    * Keep architecture simple, explicit, readable, and easy to trace/explain.
    * **Do not reinvent the wheel.** Always prefer Unity built-in features, official Unity packages via Package Manager, or proven open-source/non-commercial libraries with clear licenses (MIT, Apache 2.0, etc.) over custom frameworks.
    * Avoid over-engineered abstractions (no ECS/DOTS, heavy DI containers, or complex event buses unless strictly necessary).

## 2\. Modularity, Composition & Abstraction Rules

* **Separate Objects Over Monolithic Managers:** Always prefer splitting distinct behaviors, skills, items, or effects into separate, focused objects (dedicated classes, components, `ScriptableObject` assets, or Prefabs) instead of bundling all variants into a single monolithic manager class.
    * **Avoid:** Packing all variants into one class driven by a master `enum`, large `if/else` or `switch` branches, and unrelated per-variant timers/state fields (e.g., implementing all passive skills inside a single `PassiveSkillManager`).
    * **Prefer:** Defining a clean abstraction (interface or abstract base class) and implementing each variant as its own independent object/class, while any manager only coordinates lifecycle or delegates through the abstraction.
* **Externally Supplied Objects (Avoid Rigid Internal Pre-Configuration):** Avoid forcing managers or executors to pre-configure and own a fixed internal list of concrete configs (e.g., requiring `ActiveSkillExecutor` to hold and pre-define all skills in an internal `_skillConfigs` list).
    * Design executors and managers to work against abstractions and receive skills, behaviors, or data **from the outside** (via `ScriptableObject` assets, runtime registration/equip APIs, external providers, or modular components).
    * Adding new content (a new skill, passive, status effect, etc.) should only require creating a new object/asset, without modifying the manager's code.
* **Lightweight, Unity-Idiomatic Abstraction:** Use simple, readable OOP and Unity composition (interfaces, abstract `MonoBehaviour` / `ScriptableObject`, Strategy pattern) for flexibility and decoupling—without over-engineering (no ECS/DOTS or heavy DI containers).

## 3\. Tech Stack, 2.5D Rendering & 3D Physics / Detection Rules

* **Graphics (2.5D on `XZ` Plane):**
    * Ground lies on the **`XZ` plane**; characters, enemies, trees, rocks, and props are **flat 2D sprites standing perpendicular** to the ground in 3D space.
    * Use **URP 3D Renderer** to support 3D lighting, real-time shadows (`Cast Shadows` / `Receive Shadows`), and reflections. Rely on the 3D **Depth Buffer (Z-Buffer)** for occlusion—do **not** implement manual Y-coordinate sprite sorting.
* **Camera:** Use **Cinemachine** for 3D camera control (follow, screen shake, bounds, etc.). Do not write custom camera movement scripts if Cinemachine handles it.
* **Input:** Use the **Unity Input System** (`InputAction` / `PlayerInput`) for keyboard, mouse, and gamepad input. Never use legacy `UnityEngine.Input` (`Input.GetKey`, `Input.GetAxis`).
* **Object Detection & 3D Physics (Top-Down `XZ`):**
    * **MUST prioritize 3D `Collider` callbacks (`OnTriggerEnter`, `OnTriggerExit`, `OnCollisionEnter`, etc.)** on the GameObject (or a child trigger object for detection/attack/pickup ranges) to detect targets.
    * **MUST use Unity's built-in `Collider` Layer Overrides (`Include Layers` / `Exclude Layers`)** in the Inspector to filter target layers for trigger/collision callbacks—**DO NOT add redundant `[SerializeField] private LayerMask` fields or manual bitwise layer checks (`(mask.value & (1 << other.gameObject.layer))`) inside `OnTriggerEnter` / `OnCollisionEnter`** when `Collider` Layer Overrides can handle it at the PhysX level. (Only use `LayerMask` in code when required by explicit Physics query APIs such as `Physics.Linecast` / `Physics.Raycast`.)
    * **DO NOT use `Physics.OverlapSphere`, `Physics.OverlapBox`, `Physics.OverlapCapsule`, etc.**—even for single-frame/one-time queries. Instead, track objects entering/exiting a trigger collider or toggle a collider when needed.
    * Use standard Unity components: `Rigidbody` (with `useGravity = false` and `Freeze Position Y` + `Freeze Rotation` configured for top-down `XZ` movement), `Animator`, `UGUI` / `TextMeshPro`, and `AudioSource`.

## 4\. Inspector Configuration & Validation Rules \(CRITICAL\)

* **No Hardcoding:** Expose all gameplay parameters (speed, health, damage, cooldowns, ranges, LayerMasks, component references, etc.) via `[SerializeField]` or `ScriptableObject` assets for easy tuning in the Inspector.
* **No `[RequireComponent(...)]`:** Never add `[RequireComponent]` attributes at the top of a class.
* **Never Auto-Fix Configurations in Code:** If an Inspector reference is missing (`null`) or misconfigured (e.g., unassigned `Rigidbody`, `isTrigger` unchecked, `useGravity == true`), **never auto-assign via `GetComponent` or override values in code**.
* **Mandatory Validation in `Awake()`:**
    * Declare dependencies via `[SerializeField]` (e.g., `[SerializeField] private Rigidbody _rb;`).
    * In `Awake()` (or initialization method), validate that references are non-null and configured properly.
    * If invalid or missing, log a clear error using `Debug.LogError($"[{nameof(ClassName)}] ...", this);` specifying what needs to be fixed in the Inspector, and disable/abort the component safely.

### Standard `MonoBehaviour` Template:

```csharp
public class PlayerMovement : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Rigidbody _rb;

    [Header("Settings")]
    [SerializeField] private float _moveSpeed = 5f;

    private void Awake()
    {
        // Workflow Bước 1: Kiểm tra tham chiếu bắt buộc từ Inspector
        if (_rb == null)
        {
            Debug.LogError($"[{nameof(PlayerMovement)}] Missing Rigidbody reference on {gameObject.name}. Please assign it in the Inspector.", this);
            enabled = false;
            return;
        }

        // Workflow Bước 2: Kiểm tra cấu hình vật lý 3D Top-Down trên mặt phẳng XZ (không tự sửa, chỉ cảnh báo)
        if (_rb.useGravity)
        {
            Debug.LogWarning($"[{nameof(PlayerMovement)}] Use Gravity on {gameObject.name}'s Rigidbody should be disabled for a Top-Down XZ game.", this);
        }
    }
}
```

## 5\. Naming Conventions\, Folder Structure & Comments

* **Code Identifiers (English):** All `class`, `struct`, `enum`, `method`, variable, file, folder, and event names must be in clear English:
    * `PascalCase`: Classes, Structs, Enums, Methods, Public Properties.
    * `_camelCase`: `private` and `[SerializeField] private` fields.
    * `camelCase`: Method parameters and local variables.
* **Code Comments (Vietnamese — Mandatory):**
    * All comments inside scripts **must be written in clear Vietnamese**.
    * **Must document every step of the logic workflow** (e.g., `// Bước 1: Nhận vector di chuyển từ Input System`, `// Bước 2: Tính toán vận tốc mục tiêu trên mặt phẳng XZ`, `// Bước 3: Áp dụng vận tốc vào Rigidbody`) so the execution flow is immediately clear.
* **Folder Structure:**
    * `Assets/Art/` — Curated and configured visual assets for the game, organized by biome (`RungCoThu/`, `SaMacTroTan/`, `DamLaySuongMu/`, `PheTichBangGia/`, `ThaoNguyen/`).
    * `Assets/OtherAssets/` — Raw external asset packs (unfiltered/unconfigured).
    * `Assets/Plugins/` — Third-party libraries and plugins.
    * `Assets/Scenes/` — Game scenes.
    * `Assets/Settings/` — Input Actions, Cinemachine, and URP settings.
    * `Assets/_Project/Animations/` — Animation Clips and Animator Controllers (organized by group, e.g., `Enemies/<Biome>/<Monster>/`).
    * `Assets/_Project/Editor/` — Editor Tools and Custom Inspectors.
    * `Assets/_Project/Materials/` — Shared project materials.
    * `Assets/_Project/Palettes/` — Tile Palettes and Rule Tiles for maps.
    * `Assets/_Project/Prefabs/` — Pre-configured Prefabs (e.g., `Enemies/<Biome>/`).
    * `Assets/_Project/Scripts/` — C# source code grouped by feature (`Enemies/`, `Tiles/`, `Player/`, `Survival/`, `Inventory/`, `Combat/`, `UI/`, `Core/`).
    * `Assets/_Project/Shaders/` — Custom Shaders.
    * `Assets/_Project/ScriptableObjects/` — Static config data (items, enemy stats, character stats, biome configs).

## 6\. AI Agent Execution Workflow

1. **Inspect First:** Before writing or modifying code, inspect existing scripts, prefabs, and folder structure to match current project conventions.
2. **Scoped Changes Only:** Keep changes focused on the requested task. Do not refactor unrelated working code unless explicitly asked.
3. **No Hallucinated Setup:** Never assume Scene names, Input Action names, Tags, Layers, or Inspector field setups without verifying them in the repository first.
4. **Post-Edit Inspector Checklist:** Because scripts do not use `GetComponent` or auto-configure settings, after creating or updating any script with `[SerializeField]` fields, **always list the exact manual Inspector setup steps** (target GameObject, references to drag-and-drop, required Collider/Rigidbody settings) and how to verify in Play Mode.
5. Always read and follow docs/CHAT\_STYLE.md for response formatting and workflow planning.