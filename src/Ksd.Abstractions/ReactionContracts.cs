using System;
using System.Collections.Generic;

namespace Ksd.Abstractions
{
    /// <summary>Combination type as reported by the source program. Only <see cref="LinearAdditive"/> yields a concurrent vector.</summary>
    public enum SourceComboType { LinearAdditive, Envelope, AbsoluteAdditive, Srss, RangeAdditive, Unknown }

    /// <summary>A restrained joint of the source model, in source (present) units and the global coordinate system.</summary>
    public sealed class SourceSupport
    {
        public SourceSupport(string name, double x, double y, double z, IReadOnlyList<bool> restraints, bool? localAxesRotated)
        {
            if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Support name required.", nameof(name));
            if (restraints == null || restraints.Count != 6) throw new ArgumentException("Six restraint flags required (U1 U2 U3 R1 R2 R3).", nameof(restraints));
            Name = name; X = x; Y = y; Z = z; Restraints = restraints; LocalAxesRotated = localAxesRotated;
        }

        public string Name { get; }
        public double X { get; }
        public double Y { get; }
        public double Z { get; }
        /// <summary>U1, U2, U3, R1, R2, R3.</summary>
        public IReadOnlyList<bool> Restraints { get; }
        /// <summary>True when the joint local axes differ from global (reactions would be in local axes); null if unknown.</summary>
        public bool? LocalAxesRotated { get; }
    }

    public sealed class SourceCombination
    {
        public SourceCombination(string name, SourceComboType type, string rawType)
        {
            if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Combination name required.", nameof(name));
            Name = name; Type = type; RawType = rawType ?? "";
        }

        public string Name { get; }
        public SourceComboType Type { get; }
        public string RawType { get; }
        /// <summary>
        /// R1-T3j (PM log 2026-12-30 19:20, ruling 1): true when every load case in the combination (nested combinations expanded) is of a
        /// linear analysis type; false when one is nonlinear or its type could not be determined; null when the source did not determine it
        /// (snapshots older than T3j, fixtures).
        /// </summary>
        public bool? LinearOnly { get; set; }
        /// <summary>Why <see cref="LinearOnly"/> is false (the nonlinear cases, or what could not be read); for a linear combination, its cases.</summary>
        public string LinearityNote { get; set; } = "";
    }

    /// <summary>R1-T3j: analysis kind of a load case. Only <see cref="Linear"/> results are importable in R1.</summary>
    public enum SourceCaseKind { Linear, Nonlinear, Unknown }

    /// <summary>R1-T3j: a load case of the source model and its analysis type (the CSI enum name, e.g. LinearStatic, NonlinearStatic).</summary>
    public sealed class SourceLoadCase
    {
        public SourceLoadCase(string name, string rawType) { Name = name ?? ""; RawType = rawType ?? ""; Kind = Classify(RawType); }
        public string Name { get; }
        public string RawType { get; }
        public SourceCaseKind Kind { get; }

        /// <summary>
        /// Linear: LinearStatic, LinearStaticMultiStep, LinearHistory, LinearDynamic, Modal (Eigen/Ritz), ResponseSpectrum, Buckling, HyperStatic.
        /// Nonlinear: any type whose name contains "Nonlinear", and staged construction (a nonlinear static analysis in ETABS).
        /// Anything else is Unknown, which R1 treats as not importable (the safe side).
        /// </summary>
        public static SourceCaseKind Classify(string rawType)
        {
            var t = (rawType ?? "").Trim();
            if (t.IndexOf("Nonlinear", StringComparison.OrdinalIgnoreCase) >= 0 || t.IndexOf("Staged", StringComparison.OrdinalIgnoreCase) >= 0) return SourceCaseKind.Nonlinear;
            if (t.StartsWith("Linear", StringComparison.OrdinalIgnoreCase) || t.StartsWith("Modal", StringComparison.OrdinalIgnoreCase)
                || t.Equals("ResponseSpectrum", StringComparison.OrdinalIgnoreCase) || t.Equals("Buckling", StringComparison.OrdinalIgnoreCase)
                || t.Equals("HyperStatic", StringComparison.OrdinalIgnoreCase)) return SourceCaseKind.Linear;
            return SourceCaseKind.Unknown;
        }
    }

