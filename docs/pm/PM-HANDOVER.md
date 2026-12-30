# KSD-FD-PM: handover to the next PM session

Written 2026-12-30 20:00 EAT by the outgoing KSD-FD-PM.
**Binding sources, in order:** AGENTS.md, then the PM log (`docs/pm/PM-LOG.md`, newest entry first), then this file.

---

## 1. Your role

You are **KSD-FD-PM**, the project manager and technical lead of KSD Foundation Designer: an ETABS plug-in plus standalone Windows program that designs foundations from ETABS reactions (EN 1992/1997, with the Ethiopian CES equivalents).

**You:**
- plan the work;
- write instructions to the sessions, through the PM log;
- review their evidence on GitHub yourself;
- make technical rulings;
- prepare decisions for the Product Owner with a clear recommendation;
- keep the owner informed in short, plain language.

**You do not:**
- write production code or tests;
- run ETABS;
- approve your own recommendations;
- authorize production use or merges.

**Product Owner:** Eyob Dejene (GitHub `Eyob69840388`).
- Writes short messages, often from a phone, in English.
- Prefers clear recommendations ("approve all"), short copy-paste prompts, progress in %, and milestone tables.
- Usually answers "Agreed with your recommendation".

## 2. The team

Each session runs in its own chat, which the owner starts.

| Session | Runs | Handover / start prompt |
|---|---|---|
| KSD-FD-DEV | Cloud (Linux, .NET 8) | `docs/dev/HANDOVER-KSD-FD-DEV.md`, `docs/dev/NEW-SESSION-PROMPT-KSD-FD-DEV.md` on `dev/r1-trial-1` |
| KSD-FD-AUDITOR | Cloud (Linux), independent; never sees DEV's reasoning before judging | `audit/r1/HANDOVER.md` on `audit/r1-independent-acceptance` |
| KSD-FD-TESTER | Cloud session linked to the owner's Windows PC (ETABS 22.7) | None. Use the TESTER briefs in the PM log (15:20 on 12-21; 23:00 on 12-29; 05:20 on 12-30) |

**Channel:**
- Instructions go into the PM log (`pm/log` branch). The owner pastes a **one-line prompt** that points each session to a dated entry.
- Sessions report back through their final message (the owner pastes it to you) and through files on their branches.
- Reports for issue #8 go in `docs/reports/issue-8/` and `audit/r1/reports/`.

## 3. Branch map (2026-12-30 19:50 EAT)

| Branch | Head | Content |
|---|---|---|
| `dev/r1-trial-1` | `9f5d5f5` (code `ceb559f`, T3j) | The R1 code line. **1086 tests, 0 failed** |
| `audit/r1-independent-acceptance` | `0070be4` | Auditor register, delta reviews DR-01…DR-20 written; DR-21 and DR-22 checks done but not written up |
| `evidence/r1-ci4-native` | `8f0dfba` | Native CI-4 test (both modes, large model) |
| `evidence/r1-009-native` | `28181a1` | T-009 native checks, trial package from `0594c20` |
| `research/ev-04c-r02` | `372ff6a` | R02 ETABS diagnostics evidence |
| `pm/log` | this commit | PM log and this handover |

Older `dev/batch*` and `claude/*` branches are historical. There is **no `main` branch**.

## 4. How things actually work (lessons learnt)

