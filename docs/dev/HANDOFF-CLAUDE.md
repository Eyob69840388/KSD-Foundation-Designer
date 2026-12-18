# Handoff to the next Claude session (2026-12-18)

The previous Claude cloud session wrote this file at handover. Read `AGENTS.md` (repository root) for the standing rules. Then read this file, `OVERNIGHT-CHECKPOINT.md` and `docs/dev/R1-Corrections-Morning-Report.md`.

## 1. Where the work is

- **Repository:** https://github.com/Eyob69840388/KSD-Foundation-Designer (public). Default branch: `claude/setup`. Nothing is merged into `main`.
- **Governance:** GitHub issue **#8**. Post every report there as an issue comment. The latest comment is the R1 corrections report: https://github.com/Eyob69840388/KSD-Foundation-Designer/issues/8#issuecomment-7819432856

### Active branches

| Branch | Head | State |
|---|---|---|
| `dev/r1-audit-corrections` | `86e450d` (+ this handoff commit) | R1 audit corrections W01–W10. **Done; awaiting PM/PO decisions and the auditor's delta re-audit.** |
| `audit/r1-independent-acceptance` | `a4e07aa` | The independent auditor's deliverables (`audit/r1/01…07`, `oracle/`, `probe/`). **Never modify them.** |
| `research/ev-04c-r02` | `923cf6d` + handoff | EV-04C-R02 Windows diagnostics D0a–D6: **authorized, not yet run** (see `docs/dev/HANDOFF-CODEX.md`). Preserve this branch. |

The audited baseline is `9e8ecda`. The frozen corrective range for the auditor is `a4e07aa..1c19ddf`.

## 2. State of R1

- **Scope:** footing types F01 (isolated column) and F02 (isolated wall). F03–F06 are later releases.
- **Tests:** 628 pass, 0 fail, 0 skipped (the baseline was 574). The build is pinned to SDK 8 by `global.json`.
  - Run them with `dotnet test KSD.FoundationDesigner.sln`.
- **Delta probe:** `dotnet run --project tools/r1-delta-probe -- evidence/r1-corrections/probe-X.md`. The expected totals are 47 / 5 / 13. All five disagreements are explained in the morning report.

### Corrections done

| Item | Commit |
|---|---|
| CI-1 punching scope | `89ed5a1` |
| CI-2 interface shear and joint tension | `d6ebfbf` |
| CI-3 / CI-9 build and evidence integrity | `bb38044` |
| CI-8 A_s,min evidence | `edc7d9d` |
| CI-11 requirement index | `1c19ddf` |

### Prepared, inactive

| Item | Commit | Status |
|---|---|---|
| Gate 4 eccentric punching | `941aad9` | Candidate (`EccentricPunchingCandidate`); RC06 stays BLOCKED. |
| Gate 5 analytical domain | `2bf7836` | Candidate (`AnalyticalApplicabilityCandidate`). |
| CI-6 / CI-10 | `88d01ed` | Opt-in; defaults unchanged. |
| CI-5 / CI-7 | — | Specified only. |
| Gate 7 RC04 Method B | `4ff03b0` | Guard test plus gate analysis. |

Methodology and decision documents are in `docs/eng/R1-corrections/W04…W08*.md`.

### Deliberately not done

- **CI-4 (option C ETABS extraction):** waits for the R02 D6 native evidence.
- **CI-12 (oracle in CI):** PM choice.

## 3. Open decisions (wait for the PM/PO; do not decide them yourself)

1. **ED-1:** the RC09 row 8.8 basis. The engine gives U 0.14997 (interface M_y 225 kN·m, partial joint compression). The audit expects 0.10445, which assumes M = 0.
2. Gate 4: EP-1 to EP-6.
3. Gate 5: AC-1 to AC-4.
4. CI-6: options a, b or c. CI-5, CI-7 and CI-10.
5. f_ctm for A_s,min: table or formula.
6. G7-1 (the CES 149 §9.8.2.2(3) wording for P33/P34) and G7-2.
7. Release gates 1–12 (see the morning report §4).

## 4. Next work (only when authorized on issue #8 or by the user)

- **Windows / ETABS 22.7:**
  - R02 diagnostics D0a–D6 (`docs/dev/EV-04/WINDOWS-DIAGNOSTIC-PROMPT-EV-04C-R02.md`, PM amendments first);
  - then audit native items NA-01 to NA-11 (`audit/r1/07-Native-ETABS-Acceptance.md`);
  - a Windows build and test of `dev/r1-audit-corrections`, expecting 628.
- **After the decisions:** implement whatever the PM chooses for ED-1, the gates and the CIs, on `dev/r1-audit-corrections` or a new branch, with targeted regression tests. Then ask the auditor for the delta re-audit.
- **Batch 11B (final R1 acceptance):** gated. It needs explicit PM authorization.

## 5. Standing rules (summary of AGENTS.md and the PM instructions)

- **Real models:** never save, unlock, modify, analyse or close the user's real project models. Use disposable copies only.
- **Never commit:**
  - .EDB files, CSI DLLs or binaries, or secrets;
  - copyrighted CES PDFs or their text.
- **No unauthorized expansion:**
  - no merge into `main`;
  - no production activation;
  - no Batch 11B without authorization;
  - no expansion of R1 scope.
- **Engineering integrity:**
  - do not weaken tests or engineering acceptance criteria, and do not bypass gates;
  - if the code text is unavailable or a requirement is ambiguous, record a blocker instead of guessing.
- **Auditor files:** do not modify `audit/r1/**`.
- **Commits and reports:**
  - commit work packages incrementally, push, and report on issue #8;
  - use `gh api repos/Eyob69840388/ksd-foundation-designer/issues/8/comments -F body=@file`;
  - no model identifiers in commits.
- **Privacy:** keep the user's personal details private.

## 6. Related material

- **Specifications (FD-01 to FD-05 Rev04, E01–E11, C01–C06):** the owner's repository `Eyob69840388/ksd-foundation-docs.`. An identifier index is in `docs/requirements/`.
- **CES standards:** the owner's repository `Eyob69840388/Ethiopian-standards-CES-`. Read only; never commit the text.
- **Overnight scheduled tasks:** they belonged to the old session. The hourly task is disabled, and one 07:05 EAT check fired or will fire there. They do not affect a new account.
