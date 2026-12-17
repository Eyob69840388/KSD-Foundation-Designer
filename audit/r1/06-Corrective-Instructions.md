# KSD-FD R1: prioritized corrective development instructions

**For:** the development team, through the PM.
**Basis:** baseline 9e8ecda. The auditor made no source, test or tolerance changes. Each item states what done looks like. Run the audit probe (`audit/r1/probe`) after each item; expected changes are listed.

## Priority 1: release-blocking engineering

**CI-1 (AUD-R1-001): punching scope gate.**
- In `ConcentricPunching.Evaluate` (`src/Ksd.Engineering/RcChecks.cs`), decide "concentric" from the action at the column–slab interface, not the base first moments:
  - the column-top moments M_x and M_y;
  - the horizontal forces H with their lever arm to the slab mid-depth.
- Any non-zero value beyond TOL-T01 routes to the eccentric path, which stays BLOCKED until gate 4.
- Put the interface moments in the trace.
- **Done when:**
  - probe D1 gives RC06 BLOCKED for all three D1 cases;
  - A4 is unchanged (U 0.82268);
  - new engine tests cover M_x and M_y variants and H only (M_top = 0, H ≠ 0).

**CI-2 (AUD-R1-002): RC09 and starter bars.**
- In `RestrictedDomain` interface shear:
  - compute the joint normal stress from N and M (compression only);
  - when tension exists (e > c/6 in either direction), set c = 0 (CES 149 §6.2.5(1)) and use σ_n over the compressed zone only;
  - or BLOCK with a reason naming joint tension unless the starter bars are declared.
- Add a starter-bar tension and anchorage check, or a BLOCKED open item "starter bars not verified" when the joint has tension.
- **Done when:**
  - probe D2 gives BLOCKED or FAIL with that reason;
  - row 8.8 (M = 0 at the interface, at the founding plane) is unchanged: v_Rdi 4.488, U 0.10445.

**CI-3 (AUD-R1-006): reproducible build.**
- Add `global.json` (SDK 8.0.x) at the repository root.
- Change `Batch08_SizingGroupingTests.cs:434` to `Enumerable.Reverse(ms)`, or materialise the list first. This test edit must be approved by the PM because it touches a test.
- **Done when:** a clean clone builds and passes 574 tests on a machine whose default SDK is 11.

## Priority 2: release-blocking integration

**CI-4 (AUD-R1-003, AUD-R1-008): ETABS extraction.**
- Implement option C: a tool-made copy of the saved model folder, opened in a separate ETABS instance, attached by PID, extracted from, closed unsaved and deleted.
- Never attach the user's session for extraction in production.
- Refuse registration of a path that is not under the tool's own copy folder.
- Add the behavioural restoration check (repeat the baseline read; compare rc and the names) to every transaction.
- Remove the transaction and diagnose modes from release packages.
- **Done when:** NA-01 to NA-10 in `07-Native-ETABS-Acceptance.md` pass.

## Priority 3: PO-decision items (implement after the decision)

**CI-5 (AUD-R1-004): acknowledgment of unmapped combinations.**
- Add a per-footing acknowledgment of the unmapped source combinations, by name, with an engineer and date.
- Until it is recorded, keep an open item on the design summary and in the report.

**CI-6 (AUD-R1-005): favourable permanent actions.**
- Either compute the GT02 resistance with γ_G,inf on the foundation weight and backfill, or require a mapped favourable-permanent ULS combination per footing.
- **Expected:** row 8.8 with the favourable flag gives GT02 U = 0.078838.

**CI-7 (AUD-R1-011): crack combination type.**
- Classify SLS combinations as characteristic, frequent or quasi-permanent, and run RC11 on the quasi-permanent ones (or keep all, as the PO decides).

**CI-8 (AUD-R1-007): A_s,min evidence.**
- Regenerate the EV-04 A_s,min benchmark against engine output, and record the f_ctm basis in the parameter register.
- **Expected:** C25/30, b 3000, d 532 gives 2128.71 mm² (formula).

## Priority 4: hygiene

**CI-9 (AUD-R1-010):** add `.gitattributes` with `evidence/** -text`.

**CI-10 (AUD-R1-012):** add the pedestal weight above the slab, or a declaration that the ETABS model includes it.

**CI-11:** commit the FD01–FD05 requirement identifiers so that compliance can be traced (AUD-R1-015).

**CI-12:** adopt `audit/r1/oracle` (or a copy) as an independent CI benchmark, with no project references; the developer must not edit the oracle's formulas.

**Required after the corrections:** a delta audit, limited to the commits after 9e8ecda that address CI-1 to CI-4, before any release decision.