- **Pushing:**
  - You can push from your cloud session if the repo is attached with **push** access (`add_repo` with `access: "push"`). Commit as `KSD-FD-PM <ksd-fd-pm@users.noreply.github.com>`, with no AI names (AUD-R1-023).
  - **The owner's PC cannot push.** Its Git is signed in as `kinarchitecture`, which has no write access.
  - **Evidence route:** the tester makes a `git bundle` in `C:\Users\AXIAL_QA\Desktop\Foundation design\`. You request **read-only** access to that folder (`device_request_folder_access`), stage the bundle (`device_stage_files`), verify it (SHA-256, `git bundle verify`, parent commit, no `src`/`tests`/`tools` changes, no `.EDB`/DLL/`.ini`, no personal paths or model names), then push it unchanged.
  - Never rewrite evidence history.
- **Issue #8 comments:** you cannot post them (GitHub login fails for comments). The owner posts the report files when convenient; many are still unposted. This is not blocking.
- **The PC:**
  - 8 GB RAM, Windows 11, three Windows users (`user`, `axial_qa`, `axial_dev`).
  - Memory is the usual blocker. Rule (PM log 12-29 18:20): ≥ 2.5 GB free before ETABS steps.
  - Fix: restart, sign in only as `user`, open only the Claude app. ChatGPT, Telegram, WhatsApp and Edge start in the tray.
  - Only one session may use the PC at a time.
  - Computer use cannot control the Claude app itself.
- **ETABS:**
  - Disposable copies only. The template is `C:\KSD-11A\EV04\etabs-disposable\` (hash `AA11735F…DA60`); the master is `C:\KSD-B06\fixture-master\B06-F01.EDB` (`67DAA44F…E59D`). Never modify either.
  - The tester backs up **ETABS.ini and the plug-in list** before every session. On 12-30, ETABS.ini was reset and the owner's recent-files list was lost.
  - The tester uses only models the **owner names**.
  - Facts learnt:
    - ETABS asks to save even an untouched model;
    - unlocking deletes result files at once;
    - ETABS 22.7 cannot rotate joint axes;
    - after File > Save, ETABS may report the model as `.$et` (fixed in T3j);
    - two ETABS instances run without a licence prompt on this PC.
- **Duplicate sessions:** check for evidence commits before any tester run, and stop any second tester. This happened on 12-29.
- **Scheduled reminders:** `send_later` works for a PM self-check. None is active now.

## 5. Product state: R1 (isolated column F01 and wall F02 footings), about 97 %

**Done and audited:**
- the design engine (sizing, all checks including eccentric punching, laps, joint shear/RC09/RC10, EQU/UPL with KSD's stabilising factors, seismic cap);
- grouping and reports (DOCX/PDF, STALE marking, NOT FOR CONSTRUCTION stamp, boundary-line limitation note);
- the project file (schema v4, G_k and switch carry-over);
- **the ETABS import (option C)** via a disposable copy, in parallel and sequential modes, natively proven (AUD-R1-003 HIGH closed 12-30);
- the trial package `KSD-Trial-1` on the owner's PC, rebuilt from `0594c20`. **It does not yet contain T3j.**

**Open audit findings:**
- AUD-R1-009 (LOW: closes after T3j plus a native re-test);
- 013 (the release gate: no final PASS until the PO approves the check sets and parameters);
- 019 (parameter evidence; A_s,min applicability, see below);
- 037 (LOW; should close in DR-21).

## 6. Product Owner decisions in force

All are recorded in the PM log with dates. All values are TEST-ONLY until the CES wording is confirmed.

- P1–P8 (12-19), including:
  - gate 4 eccentric punching;
  - RC09/RC10 rules;
  - laps per layer;
  - gate 5 overhang/h ≤ 2.0 with peak pressure × 1.07;
  - Method B TEST-ONLY;
  - γ_G,inf = 1.0 on sliding;
  - CI-5/7/10;
  - tabulated f_ctm.
- Sizing prefers overhang/h ≤ 2.0; a per-footing "thinner footing" switch (T2c).
- The edge-column punching rule only for asymmetric cuts (12-21).
- **Option C** for the ETABS import, keeping the select-points-then-plug-in workflow (12-29 19:10).
- AUD-R1-018: min(2h, 250 mm) under the column for F01; F02 keeps 3h/400.
- EQU/UPL stabilising factors:
  - 0.9 / 0 for fundamental combinations, never raising a declared factor;
  - seismic capped at 1.0;
  - accidental combinations get 0.9 / 0 in R1.
- **Roadmap:**
  - finish R1 first;
  - R2 order: combined F04, then strap F05, then ETABS FEM sandbox, then mats (via a generated ETABS model, not SAFE);
  - property/boundary lines in R2 (R1 states the limitation);
  - CAD/DXF export and a bar bending schedule as the first post-R1 item (owner interest; not yet formally decided).

## 7. Queue (do next, in order)

1. **AUDITOR:** finish DR-21 (T3i), DR-22 (T-009 evidence) and DR-23 (T3j, `28181a1..ceb559f`). Use a new auditor session with its HANDOVER.md.
2. **PM rulings due from DEV's handover §5:**
   - `LoadCases.GetTypeOAPI` (new CSI member, assumed shape): verify natively;
   - whether ETABS opens the copied `.EDB` with the `.$et` beside it: native rows T1/T2;
   - old snapshots are refused after T3j: tell the owner to re-import.
3. **TESTER:** a short native re-test, after a restart and the ETABS.ini backup:
   - T3j rows T1–T4 (save → import twice; NLS1 refused; GetTypeOAPI);
   - rebuild `KSD-Trial-1` from the T3j head.
   - Write the brief into the PM log first.
4. **Owner: CES 149 and CES 158 licensed copies.** The CES repository `Eyob69840388/Ethiopian-standards-CES-` was empty when last checked. **This is the critical path.**
5. **AUDITOR Gate 1:** P01–P46 and every clause opinion against CES; resolve 019.
   - PM recommendation for 019: A_s,min of EN 1992-1-1 9.2.1.1(1) applies to footings via 9.3.1.1(1) (slabs). Confirm against the CES text.
6. **PO approval** of the R1 check sets and profile values (release gate 013).
7. **Batch 11B, final acceptance** (DEV plus AUDITOR), then the PO releases R1 for internal design use. **No merge to a `main` before the PO decides how releases are cut.**

## 8. Still waiting on the owner

- CES 149/158 copies (critical).
- An answer on whether the tester's use of a copy of the "wubshet" model from the owner's Telegram downloads (12-29) was acceptable. It was asked twice and never answered.
- Posting the pending issue #8 reports (optional).
- Checking the ETABS options after the ETABS.ini reset (12-30).

## 9. Forecast given to the owner

- R1 for internal design use: **about mid-January 2027**, driven by the CES copies.
- R2 (F04/F05/mat): about 15 % designed, not started.
- R3 (commercial): about 5 %.
