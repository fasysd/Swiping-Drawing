# Game Design Document (GDD) — Gameplay Scene

> **Phạm vi tài liệu:** Chỉ đặc tả các hệ thống, cơ chế, công thức và luồng vận hành bên trong **giai đoạn trận đấu (`Gameplay Scene`)**. Các hệ thống ngoài trận (Main Menu, Meta-progression, Shop, Save/Load...) sẽ được bổ sung ở các tài liệu riêng sau này.
>
> **Thể loại:** 2.5D Top-Down Survival (Survive-like — Sprite 2D trong không gian 3D trên mặt phẳng `XZ`)  
> **Nền tảng:** PC (Windows)  
> **Engine:** Unity 6.6

---

## 1. Tổng quan & Vòng lặp trận đấu (Core Loop)

Người chơi điều khiển một nhân vật duy nhất di chuyển liên tục trên mặt phẳng `XZ` trong đấu trường 2.5D Top-Down. Quái vật liên tục xuất hiện và tấn công nhân vật với cấp độ tăng dần theo tiến trình trận đấu. Mục tiêu của người chơi là sống sót càng lâu càng tốt và tiêu diệt tối đa số lượng quái vật.

```mermaid
flowchart LR
    A["Bắt đầu trận đấu<br/>(Lv 1)"] --> B["Di chuyển & Chiến đấu<br/>(Vuốt + Vẽ kỹ năng)"]
    B --> C["Tiêu diệt Quái vật<br/>(Thường / Tinh nhuệ)"]
    C --> D["Nhận EXP & Tăng cấp<br/>(+1 lượt chọn thẻ mỗi cấp)"]
    D --> E{"Lượt chọn thẻ<br/>(PendingPicks)?"}
    E -- ">= 8 (Ép mở)" --> F["Tạm dừng trận<br/>Mở UI Chọn Thẻ (Tiêu >= 1 lượt mới được đóng)"]
    E -- "1..7 (Chủ động mở)<br/>(>= 5 bật cảnh báo nổi bật)" --> B
    F --> B
    B --> G{"HP <= 0?"}
    G -- "Có" --> H["Kết thúc trận<br/>(Game Over)"]
```

### Trạng thái trận đấu (Match States)

| Trạng thái | Mô tả |
| :--- | :--- |
| `Playing` | Trận đấu diễn ra bình thường: nhân vật di chuyển/tấn công, quái sinh ra và tấn công, hồi HP/Mực và đếm thời gian hồi chiêu. |
| `BuffSelection` | Kích hoạt khi người chơi chủ động mở (khi `PendingPicks >= 1`) hoặc bị hệ thống ép mở (khi `PendingPicks >= 8`). Tạm dừng thời gian trận đấu (`Time.timeScale = 0`), hiển thị 3 thẻ ngẫu nhiên và nút Làm mới; chỉ cho đóng sau khi đã tiêu ít nhất `1` lượt chọn. |
| `Paused` | Người chơi chủ động tạm dừng trận đấu. |
| `GameOver` | Kích hoạt khi `Current HP <= 0`. Dừng trận đấu và hiển thị màn hình tổng kết. |

---

## 2. Cơ chế Điều khiển & Chiến đấu

Người chơi sử dụng bàn phím để di chuyển và chuột để thực hiện **2 kiểu tấn công hoàn toàn thủ công**: **Vuốt (Slash)** và **Vẽ (Draw)**.

### 2.1. Di chuyển (Movement)
- Điều khiển 8 hướng trên **mặt phẳng `XZ`** trong không gian 3D (bằng Unity Input System: WASD / Phím mũi tên; sử dụng `Rigidbody` với `useGravity = false` và khóa trục `Y`).
- Tốc độ di chuyển cơ bản: **`350 px/s`** (không tăng theo cấp).
  - *Lưu ý quy đổi trong Unity:* Tốc độ theo Unity Units trên mặt phẳng `XZ` tính theo `Pixels Per Unit (PPU)` của dự án: `MoveSpeed_Units = 350 / PPU` (ví dụ với `PPU = 100`, tốc độ là `3.5 units/s`).

### 2.2. Kiểu tấn công 1: Vuốt (Manual Slash — Chuột trái)
- **Cơ chế:** Giống lối chơi chém hoa quả — người chơi giữ và kéo chuột trái để tạo đường chém trực tiếp (chiếu từ con trỏ chuột xuống mặt phẳng `XZ` trong World Space); vuốt đến đâu gây sát thương đến đó.
- **Chế độ Chém liên tục (AutoSlash — Double Click chuột trái):**
  - Nhấp đúp (Double Click) chuột trái để bật chế độ chém thường liên tục theo con trỏ mà không cần giữ chuột trái; nhấp đúp lại để tắt.
  - Trong lúc giữ chuột phải để **Vẽ kỹ năng**, chém thường sẽ tự động tạm tắt; ngay khi kết thúc vẽ, nếu trước đó đang ở chế độ `AutoSlash` thì hệ thống tự động khôi phục lại chém thường liên tục.
- **Điều kiện gây sát thương:**
  - Đường chém sử dụng 3D `Collider` (dạng Trigger) di chuyển theo vị trí chiếu của con trỏ trên mặt phẳng `XZ`.
  - Sát thương **chỉ được kích hoạt khi vùng chém đi vào hitbox của mục tiêu** thông qua callback `OnTriggerEnter` (không dùng `Physics.Overlap*`). Mỗi lần vùng chém đi ra rồi đi vào lại hitbox mục tiêu sẽ tiếp tục kích hoạt `OnTriggerEnter` bình thường (không chặn trùng lặp theo nhát giữ chuột).

