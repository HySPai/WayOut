# Claude Code Game Studios -- Game Studio Agent Architecture

Indie game development managed through 49 coordinated Claude Code subagents.
Each agent owns a specific domain, enforcing separation of concerns and quality.

## Technology Stack

- **Engine**: Unity 6000.4.1f1 (URP 2D)
- **Language**: C#
- **Version Control**: Git with trunk-based development
- **Build System**: Unity Build Pipeline (Android / iOS)
- **Asset Pipeline**: Unity Asset Import Pipeline + Addressables
- **SDK**: YuHy Game SDK (`Assets/YuHyGameSdk`): AppLovin MAX (`Assets/MaxSdk`), Firebase Analytics / Remote Config / Crashlytics

> **Note**: Engine-specialist agents exist for Godot, Unity, and Unreal with
> dedicated sub-specialists. Use the set matching your engine.

## Project Structure

@.claude/docs/directory-structure.md

## Engine Version Reference

<!-- ENGINE-REFERENCE-IMPORT: the line under this comment is engine-specific,
     and there is none until an engine is set. /setup-engine, the grow's record
     step and /project-settings (engine.name) write
     @docs/engine-reference/<engine>/VERSION.md here for the chosen engine. Skills
     that need the pinned version read that file on demand either way. -->
@docs/engine-reference/unity/VERSION.md

## Technical Preferences

`project.yaml` at the repo root is the primary config store — engine, specialists,
naming, platform, performance, modes. Skills resolve it via `resolve_config`
(see `.claude/docs/config-resolution.md`).

`.claude/docs/technical-preferences.md` is the **legacy fallback**, read on demand
when a key is absent from `project.yaml`. It is not imported here: before
`/setup-engine` runs it is almost entirely `[TO BE CONFIGURED]` placeholders, and
after it runs `project.yaml` holds the real values.

## Coordination Rules

@.claude/docs/coordination-rules.md

## Collaboration Protocol

**Act directly on what the user asked; ask only for high-impact changes.**
This section overrides the per-file "May I write this to [filepath]?" step in
skills, agents and `docs/COLLABORATIVE-DESIGN-PRINCIPLE.md`.

- Do the requested work without asking before each Write/Edit or command, and
  report what changed afterwards
- Ask first only when a change is high-impact or hard to undo:
  - deleting files, assets or user data beyond what the request names
  - editing vendor/SDK code, `ProjectSettings/`, packages, build or CI config
  - project-wide refactors or architecture changes the user did not ask for
  - anything outward-facing (publish, send, upload)
- Ask when the request is genuinely ambiguous and a wrong guess would cost real
  rework; otherwise pick the sensible default and say so
- No commits or pushes without user instruction
- A skipped or dismissed question is not an answer: act on nothing for that
  decision, re-ask in plain text and wait
- Started outside this file's folder? Warn first: hooks and deny rules load only
  when Claude Code starts here

## Coding Standards

@.claude/docs/coding-standards.md

## Context Management

Read `.claude/docs/context-management.md` on demand — it is a reference, not
session context. Two of its conventions are load-bearing and cited by name
elsewhere in the repo, so they are restated here rather than lost:

- **`production/session-state/active.md` is the session checkpoint.** The file is
  the memory, not the conversation. Read it first after any compaction, crash, or
  `/clear`.
- **Helpers in `.claude/scripts/` emit observations, never verdicts.** A script
  that scores or judges will eventually contradict a mode or override it cannot
  see. (Cited by `artifact-check.sh` and `adr-dep-graph.sh`.)

## WayOut

Game platformer 2D mobile: 100 level prefab, người chơi chạy/nhảy tới cửa thoát, chết thì lùi về level trước.

- Code game: `Assets/_Game/Scripts` (namespace `WayOut.*`), không sửa code trong `Assets/YuHyGameSdk` (cập nhật qua Tools > YuHy GameSdk > Manager)
- `GameController` là controller trung tâm: giữ Player, Level, Audio, Color, UI, CameraShake. Mọi class khác lấy reference qua `GameController.Instance`
- Quảng cáo / analytics / remote config chỉ gọi qua SDK: `Ads`, `Analytics`, `RemoteConfig`, `SafePrefs`, `GLog`
- Lưu dữ liệu qua `SaveData` (bọc `SafePrefs`), không gọi `PlayerPrefs` trực tiếp
- Sau khi đổi tên field `[SerializeField]`, giữ dữ liệu bằng `[FormerlySerializedAs]`
- Chạy `Tools > WayOut > Wire References` sau khi thêm field `[AutoRef]`

## Unity Coding Conventions (bắt buộc)

- Không viết `//` comment, không dùng `[Tooltip]` trừ khi được yêu cầu
- Không dùng GetComponent / Find*; gán tham chiếu qua Inspector bằng [SerializeField]
- Dùng một Controller trung tâm giữ và expose reference cho các class khác
- Không dùng Coroutine — dùng UniTask
- Mọi animation/tween dùng DOTween