    /// <summary>R1-T3j: one item of a combination: a load case, or a nested combination.</summary>
    public sealed class SourceComboItem
    {
        public SourceComboItem(string name, bool isCombination) { Name = name ?? ""; IsCombination = isCombination; }
        public string Name { get; }
        public bool IsCombination { get; }
    }

    /// <summary>
    /// One joint-reaction result row exactly as returned (source units; reaction ON THE STRUCTURE, joint axes).
    /// KSD never changes the program's output selection: only combinations the operator selected for output are returned.
    /// </summary>
    public sealed class SourceReactionRow
    {
        public SourceReactionRow(string supportName, string loadCase, string stepType, double? stepNum,
            double f1, double f2, double f3, double m1, double m2, double m3)
        {
            SupportName = supportName ?? throw new ArgumentNullException(nameof(supportName));
            LoadCase = loadCase ?? throw new ArgumentNullException(nameof(loadCase));
            StepType = stepType ?? ""; StepNum = stepNum;
            F1 = f1; F2 = f2; F3 = f3; M1 = m1; M2 = m2; M3 = m3;
        }

        public string SupportName { get; }
        /// <summary>Load case or combination name.</summary>
        public string LoadCase { get; }
        public string StepType { get; }
        public double? StepNum { get; }
        public double F1 { get; }
        public double F2 { get; }
        public double F3 { get; }
        public double M1 { get; }
        public double M2 { get; }
        public double M3 { get; }
    }

    /// <summary>
    /// Read-only reaction extraction port (Batch 06; FD-02 §4). Same safety rules as <see cref="ISourceReader"/>: no
    /// analysis, unlock, save, unit change or output-selection change. Values are returned in the present units.
    /// </summary>
    public interface IReactionReader : ISourceReader
    {
        OperationResult<IReadOnlyList<SourceSupport>> ReadSupports();
        OperationResult<IReadOnlyList<SourceCombination>> ReadCombinations();
        OperationResult<IReadOnlyList<SourceReactionRow>> ReadReactions(IReadOnlyList<string> supportNames);
    }

    /// <summary>Raw, source-unit reaction snapshot with provenance (content hashed for the KSD store).</summary>
    public sealed class ReactionSnapshot
    {
        public ReactionSnapshot(SourceIdentity identity, string adapter, IReadOnlyList<SourceSupport> supports,
            IReadOnlyList<SourceCombination> combinations, IReadOnlyList<SourceReactionRow> rows, DateTime capturedUtc)
        {
            Identity = identity ?? throw new ArgumentNullException(nameof(identity));
            Adapter = adapter ?? "";
            Supports = supports ?? throw new ArgumentNullException(nameof(supports));
            Combinations = combinations ?? throw new ArgumentNullException(nameof(combinations));
            Rows = rows ?? throw new ArgumentNullException(nameof(rows));
            CapturedUtc = capturedUtc;
        }

        public SourceIdentity Identity { get; }
        public string Adapter { get; }
        public IReadOnlyList<SourceSupport> Supports { get; }
        public IReadOnlyList<SourceCombination> Combinations { get; }
        public IReadOnlyList<SourceReactionRow> Rows { get; }
        public DateTime CapturedUtc { get; }
        /// <summary>"live", "stub" or "simulated": recorded so evidence never confuses the three.</summary>
        public string Origin { get; set; } = "unknown";
        public FileFingerprint? FileBefore { get; set; }
        public FileFingerprint? FileAfter { get; set; }
        /// <summary>R1-CI4: evidence of the isolated-copy run that produced this snapshot; null for any other origin.</summary>
        public IsolatedRunRecord? IsolatedRun { get; set; }
    }
}