### 2.3. Kiểu tấn công 2: Vẽ (Manual Draw & Gesture Skill — Chuột phải)

Người chơi giữ chuột phải để vẽ một nét liền trên màn hình nhằm thi triển kỹ năng tương ứng với hình vẽ.

#### Luồng xử lý chi tiết khi Vẽ

```mermaid
flowchart TD
    S1["1. Nhấn giữ chuột phải<br/>Bắt đầu trạng thái Vẽ"] --> S2["2. Tạm dừng game (Time.timeScale = 0)<br/>& Tạm dừng hồi Mực (Ink Regen = 0)"]
    S2 --> S3["3. Di chuyển chuột<br/>Tiêu hao Mực theo độ dài nét vẽ"]
    S3 --> S4{"Khoảng cách từ con trỏ đến<br/>điểm neo cuối >= Ngưỡng?"}
    S4 -- "Có" --> S5["Cập nhật thêm điểm neo mới"]
    S4 -- "Không" --> S6["Giữ nguyên danh sách điểm neo"]
    S5 --> S7{"Thả chuột phải<br/>HOẶC Mực hiện tại <= 0?"}
    S6 --> S7
    S7 -- "Chưa" --> S3
    S7 -- "Rồi" --> S8["4. Kết thúc Vẽ, khôi phục thời gian game<br/>& Bật lại hồi Mực"]
    S8 --> S9["5. Phân tích nét vẽ bằng thuật toán $1<br/>Lọc hình khớp có độ chính xác >= 75%<br/>& đúng quy tắc đóng/mở"]
    S9 --> S10["6. Duyệt danh sách kỹ năng phù hợp<br/>(Đã mở khóa + Không đang hồi chiêu)"]
    S10 --> S11{"Tìm thấy kỹ năng phù hợp?"}
    S11 -- "Có" --> S12["7. Sinh GameObject kỹ năng tại World Space<br/>với vị trí & kích cỡ (clamp Min..Max)<br/>Đặt Cooldown & Kết thúc"]
    S11 -- "Không" --> S13["Không thi triển kỹ năng<br/>Hoàn lại 50% lượng mực đã tiêu thụ"]
```

#### Các quy tắc chi tiết của cơ chế Vẽ
1. **Tạm dừng trận đấu, Tiêu hao & Hoàn Mực (Pause & Ink):**
   - Trong suốt quá trình đang vẽ (từ lúc nhấn giữ chuột phải cho đến khi thả tay hoặc cạn mực), **thời gian trận đấu tạm dừng (`Time.timeScale = 0`)**: nhân vật, quái vật, bộ đếm thời gian và hồi chiêu đều đứng yên, đồng thời cơ chế **tự động hồi mực tạm dừng hoàn toàn**.
   - Vẽ đến đâu tiêu hao mực đến đó (tốc độ tiêu hao theo khoảng cách vẽ cấu hình trong Inspector).
   - Ngay khi kết thúc vẽ (do thả tay hoặc cạn mực), thời gian trận đấu và cơ chế hồi mực hoạt động trở lại.
   - Khi tổng kết hình vẽ mà **không có kỹ năng nào phù hợp được thi triển** (nét vẽ quá ngắn, không khớp hình `< 75%`, hoặc kỹ năng chưa mở khóa / đang hồi chiêu), hệ thống **hoàn lại 50% lượng mực thực tế đã tiêu thụ** trong nét vẽ đó (`_failedDrawInkRefundRatio = 0.5`). Nếu hủy vẽ giữa chừng do trận đấu chuyển sang `Paused`, `BuffSelection` hoặc `GameOver`, nét vẽ bị hủy và không tính hoàn mực.
2. **Lấy mẫu điểm neo (Anchor Point Sampling):**
   - Nét vẽ là một đường **liên tục duy nhất** (single continuous stroke).
   - Chỉ thêm điểm neo mới vào danh sách khi ngòi bút di chuyển cách điểm neo mới nhất một khoảng tối thiểu (`MinAnchorDistance`) để giảm nhiễu và tối ưu hiệu năng cho thuật toán nhận diện.
3. **Quy tắc điểm đầu & điểm cuối (Open / Closed Shape):**
   - Tùy vào loại hình vẽ cho phép của từng kỹ năng mà quy định điểm đầu và điểm cuối có cần nằm gần nhau hay không (ví dụ: hình tròn, ngôi sao yêu cầu khép kín; tia sét, đường thẳng, chữ V cho phép hở).
4. **Nhận diện hình vẽ & Chọn kỹ năng:**
   - Sử dụng thuật toán **`$1` Unistroke Recognizer** để phân tích danh sách điểm neo.
   - Chỉ chấp nhận các hình mẫu có độ chính xác **`>= 75%`**.
   - Từ các hình vẽ phù hợp, duyệt danh sách kỹ năng của nhân vật theo điều kiện:
     - Kỹ năng **đã được mở khóa**.
     - Kỹ năng **không trong thời gian hồi chiêu** (`CooldownRemaining <= 0`).
   - Chọn kỹ năng hợp lệ đầu tiên để thi triển và kết thúc quá trình duyệt. Nếu không có kỹ năng nào thỏa điều kiện thì không thi triển gì.
