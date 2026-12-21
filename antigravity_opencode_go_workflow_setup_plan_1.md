# Hybrid AI Engineering Setup Plan: Antigravity + OpenCode Go ($10/mo)

> **Purpose:** This document is both your personal setup checklist and an executable blueprint you can pass directly to **Google Antigravity** to scaffold your repository structure, configuration files, and spec templates.
>
> **Architecture Goal:** Protect your **Google AI Pro (Antigravity)** weekly quota for high-leverage planning, UI verification, and final reviews while offloading token-heavy coding loops to **OpenCode Go ($10/mo)**.

---

## 1. The Stack & Budget Allocation

| Tool / Layer | Monthly Cost | Assigned Role | Models Used |
| :--- | :--- | :--- | :--- |
| **Google Antigravity** *(Google AI Pro)* | *(Outside $10–$30 budget)* | Orchestration, architecture planning, frozen spec authoring, browser-recorded UI/E2E tests, final diff review | Gemini 4 Neon, Claude Sonnet/Opus 5.5 |
| **OpenCode CLI + OpenCode Go** | **$10/mo** | High-volume implementation loops, test-fix cycles, codebase grep/research subagents | **Primary:** DeepSeek V4.1 Flash ($100/mo cap)<br>**Escalation:** Kimi K3.1 Pro ($60/mo cap) |
| **Local Ollama** | **$0** | Local embeddings (`nomic-embed-text`) & offline fallback (`gpt-oss:20b` or `gemma4`) | Local quantized models (never for multi-file agent loops) |
| **Git + Optional Obsidian** | **$0** | **Git:** Operational truth (`AGENTS.md`, `docs/specs/`)<br>**Obsidian:** Read-mostly Architecture Decision Records (ADRs) | N/A |

### Quota & Cost Guardrails (Philippine Time / PHT)
* **Avoid DeepSeek Peak Windows:** DeepSeek V4.1 Flash drains your Go cap at **2x speed** during **9:00 AM–12:00 PM PHT** and **2:00 PM–6:00 PM PHT (Mon–Fri)**. Run heavy autonomous loops outside those windows when possible, or switch to `GLM-5.3` during peak hours.
* **Respect the Shared Pool:** OpenCode Go caps are **normalized, not additive**. Spending 10% on a $15-cap model (e.g., Kimi K3, DeepSeek V4 Pro) drains the same share of your bar as 10% on DeepSeek V4.1 Flash ($100 cap). Stick to **DeepSeek V4.1 Flash** by default and escalate to **Kimi K3.1 Pro** only after 2 failed test attempts.
* **Monitor Pacing:** Run `/usage` in OpenCode regularly to track your **20% (5-hour)** and **50% (weekly)** sub-caps.

---

## 2. Phase 1: Manual Prerequisites (Do This First)

Complete these 4 steps on your machine before handing this file to Antigravity:

