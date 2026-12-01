# ENG-01 — Product Owner Approval and Assignment Closure

Issued by the Project Manager, 1 December 2026. ADV-01 Rev 0.3 reviewed; Product Owner approved the following decisions.

## Approved decisions
- **PD-1 Maximum punching resistance:** Adopt 0.5νfcd following controlled code verification. Retain 0.4νfcd as an optional conservative restriction. Until controlled verification is completed, preserve the provisional screening status.
- **PD-2 EC7 Design Approach:** Support DA1, DA2 and DA3. Require engineer confirmation of the selected approach. Do not automatically assume a nationally approved Design Approach.
- **PD-3 Concrete cover:** Retain the editable 60 mm project default. Enforce applicable casting-condition, durability, bond and minimum cover requirements.
- **PD-4 Seismic geotechnical standards:** Investigate CES 160-5:2023 before adopting EN 1998-5 as a supplementary reference. Preserve the separation between structural seismic capacity design and seismic geotechnical verification.
- **OD-9 Bearing pressure:** Use maximum representative soil pressure by default. Average pressure is permitted only when justified by the geotechnical report or confirmed by the responsible engineer. Exclude unjustified mesh-dependent numerical peaks. Establish a physically meaningful pressure evaluation method during calibration. Do not adopt 1.16 as a universal pressure correction factor.
- **EC-1 Early rigidity calibration:** Approved, subject to successful P0-03 and P0-04 acceptance. Execute progressively: EC-1A pilot (~12–20 representative cases); EC-1B verify equilibrium, mesh convergence and extraction reliability; EC-1C measure actual computational performance; EC-1D refine and execute the full calibration matrix; EC-1E independent holdout validation; EC-1F engineering review and approval of analytical applicability domains. Do not automatically execute the proposed 750 FEM runs before pilot acceptance. Prioritize F01 and F02.
- **CR-01–CR-09 Documentation corrections:** The correction process is approved, subject to individual technical verification and traceability. This is not blanket approval of unverified changes.

## Required actions
1. Record all seven approved decisions in a controlled decision register.
2. Clearly distinguish approved policy, pending technical verification and completed validation.
3. Map each decision to affected algorithms, requirements, tests and development sessions.
4. Preserve ADV-01 Rev 0.3 as the conditional working reference.
5. Prepare a concise decision addendum rather than rewriting the complete register.
6. Update the proposed development schedule to include the staged EC-1 calibration track.
7. Record all remaining unresolved decisions and technical validation requirements.
8. Save this assignment and the decision addendum in the KSD-Foundation-Designer GitHub repository.
9. Prepare an ENG-01 completion report for the Project Manager.

Do not overwrite the controlled Rev 0.4 specifications or merge into main without authorization. Do not claim that controlled code verification, FEM calibration or engineering acceptance has been completed. ENG-01 is administratively complete once these actions are finished; outstanding engineering verification remains tracked for the appropriate development sessions. Do not initiate additional comprehensive engineering research; wait for the next specific assignment. P0-01 development shall continue independently.