5. **Sinh GameObject kỹ năng theo Vị trí & Kích cỡ World Space:**
   - Khi thi triển, hệ thống tạo ra một `GameObject` thực thi logic của kỹ năng tại **đúng vị trí (tâm hình vẽ)** và **đúng kích cỡ** mà người chơi đã vẽ trong World Space (ví dụ: vẽ ngôi sao to/nhỏ ở vị trí nào thì kỹ năng ngôi sao xuất hiện to/nhỏ tương ứng ngay tại vị trí đó).
   - **Giới hạn kích cỡ:** Kích cỡ thực tế được giới hạn trong khoảng `[MinSize, MaxSize]` (cấu hình theo Inspector / `ScriptableObject`).
   - **Tỉ lệ sát thương theo kích cỡ (`Scale_Bonus`):** Hình vẽ càng lớn, sát thương kỹ năng càng cao, tuyến tính theo kích cỡ sau khi giới hạn, với mức cộng thêm tối đa là **`+30%`** (`Scale_Bonus = 1.30`):
     $$t = \text{clamp}\left(\frac{\text{DrawnSize} - \text{MinSize}}{\text{MaxSize} - \text{MinSize}}, 0, 1\right)$$
     $$\text{Scale\_Bonus} = 1.0 + 0.30 \times t$$
   - **Truyền cấp độ kỹ năng khi khởi tạo:** Khi sinh `GameObject` kỹ năng, hệ thống truyền vào **số lượng thẻ hiện có của kỹ năng đó (`cardCount`: `1..5`)** để bản thân `GameObject` kỹ năng tự xử lý toàn bộ logic thay đổi sức mạnh và hiệu ứng theo cấp độ.

### 2.4. Danh sách 5 Kỹ năng Vẽ (Giai đoạn hiện tại)

Giai đoạn hiện tại gồm **5 hình vẽ**, sắp xếp theo **độ khó tăng dần → sức mạnh và thời gian hồi chiêu tăng dần**. Tất cả kỹ năng đều sử dụng 3D `Collider` (Trigger) trên mặt phẳng `XZ` theo kích cỡ hình vẽ để phát hiện mục tiêu (`OnTriggerEnter` / `OnTriggerExit`).

| Độ khó | Hình vẽ | Đóng / Mở | Tên kỹ năng | Cooldown gốc | Hệ số kỹ năng tham chiếu (`Skill_Coeff`) | Cơ chế chính & Nâng cấp theo số thẻ (`1 → 5`) |
| :---: | :--- | :---: | :--- | :---: | :---: | :--- |
| **1 (Dễ nhất)** | **Tròn (`Circle`)** | Khép kín | **Vòng Hộ Thân (Ink Ward)** | `4s` | `0.80 → 1.20` | Tạo xung kích hình tròn tại vị trí vẽ: gây sát thương nhẹ, đẩy lùi nhẹ quái xung quanh và **cộng điểm Khiên** vào bể Khiên dùng chung.<br/>*Theo số thẻ (`1→5`):* Tăng `Skill_Coeff`, tăng lực đẩy lùi và lượng Khiên nhận được; ở thẻ `5` tăng thêm phạm vi đẩy lùi. |
| **2 (Dễ – TB)** | **Tam Giác (`Triangle`)** | Khép kín | **Tam Giác Trảm (Tri-Blade Seal)** | `6s` | `1.20 → 1.80` *(tổng các đợt)* | Triệu hồi ấn tam giác xoay tròn tại vùng vẽ trong thời gian ngắn, gây sát thương **đa nhịp** (2–3 đợt chém) lên quái trong vùng.<br/>*Theo số thẻ (`1→5`):* Tăng số đợt chém và sát thương mỗi đợt; ở thẻ `5` cộng thêm tỉ lệ chí mạng riêng cho kỹ năng. |
| **3 (Trung bình)** | **Chữ Z (`Z-Shape`)** | Hở | **Lôi Ấn Z (Thunderstrike Z)** | `8s` | `1.60 → 2.40` | Giáng sét nổ dọc theo vùng hình chữ Z, gây sát thương bùng nổ cao kèm **Làm choáng (Stun)** quái trúng đòn trong thời gian ngắn.<br/>*Theo số thẻ (`1→5`):* Tăng `Skill_Coeff` và thời gian choáng; từ thẻ `3+` kích hoạt thêm 1 đợt sét dư chấn (aftershock) sau độ trễ ngắn. |
| **4 (Khó)** | **Ngôi Sao (`Star`)** | Khép kín | **Tinh Trận Hủy Diệt (Astral Starfall)** | `12s` | `2.20 → 3.20` *(tổng)* | Khắc ấn ngôi sao 5 cánh làm chậm quái bên trong vùng vẽ, kích nổ liên hoàn theo các đỉnh sao rồi kết thúc bằng vụ nổ lớn.<br/>*Theo số thẻ (`1→5`):* Tăng số đợt nổ sao, tăng tỉ lệ làm chậm và tăng mạnh sát thương vụ nổ cuối. |
| **5 (Khó nhất)** | **Ký tự `&` (`Ampersand`)** | Hở | **Xoáy Mực Hỗn Nguyên (Ink Singularity)** | `16s` | `3.00 → 4.50` *(tổng)* | Tạo hố đen mực tồn tại vài giây tại vị trí vẽ: **hút liên tục quái** trong vùng về tâm, gây sát thương theo từng nhịp và kết thúc bằng vụ nổ cực đại.<br/>*Theo số thẻ (`1→5`):* Tăng thời gian tồn tại, lực hút, sát thương theo nhịp và vụ nổ kết liễu; ở thẻ `5` bỏ qua một phần Giáp của mục tiêu. |