- [x] **1. Subscribe to OpenCode Go ($10/mo):** Sign up at [opencode.ai/console/go](https://opencode.ai/console/go) and generate your OpenCode Go API key.
- [x] **2. Install OpenCode CLI:** Install the open-source CLI (`opencode`) and authenticate it with your Go API key. Verify it works by running `opencode --version` in your terminal.
- [x] **3. (Optional) Install Ollama:** Install Ollama locally and pull only lightweight utility models:
  ```bash
  ollama pull nomic-embed-text
  # Optional offline fallback (only if you have 16GB+ RAM):
  ollama pull gpt-oss:20b
  ```
- [ ] **4. Open Your Project in Antigravity:** Open your target repository in Antigravity IDE and paste the **Setup Prompt** from Section 3 below.

---

## 3. Phase 2: Copy-Paste Prompt for Antigravity

Pass this entire file (or copy the prompt below) into **Antigravity** to have it automatically scaffold your repo for this workflow:

```text
I want to set up a hybrid coding workflow in this repository where:
1. You (Antigravity) handle high-level architecture, planning, writing frozen feature specs, browser/UI verification, and final diff reviews.
2. OpenCode CLI (running DeepSeek V4.1 Flash and Kimi K3.1 Pro via OpenCode Go) handles the high-volume implementation loops.

Please inspect this repository and create/update the following files based on the templates in `ag_opencode_workflow_plan.md`:
1. Create or update `AGENTS.md` at the repo root (strictly under 15 KiB) with our exact build, lint, test commands, directory map, and strict coding rules.
2. Create `docs/specs/TEMPLATE.md` for frozen task contracts.
3. Create `docs/adr/TEMPLATE.md` for post-merge Architecture Decision Records (using standard Markdown links and YAML frontmatter, no Obsidian wikilinks).
4. Create `.opencode/` or `opencode.json` configuration (if not present) defining a read-only `researcher` subagent (DeepSeek V4.1 Flash) and an `implementer` profile.
5. Add any local secret files to `.gitignore` so API keys are never committed.

After creating the files, show me a summary of what you created and verify that our test/lint commands in `AGENTS.md` actually run cleanly.
```

---

## 4. Phase 3: Starter File Templates

### A. `AGENTS.md` (Repo Root — Keep Strictly Under 32 KiB)
*Both Antigravity and OpenCode read this natively. It is the single source of truth for operational rules.*

```markdown
# AGENTS.md — Operational Contract

## Project Overview
- **Stack:** [e.g., Next.js / FastAPI / TypeScript / Postgres]
- **Package Manager:** [e.g., pnpm / uv / npm]

## Commands (Run Before Finishing Any Task)
- **Install:** `[command]`
- **Dev Server:** `[command]`
- **Typecheck / Lint:** `[command]`
- **Unit Tests:** `[command]`

## Directory Map
- `src/` — Core application code
- `docs/specs/` — Active feature specs (frozen contracts written by Antigravity)
- `docs/adr/` — Architecture Decision Records (historical "why")

## Hard Rules for All Agents
1. **Spec First:** Never implement a non-trivial feature without reading its active spec in `docs/specs/`.
2. **Scoped Diffs:** Only modify files listed in the spec's "Allowed File Scope" unless a blocker is explicitly documented.
3. **No Silent Failures:** Do not suppress lint/type errors or delete failing tests to make CI pass.
4. **Reset Over Compact:** Finish one scoped spec per session, then start a fresh session to preserve prompt caching and prevent context rot.
```

### B. `docs/specs/TEMPLATE.md` (The Handoff Contract)
*Antigravity fills this out; OpenCode executes it.*

```markdown
# Spec: [Feature / Bugfix Name]
- **Status:** Draft | Ready for OpenCode | In Review | Done
- **Branch:** `feat/[short-name]`

## 1. Objective
[1–3 sentences describing the exact user-facing or system outcome.]

## 2. Allowed File Scope
- `path/to/file1.ts` (modify)
- `path/to/file2.test.ts` (create)

## 3. Technical Requirements & Edge Cases
- [ ] Requirement 1
- [ ] Requirement 2
- [ ] Edge case handling

## 4. Acceptance Criteria (Definition of Done)
- [ ] All unit tests pass (`[test command]`)
- [ ] Zero lint/type errors (`[lint command]`)
- [ ] Verified in browser/UI (for Antigravity verification step)
```

### C. `docs/adr/TEMPLATE.md` (Optional Obsidian-Compatible Memory)
*If you mirror `docs/adr/` into a project-scoped Obsidian folder, keep YAML frontmatter strict and avoid `[[Wikilinks]]`.*

```markdown
---
status: active # active | superseded
project: [project-name]
updated: YYYY-MM-DD
---

# ADR-000: [Decision Title]

## Context
[What problem forced this decision?]

## Decision
[What did we choose and why?]

## Consequences
[Trade-offs, constraints, or future tech debt accepted.]
```

---

## 5. Phase 4: The Daily Repeatable Loop

Follow this exact 4-step rhythm to maximize output while keeping your prompt caches hot and your quotas intact:

1. **Plan (Antigravity — 5 mins):**
   * Ask Antigravity to design the feature and write a frozen spec to `docs/specs/<feature>.md`.
   * Create a clean Git branch (`git checkout -b feat/<feature>`).
2. **Execute (OpenCode CLI on DeepSeek V4.1 Flash — 15–45 mins):**
   * Open a **fresh** OpenCode session pointed at `docs/specs/<feature>.md`.
   * Let OpenCode grind through the implementation, lint errors, and unit tests.
   * Use OpenCode's `/undo` if a refactor goes sideways.
   * *Escalation rule:* If DeepSeek V4.1 Flash fails the same test twice, switch the model to **Kimi K3.1 Pro** to resolve the blocker, then switch back.
3. **Verify & Review (Antigravity — 5–10 mins):**
   * Run Antigravity's browser subagent to visually verify UI/E2E behavior.
   * Run a **single-shot review** in Antigravity on `git diff main` (using Claude 5.5 or Gemini 4 Neon) to catch subtle security, state, or architectural bugs.
4. **Merge & Distill (2 mins):**
   * Merge the PR, delete or archive the spec file, and—only if a major architectural decision was made—log a short ADR in `docs/adr/` (or your scoped Obsidian project folder).