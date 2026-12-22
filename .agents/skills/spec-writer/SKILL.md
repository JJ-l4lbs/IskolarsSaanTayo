---
name: spec-writer
description: Antigravity planning and spec-authoring skill for IskolarsSaanTayo. Analyzes the codebase read-only, coordinates with ui-ux-designer on UI/UX-facing features, checks for duplicate specs, decomposes large features into sequential frozen specs under docs/specs/, updates docs/ or ADRs when applicable, and prepares clean OpenCode handoffs. Use when planning features, bugs, or writing frozen specs and related docs.
---

# Spec Writer — Antigravity Planning & Frozen Spec Authoring

Analyze incoming feature requests, enhancements, and bug reports against the real `IskolarsSaanTayo` codebase, decompose work into clean scoped specs, and write frozen handoff contracts under `docs/specs/` for OpenCode implementation.

## Hard Rules

1. **Never Modify Application Source Code:** Only write or update files under `docs/` (`docs/specs/`, `docs/adr/`, or requirements/flow docs when present). Application code (`Models/`, `Services/`, `Storage/`, `Views/`, etc.) is implemented later by OpenCode from the frozen spec.
2. **No Invention:** Never invent business rules, root causes, file paths, symbol names, or APIs. Verify every path and symbol against the actual codebase and separate confirmed findings from assumptions and open questions.
3. **One Cohesive Scope Per Spec:** A single task or bugfix gets one frozen spec (`docs/specs/<TYPE>-<NNN>-<short-description>.md`). Large multi-part capabilities must be decomposed into sequential, ordered specs with explicit dependencies (`Depends on: docs/specs/<TYPE>-<NNN>-<prereq>.md`) rather than one oversized spec.
4. **Clean-Tree-Safe Branching:** Never run `git checkout` or create a branch when `git status --porcelain` has unrelated uncommitted changes; include the `git checkout -b` command in the handoff instead.
5. **Strict Sequential Spec Naming:** Every spec in `docs/specs/` MUST follow `<TYPE>-<NNN>-<short-description>.md`:
   - `<TYPE>`: `FEAT` (feature/enhancement), `BUG` (bug fix), or `DOCS` (documentation update).
   - `<NNN>`: 3-digit zero-padded global sequence number (`001`, `002`, `003`, ...) determined by scanning all existing specs in `docs/specs/` and incrementing the highest existing number by 1 (`001` if none exist).
   - `<short-description>`: lowercase kebab-case (e.g., `FEAT-001-short-description.md`).
   - Companion UI blueprint files (`docs/specs/<TYPE>-<NNN>-<short-description>-ui.md`) and companion review logs (`docs/comments/<TYPE>-<NNN>-<short-description>-review.md`) share the parent spec's exact prefix and number and do not consume a new sequence number.

---

## Workflow

### Step 1. Read-Only Codebase & Docs Analysis

Inspect only the files needed to understand the request:
- `AGENTS.md` (commands, directory map, and hard rules)
- Existing specs in `docs/specs/` and ADRs in `docs/adr/` (plus `README.md`)
- Relevant source files across `Models/`, `Validation/`, `Storage/`, `Services/`, `Views/`, `UI/`, `Json/`, and `Assets/html/`

Establish: current behavior, required change, affected files, edge cases, and verification strategy.

### Step 2. UI/UX Design Gate (For UI-Facing Features)

- **Trigger:** Any request that adds or meaningfully modifies screens, controls, overlays, styles, or map UI (`Views/Auth/`, `Views/Dashboard/`, `Views/Styles/`, `MainWindow`, `UI/Toast`, or `Assets/html/pup_map.html`).
- **Rule:** Before authoring or freezing the spec (`Status: Ready for OpenCode`), check whether the exact UI/UX look and interactive states have already been pinpointed and approved by the user:
  - If **not yet pinpointed**, either **invoke `ui-ux-designer` directly** (read `.agents/skills/ui-ux-designer/SKILL.md` and run the UI/UX design pass with the user) or **prompt the user to run `ui-ux-designer`** before freezing the spec.
  - Skip this gate only for backend/storage/validation/test-only tasks, trivial copy tweaks, or when the user explicitly opts out or has already approved a UI spec.

### Step 3. Scope, Decompose, Number & Check Duplicates

- **Duplicate Check:** Scan `docs/specs/` to ensure no active spec already covers the same scope (ignore companion `-ui.md` files; review logs live in `docs/comments/`). If one exists, update or reference it instead of creating a duplicate.
- **Next Spec Number:** Scan `docs/specs/` for existing `<TYPE>-<NNN>-*.md` files (companion `-ui.md` files in `docs/specs/` and `-review.md` files in `docs/comments/` share their parent's `<NNN>` and do not increment it), take the highest `<NNN>`, and increment by 1 (`001` if none exist). When decomposing into sequential specs, assign consecutive numbers (`NNN`, `NNN+1`, ...).
- **Ambiguity Handling:**
  - *Minor ambiguities:* Pick the smallest reasonable scope aligned with existing codebase conventions and document it under `#### Assumptions & Open Questions`.
  - *Critical blockers / missing requirements:* Ask the user concise clarifying questions before freezing the spec (`Status: Ready for OpenCode`).

### Step 4. Author Frozen Spec (`docs/specs/<TYPE>-<NNN>-<short-description>.md`)

Follow `docs/specs/TEMPLATE.md` and set:
- `Status: Ready for OpenCode` (or `Draft` if waiting on user answers)
- `Branch: feat/<short-description>` (or `fix/<short-description>` for `BUG`, `docs/<short-description>` for `DOCS`)
- **1. Objective:** 1–3 sentences describing the exact user-facing or system outcome.
- **2. Allowed File Scope:** Explicit list of every file to `(modify)` or `(create)`.
- **3. Technical Requirements & Edge Cases:** Concrete, testable requirements, validation/error-handling rules, and UI/accessibility expectations.
- **4. UI & UX Specification *(for UI-facing specs)*:** Embed the approved `ui-ux-designer` blueprint (or link `docs/specs/<TYPE>-<NNN>-<short-description>-ui.md`) covering host/dimensions, layout tree, `Views/Styles/` tokens, all interactive/empty/error states, and accessibility so OpenCode `implementer` builds the exact approved look.
- **5. Acceptance Criteria (Definition of Done):** Exact verifiable checks from `AGENTS.md` (`dotnet build IskolarsSaanTayo.slnx` with 0 warnings/errors, `dotnet test` when applicable, and UI verification steps).
- **Assumptions & Open Questions** (if any).

### Step 5. Update Docs or ADRs (Only When Applicable)

- **Update product/flow docs ONLY for** new features or enhancements that change user-facing workflows or architecture—not for routine bug fixes, internal refactors, or test additions.
- **Create an ADR (`docs/adr/NNN-<slug>.md` from `docs/adr/TEMPLATE.md`) ONLY when** a major architectural decision or trade-off is made. Use strict YAML frontmatter and standard Markdown links (no `[[Wikilinks]]`).

### Step 6. Hand Off

Present:
- Link to the frozen spec (`docs/specs/<TYPE>-<NNN>-<short-description>.md`) and any created/updated docs.
- Recommended branch command (`git checkout -b feat/<short-description>`, `fix/<short-description>`, or `docs/<short-description>` matching `<TYPE>`).
- A concise, ready-to-paste prompt for a fresh OpenCode session targeting `implementer` (DeepSeek V4.1 Flash by default; escalate to Kimi K3.1 Pro only after 2 failed attempts on the same error).