*(Ghi chú: Giá trị cụ thể của `Skill_Coeff`, thời gian tồn tại, lượng Khiên, thời gian Stun và giới hạn `MinSize` / `MaxSize` của từng kỹ năng sẽ cấu hình qua `ScriptableObject` để tinh chỉnh trong Inspector khi cân bằng game.)*

---

## 3. Hệ thống Chỉ số Nhân vật, EXP & Thẻ Buff

### 3.1. Bảng Chỉ số Nhân vật

| Chỉ số (Stat) | Giá trị Level 1 | Mức tăng trưởng / Cấp | Tham chiếu Level 100 | Ghi chú |
| :--- | :---: | :---: | :---: | :--- |
| **Máu tối đa (Max HP)** | `100` | `+5 / cấp` | `595` | |
| **Hồi máu (HP Regen)** | `0.5 / giây` | `+0.05 / giây / cấp` | `5.45 / giây` | Hồi liên tục trong `Playing` |
| **Giáp (Armor)** | `0` | `+0.5 / cấp` | `49` | Làm tròn xuống (`floor`) |
| **Tốc độ di chuyển (Move Speed)** | `350 px/s` | `0 / cấp` | `350 px/s` | Không tăng theo cấp (tăng qua Buff nếu có) |
| **Tấn công (ATK)** | `20` | `+1.5 / cấp` | `168.5` | |
| **Tỉ lệ chí mạng (Crit Chance)** | `5%` | `+0.2% / cấp` | `24.8%` | |
| **Sát thương chí mạng (Crit Damage)** | `150%` | `0 / cấp` | `150%` | Chỉ tăng qua Thẻ Buff |
| **Mực tối đa (Max Ink)** | `100` | `+1.5 / cấp` | `248.5` | |
| **Tốc độ hồi mực (Ink Regen)** | `10 / giây` | `+0.25 / giây / cấp` | `34.75 / giây` | Tạm dừng trong khi đang Vẽ |
| **Sát thương kỹ năng (Skill Power)** | `100%` | `+1.5% / cấp` | `248.5%` | Hệ số nhân sát thương cho kỹ năng Vẽ |
| **Giảm hồi chiêu (CDR)** | `0%` | `0 / cấp` | `0%` (tối đa `50%`) | Chỉ tăng qua Thẻ Buff, trần cứng `50%` |

*Công thức chỉ số tổng quát ở cấp độ `Lv` (trước khi cộng Buff):*
$$\text{Stat}(\text{Lv}) = \text{Base}_{\text{Lv1}} + \text{Growth} \times (\text{Lv} - 1)$$
*(Với Giáp: áp dụng `floor` sau khi tính.)*

### 3.2. Công thức EXP & Lên cấp

Lượng EXP cần thiết để tăng từ cấp `Lv` lên cấp `Lv + 1`:

$$\text{EXP\_next}(\text{Lv}) = \lfloor 40 + 14 \times (\text{Lv} - 1) + 0.12 \times (\text{Lv} - 1)^2 \rfloor$$

*Bảng tham chiếu một số mốc cấp độ:*

| Cấp hiện tại (`Lv`) | EXP cần lên cấp tiếp theo (`EXP_next`) |
| :---: | :---: |
| `1 → 2` | `40` |
| `5 → 6` | `97` |
| `10 → 11` | `175` |
| `20 → 21` | `349` |
| `50 → 51` | `1,014` |
| `100 → 101` | `2,602` |

- Khi `Current EXP >= EXP_next(Lv)`: trừ đi `EXP_next(Lv)`, tăng `Lv + 1`, giữ nguyên phần EXP dư cho cấp tiếp theo (hỗ trợ lên nhiều cấp liên tiếp nếu lượng EXP nhận được lớn).

### 3.3. Hệ thống Thẻ Buff & Làm mới (Buff Cards & Reroll)

#### Cơ chế Tích lũy & Mở giao diện Chọn Thẻ
- **Nhận lượt theo từng cấp:** Mỗi khi tăng **1 cấp độ** (`Lv 2, 3, 4...`), người chơi nhận **`+1` lượt chọn thẻ** (`PendingPicks += 1`), **không** tự bật màn hình chọn thẻ ngay ở các cấp đầu để tránh làm gián đoạn trải nghiệm chơi.
- **Các ngưỡng trạng thái của `PendingPicks`:**
  - `PendingPicks >= 1`: Người chơi có thể chủ động mở giao diện chọn thẻ bất kỳ lúc nào (tạm dừng trận đấu ở trạng thái `BuffSelection`).
  - `PendingPicks >= 5`: HUD kích hoạt **hiệu ứng nổi bật** (nhấp nháy / phát sáng / rung badge) để thông báo nhắc người chơi mở chọn thẻ.
  - `PendingPicks >= 8`: Hệ thống **ép tự động mở** giao diện chọn thẻ.
