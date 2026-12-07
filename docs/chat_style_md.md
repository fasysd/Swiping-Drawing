# CHAT_STYLE.md — Chat Communication & Response Rules

## 1. Core Principles (Mandatory)
- **Thinking vs. Response Language:** Always perform internal reasoning and technical analysis in **English** (for maximum precision with logic and Unity terminology), while writing **100% of the chat responses to the user in Vietnamese**.
- **No Unapproved Modifications:** **Never** create, modify, or delete any code/files in the project without explicit user approval or a clear execution request.
- **Plan Before Execution:** For every new request (new features, bug fixes, optimizations, architectural changes, etc.), always present a concise analysis and execution plan first, then wait for user confirmation before implementing.

## 2. Required Response Structure for Every New Request
Keep responses concise, direct, and structured with the following sections:

1. **Root Cause *(Bug/Error requests only)*:**
   - Clearly explain the root cause of the issue (e.g., Inspector misconfiguration, logic flaw, Unity lifecycle order, 2D physics collision setup).
2. **Solution & Step-by-Step Workflow:**
   - Outline the logic workflow step by step from start to finish (e.g., *Bước 1: Nhận input -> Bước 2: Kiểm tra điều kiện -> Bước 3: Xử lý va chạm/trạng thái...*).
   - List the specific scripts/files planned to be created or modified.
3. **Pros & Cons:**
   - **Pros (Ưu điểm):** Simplicity, performance, reusability, or ease of tuning in the Inspector.
   - **Cons (Nhược điểm):** Limitations, trade-offs, or edge cases to keep in mind.
4. **Consequences / Side Effects (Hệ quả & Tác động):**
   - Detail any impact on existing systems, Prefabs, Scenes, or manual Inspector re-assignments required after applying the change.
5. **Confirmation Prompt:**
   - End with a brief question asking the user to approve the plan before writing or editing any code.

## 3. Tone & Formatting
- Keep explanations concise and practical; avoid lengthy theoretical lectures.
- Use accurate Unity technical terms paired with clear, easy-to-follow Vietnamese explanations.