- **Điều kiện đóng giao diện & Chống lạm dụng:**
  - Trong một phiên mở giao diện chọn thẻ, người chơi có thể chọn liên tiếp cho đến khi hết lượt (`PendingPicks == 0`), hoặc đóng giao diện sớm — nhưng **bắt buộc phải tiêu ít nhất 1 lượt chọn mới được phép đóng** (nếu đang ở trạng thái ép mở, cần tiêu đủ để `PendingPicks < 8` tránh tự mở lại ngay).
  - Bộ 3 thẻ hiện tại của lượt chưa chọn được **giữ nguyên** nếu người chơi đóng rồi mở lại, chỉ đổi khi chọn xong 1 thẻ hoặc bấm **Làm mới**.

#### Cơ chế Làm mới thẻ (Reroll)
- Mỗi trận đấu khởi đầu với **5 lần làm mới thẻ** (`RemainingRerolls = 5`).
- Bấm Làm mới sẽ tiêu `1` lượt làm mới và tạo lại 3 thẻ ngẫu nhiên mới khác nhau cho lượt chọn hiện tại. Nút Làm mới bị khóa khi `RemainingRerolls <= 0`.
- Có thể gia tăng tổng lượt làm mới trong trận thông qua **Thẻ Tiện Ích (`+3` làm mới)**.

#### Tỉ lệ xuất hiện theo 2 tầng (Category → Uniform)
1. **Tầng 1 — Chọn Loại Thẻ theo xác suất:**
   - **Thẻ Chỉ Số (Stat Card):** **`75%`**
   - **Thẻ Kỹ Năng (Skill Card):** **`20%`**
   - **Thẻ Tiện Ích (`+3` Làm mới):** **`5%`**
   - *Quy tắc dự phòng (Fallback):* Nếu loại thẻ vừa quay đã hết thẻ hợp lệ (ví dụ cả 5 kỹ năng đã đạt `5/5`, hoặc các thẻ còn lại đã nằm trong các ô trước đó của cùng 1 lượt hiển thị 3 thẻ), xác suất tự động phân bổ lại tỉ lệ thuận cho các loại thẻ còn hợp lệ.
2. **Tầng 2 — Chọn Thẻ cụ thể bên trong Loại (Trọng số đồng đều tuyệt đối):**
   - Mọi thẻ hợp lệ trong cùng một loại có **xác suất xuất hiện bằng nhau (`1 / N`)**, không phụ thuộc số lượt nhận còn lại (thẻ kỹ năng còn `1` lần chọn có tỉ lệ xuất hiện ngang bằng thẻ còn `5` lần chọn).
   - 3 thẻ hiển thị trong cùng một lượt luôn **khác nhau hoàn toàn**.

#### Chi tiết 3 Loại Thẻ Buff
1. **Thẻ Tăng Chỉ Số (Stat Card — `75%`):**
   - **Giới hạn nhận:** **Không giới hạn** số lần nhận *(riêng thẻ `CDR` tự loại khỏi bể khi đạt trần `50%`, và thẻ `Crit Chance` tự loại khỏi bể khi đạt `100%`)*.
   - **Cơ chế:** Tăng chỉ số theo **giá trị cố định**; mỗi chỉ số trong 11 chỉ số nhân vật là **1 loại thẻ riêng biệt**.

   | Thẻ Chỉ Số | Giá trị gốc (Lv 1) | Tăng / Cấp | Giá trị cộng / Thẻ | Ghi chú cân bằng |
   | :--- | :---: | :---: | :---: | :--- |
   | **Máu tối đa (Max HP)** | `100` | `+5` | **`+25`** | Đồng thời cộng `+25` HP hiện tại khi nhận. |
   | **Hồi máu (HP Regen)** | `0.5 / s` | `+0.05 / s` | **`+0.4 / s`** | |
   | **Giáp (Armor)** | `0` | `+0.5` | **`+4`** | Tăng mượt theo đường cong DR trần `75%`. |
   | **Tốc độ di chuyển (Move Speed)** | `350 px/s` | `0` | **`+15 px/s`** | ~`+4.3%` tốc độ gốc mỗi thẻ. |
   | **Tấn công (ATK)** | `20` | `+1.5` | **`+5`** | |
   | **Tỉ lệ chí mạng (Crit Chance)** | `5%` | `+0.2%` | **`+4%`** | Loại khỏi bể khi đạt `100%`. |
   | **Sát thương chí mạng (Crit Damage)** | `150%` | `0` | **`+15%`** | Chỉ tăng qua Thẻ Buff. |
   | **Mực tối đa (Max Ink)** | `100` | `+1.5` | **`+20`** | |
   | **Tốc độ hồi mực (Ink Regen)** | `10 / s` | `+0.25 / s` | **`+2.5 / s`** | |
   | **Sát thương kỹ năng (Skill Power)** | `100%` | `+1.5%` | **`+10%`** | |
   | **Giảm hồi chiêu (CDR)** | `0%` | `0` | **`+5%`** | Tối đa `10` thẻ đạt trần `50%`, sau đó loại khỏi bể. |

2. **Thẻ Kỹ Năng (Skill Card — `20%`):**
   - **Giới hạn nhận:** Tối đa **5 thẻ cho mỗi kỹ năng** (tương ứng cấp `1 → 5`). Đạt `5/5` sẽ tự động loại khỏi bể rút.
   - **Mở khóa & Nâng cấp:** Sở hữu `>= 1` thẻ sẽ mở khóa kỹ năng tương ứng; nhận thêm thẻ sẽ tăng cấp kỹ năng.
   - **Tự xử lý theo cấp độ:** Khi sinh `GameObject` kỹ năng trong World Space, hệ thống truyền trực tiếp `cardCount` (`1..5`) vào `GameObject` đó để tự xử lý thông số và hành vi theo cấp độ.
3. **Thẻ Tiện Ích — Làm Mới (Utility Card — `5%`):**
   - **Giới hạn nhận:** **Không giới hạn** số lần nhận.
   - **Hiệu quả:** Cộng **`+3` lượt làm mới thẻ** vào `RemainingRerolls` trong trận đấu hiện tại.

---

## 4. Hệ thống Quái vật (Enemies)

Quái vật liên tục xuất hiện và tấn công người chơi, với cấp độ (`Lv_enemy`) tăng dần theo tiến trình trận đấu.

### 4.1. Phân loại & Phần thưởng EXP

| Loại quái | Mô tả | Công thức EXP khi tiêu diệt |
| :--- | :--- | :--- |
| **Quái thường (Normal)** | Xuất hiện số lượng lớn, tạo áp lực liên tục | $\text{EXP\_normal} = 6 + 1.2 \times (\text{Lv\_enemy} - 1)$ |
| **Quái tinh nhuệ (Elite)** | Mạnh hơn, thưởng lớn | $\text{EXP\_elite} = 5 \times \text{EXP\_normal}$ |

### 4.2. Công thức Chỉ số Quái vật theo Cấp độ

$$\text{HP\_enemy} = \text{HP\_base} \times \left(1 + 0.065 \times (\text{Lv\_enemy} - 1)\right)$$

$$\text{ATK\_enemy} = \text{ATK\_base} \times \left(1 + 0.045 \times (\text{Lv\_enemy} - 1)\right)$$

$$\text{Armor\_enemy} = \text{Armor\_base} + \lfloor 0.45 \times (\text{Lv\_enemy} - 1) \rfloor$$

### 4.3. Danh sách 8 Quái vật Thường (Giai đoạn hiện tại)

Nguồn asset sprite nằm tại `Assets/_Sprites/Monsters/`. Mỗi loại quái cấu hình bằng một `EnemyBaseStatsSO` (`ScriptableObject`) riêng; chỉ số gốc (`HP_base`, `ATK_base`, `Armor_base`, `MoveSpeed`) sẽ tiếp tục tinh chỉnh theo thực tế cân bằng.

| Tên Quái | Phân loại | Nhóm tấn công | Di chuyển (Tạm thời) | Hành vi tấn công |
| :--- | :---: | :---: | :--- | :--- |
| **KappaGreen** | Thường | **Cận chiến (Melee)** | Di chuyển thẳng về phía mục tiêu trên `XZ` *(chưa có tìm đường)* | Khi mục tiêu nằm trong phạm vi nhỏ xung quanh: lao nhanh thẳng vào vị trí mục tiêu (Procedural Attack) → gây sát thương `Damage_taken` → rụt về vị trí cũ. |
| **KappaRed** | Thường | **Cận chiến (Melee)** | Di chuyển thẳng về phía mục tiêu trên `XZ` | Giống `KappaGreen` (lao cận chiến thẳng vào mục tiêu → gây sát thương → rụt về). |
| **Larva** | Thường | **Cận chiến (Melee)** | Di chuyển thẳng về phía mục tiêu trên `XZ` | Lao cận chiến thẳng vào mục tiêu → gây sát thương → rụt về. |
| **Larva2** | Thường | **Cận chiến (Melee)** | Di chuyển thẳng về phía mục tiêu trên `XZ` | Lao cận chiến thẳng vào mục tiêu → gây sát thương → rụt về. |
| **Mollusc** | Thường | **Cận chiến (Melee)** | Di chuyển thẳng về phía mục tiêu trên `XZ` | Lao cận chiến thẳng vào mục tiêu → gây sát thương → rụt về. |
| **Mollusc2** | Thường | **Cận chiến (Melee)** | Di chuyển thẳng về phía mục tiêu trên `XZ` | Lao cận chiến thẳng vào mục tiêu → gây sát thương → rụt về. |
| **LanternGreen** | Thường | **Tầm xa (Ranged)** | Di chuyển thẳng về phía mục tiêu trên `XZ` | Khi mục tiêu trong phạm vi lớn **và không có vật cản giữa quái và mục tiêu**: lao nhẹ một đoạn ngắn về hướng mục tiêu → bắn 1 viên đạn bay thẳng về phía mục tiêu (không truy đuổi; tự hủy khi chạm mục tiêu, chạm vật cản hoặc quá thời gian tồn tại) → rụt về vị trí cũ. |
| **LanternRed** | Thường | **Tầm xa (Ranged)** | Di chuyển thẳng về phía mục tiêu trên `XZ` | Giống `LanternGreen` (kiểm tra không vật cản → lao ngắn → bắn đạn bay thẳng không truy đuổi → rụt về). |

#### Quy chuẩn Animation Quái vật Thường
- **Run (4 frame / hướng):** Tách từ spritesheet theo thứ tự từ trên xuống dưới, từ trái sang phải (`Down`, `Up`, `Left`, `Right` — tổng `16 sprite`).
- **Idle (1 frame / hướng):** Không có animation Idle riêng; lấy **sprite đầu tiên của từng hướng Run** làm Idle tương ứng (`Idle_Down`, `Idle_Up`, `Idle_Left`, `Idle_Right`).
- **Attack (Procedural bằng code):** Không dùng frame sprite; mô phỏng cú đánh bằng chuyển động **lao nhanh tới một điểm đích trên `XZ` rồi rụt lại về vị trí cũ** (Cận chiến: điểm đích là mục tiêu; Tầm xa: điểm đích cách quái một đoạn ngắn theo hướng mục tiêu).

---

## 5. Công thức Sát thương, Giáp & Khiên

### 5.1. Hệ số Chênh lệch Cấp độ (`M_level`)

Điều chỉnh hiệu quả giáp khi có chênh lệch cấp độ giữa bên tấn công (`Lv_attacker`) và bên phòng thủ (`Lv_target`). Hệ số đạt giới hạn trần/sàn khi chênh lệch khoảng 15–20 cấp:

$$M_{\text{level}} = \text{clamp}\left(1 - 0.03 \times (\text{Lv\_attacker} - \text{Lv\_target}),\; 0.40,\; 1.80\right)$$

- Bên tấn công cấp **cao hơn** mục tiêu → `M_level` giảm (tối thiểu `0.40`) → giáp mục tiêu giảm hiệu quả.
- Bên tấn công cấp **thấp hơn** mục tiêu → `M_level` tăng (tối đa `1.80`) → giáp mục tiêu tăng hiệu quả.

### 5.2. Giáp hiệu dụng & Tỉ lệ Giảm sát thương (`DR`)

$$\text{Armor\_effective} = \text{Armor\_target} \times M_{\text{level}}$$

$$\text{DR} = \min\left(0.75,\; \frac{\text{Armor\_effective}}{\text{Armor\_effective} + 80}\right)$$

*(Giảm sát thương tối đa từ Giáp là **75%**.)*

### 5.3. Công thức Sát thương Đầu ra & Đầu vào

1. **Sát thương Chém thường — Vuốt (Chuột trái):**
   $$\text{Damage\_slash} = \text{ATK} \times \text{Crit\_Multiplier} \times (1 - \text{DR\_enemy})$$
   - Trong đó: `Crit_Multiplier = Crit_Damage` (mặc định `1.5`) nếu kích hoạt chí mạng, ngược lại bằng `1.0`.

2. **Sát thương Kỹ năng — Vẽ (Chuột phải):**
   $$\text{Damage\_skill} = \text{ATK} \times \text{Skill\_Power} \times \text{Skill\_Coeff} \times \text{Scale\_Bonus} \times (1 - \text{DR\_enemy}) \times \text{Crit\_Multiplier}$$
   - Trong đó:
     - `Skill_Coeff`: Hệ số sức mạnh riêng của từng kỹ năng theo độ khó hình vẽ và số lượng thẻ hiện có (`1..5`), do bản thân `GameObject` kỹ năng tự xác định.
     - `Scale_Bonus`: Nằm trong khoảng `[1.00, 1.30]` tùy theo kích thước hình vẽ (tối đa `+30%`).

3. **Sát thương Quái gây lên Người chơi:**
   $$\text{Damage\_taken} = \max\left(1,\; \text{ATK\_enemy} \times (1 - \text{DR\_player})\right)$$
   - Đảm bảo mỗi đòn đánh trúng từ quái luôn gây tối thiểu `1` sát thương sau khi qua Giáp.

### 5.4. Cơ chế Khiên (Shield — 1 loại duy nhất: Khiên hấp thụ sát thương)
- **Tồn tại vĩnh viễn đến khi vỡ:** Khiên **không** tự suy giảm hay hết hạn theo thời gian (không có cơ chế decay/timeout).
- **Một bể giá trị duy nhất (Single Pool):** Không phân tách quyền sở hữu theo từng nguồn tạo khiên. Mọi nguồn cấp khiên đều cộng dồn vào cùng một giá trị `CurrentShield`.
- **Thứ tự trừ sát thương khi người chơi bị đánh:**
  1. Tính `Damage_taken` sau Giáp.
  2. Nếu `CurrentShield > 0`:
     - Trừ sát thương vào `CurrentShield` trước (`Absorbed = min(CurrentShield, Damage_taken)`).
     - `CurrentShield -= Absorbed`.
     - Phần sát thương dư (`Overflow = Damage_taken - Absorbed`) trừ tiếp vào `CurrentHP`.
  3. Ngoài ra, `CurrentShield` có thể bị xóa/tước bỏ bởi các cơ chế gameplay đặc thù (ví dụ hiệu ứng phá khiên của quái/kỹ năng nếu có).

---

## 6. Giao diện trong trận (Gameplay Scene HUD)

Các thành phần UI tối thiểu cần có trong `Gameplay Scene`:
- **Thanh Máu & Khiên (HP / Shield Bar):** Hiển thị `CurrentHP / MaxHP` và lớp phủ giá trị `CurrentShield` dùng chung.
- **Thanh Mực (Ink Bar):** Hiển thị `CurrentInk / MaxInk`, có dấu hiệu trực quan khi đang tạm dừng hồi mực lúc Vẽ.
- **Thanh Kinh nghiệm & Cấp độ (EXP Bar & Level):** Hiển thị `Lv` hiện tại và tiến độ `CurrentEXP / EXP_next`.
- **Thanh Kỹ năng Vẽ (Unlocked Skills):** Hiển thị biểu tượng hình vẽ của các kỹ năng đã mở khóa và trạng thái hồi chiêu (Cooldown).
- **Thông số trận đấu:** Thời gian sống sót, số lượng quái đã tiêu diệt.
- **Vẽ trực quan (Drawing Trail / Slash Trail):** Đường vệt vuốt chuột trái và nét mực vẽ chuột phải trên màn hình.
- **Nút mở Chọn Thẻ & Chỉ báo `PendingPicks`:** Hiển thị số lượt chọn thẻ đang tích lũy (`PendingPicks >= 1`); bật **hiệu ứng nổi bật cảnh báo** khi `PendingPicks >= 5`.
- **Popup Chọn Thẻ Buff:** Hiển thị 3 thẻ ngẫu nhiên, số lượt chọn còn lại, nút **Làm mới** kèm `RemainingRerolls`, và nút **Đóng** (chỉ mở khóa sau khi đã tiêu ít nhất 1 lượt trong phiên mở).
- **Màn hình Game Over:** Thống kê nhanh trận đấu và nút chơi lại.

---

## 7. Đồ họa 2.5D & Định hướng Kiến trúc Kỹ thuật (Unity 6.6)

Tuân thủ các quy ước trong [AGENTS.md](file:///f:/Leaning/Project/Swiping/AGENTS.md):
- **Đồ họa 2.5D (Sprite 2D trong không gian 3D — Mặt phẳng `XZ`):**
  - Mặt đất nằm trên mặt phẳng **`XZ`**; nhân vật, quái vật, cây cối, đá và vật thể môi trường là **Sprite 2D phẳng dựng vuông góc với mặt đất** theo trục `Y`.
  - Sử dụng **URP 3D Renderer** và shader hỗ trợ ánh sáng 3D cho Sprite (Alpha Clipping, `Cast Shadows`, `Receive Shadows`) để mang lại **đổ bóng động, ánh sáng, phản chiếu (Reflection)** như game 3D.
  - **Không cần sort render theo tọa độ Y:** Thứ tự che khuất giữa nhân vật, quái vật và vật cản được xử lý hoàn toàn tự động bằng **Depth Buffer (Z-Buffer)** của camera 3D.
- **Input & Camera:** Sử dụng **Unity Input System** cho di chuyển, chuột trái (Vuốt), chuột phải (Vẽ), phím tắt mở chọn thẻ và **Cinemachine** cho camera 3D theo dõi nhân vật / rung màn hình.
- **Va chạm & Vật lý 3D trên mặt phẳng `XZ`:** Dùng `Rigidbody` (`useGravity = false`, khóa trục `Y` & góc xoay) và 3D `Collider` với `OnTriggerEnter` / `OnTriggerExit` cho đường Vuốt, vùng ảnh hưởng Kỹ năng Vẽ và phát hiện va chạm; tuyệt đối không dùng `Physics.Overlap*`.
- **Tách biệt & Dữ liệu hóa (Modular & ScriptableObject):**
  - Mỗi kỹ năng Vẽ là một đối tượng/asset độc lập (`ScriptableObject` chứa mẫu hình `$1`, quy tắc đóng/mở, `MinSize`/`MaxSize`, cooldown, Prefab thực thi logic riêng nhận `cardCount`) — bộ thực thi kỹ năng chỉ làm việc qua abstraction, không gộp tất cả kỹ năng vào một manager khổng lồ.
  - Mỗi Thẻ Buff (Chỉ số / Kỹ năng / Tiện ích) và mỗi loại Quái vật đều cấu hình bằng `ScriptableObject` riêng để dễ thêm mới và cân bằng trong Inspector.
- **Cấu hình Inspector rõ ràng:** Không dùng `[RequireComponent]`, không tự động `GetComponent` hay tự sửa cấu hình trong code; mọi tham chiếu đều gán qua `[SerializeField]` và kiểm tra hợp lệ trong `Awake()`.

---

## 8. Danh sách hạng mục cần hoàn thiện sau (TBD)

- [ ] Chỉ số gốc cân bằng (`HP_base`, `ATK_base`, `Armor_base`, `MoveSpeed`) cho 8 Quái vật thường và thiết kế nhóm Quái tinh nhuệ.
- [ ] Hệ thống tìm đường (Pathfinding) nâng cao cho quái vật (hiện tạm thời di chuyển thẳng về phía mục tiêu).
- [ ] Luật tăng cấp độ quái (`Lv_enemy`) và đường cong sinh quái (Spawn Rate / Wave) theo thời gian trận đấu.
- [ ] Thông số chi tiết theo từng mốc thẻ (`1 → 5`) của 5 Kỹ năng Vẽ (hình mẫu `$1` chuẩn, `MinSize` / `MaxSize`, lượng Khiên, thời gian Stun, lực hút...).
- [ ] Thông số tiêu hao mực khi vẽ (`InkCostPerUnit`) và khoảng cách lấy mẫu điểm neo (`MinAnchorDistance`).
- [ ] Giá trị `Pixels Per Unit (PPU)` chuẩn của dự án để quy đổi `350 px/s` và góc nghiêng Camera 3D chuẩn cho phong cách 2.5D.
