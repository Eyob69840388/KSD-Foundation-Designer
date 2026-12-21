using System;
using System.Collections.Generic;
using System.Linq;
using Ksd.Domain.CodeProfiles;
using Ksd.Domain.Tolerances;
using Ksd.Domain.Units;
using Ksd.Engineering.Concrete;
using Ksd.Engineering.Geotechnical;
using Ksd.Engineering.Loads;

namespace Ksd.Engineering.Pipeline
{
    /// <summary>
    /// F01/F02 module input model (R1 packaging). One object holds the footing geometry, the single constructible reinforcement
    /// arrangement, materials, profile, engineer inputs and the imported combinations. <see cref="Validate"/> lists every input error;
    /// <see cref="ToDesignInput"/> refuses an invalid model, so the pipeline only ever receives consistent calculation inputs.
    /// </summary>
    public abstract class FootingModuleModel
    {
        public string FootingRef { get; set; } = "";
        public Length L { get; set; }
        public Length B { get; set; }
        public Length Thickness { get; set; }
        public ReinforcementLayout Layout { get; set; } = null!;
        public Stress Fck { get; set; }
        public CodeProfile Profile { get; set; } = null!;
        public GeotechnicalInput Geotechnical { get; set; } = new GeotechnicalInput();
        public DetailingInput Detailing { get; set; } = new DetailingInput();
        public InterfaceShearInput Interface { get; set; } = new InterfaceShearInput();
        public SeismicActionBasis SeismicActionBasis { get; set; } = SeismicActionBasis.NotDeclared;
        public string? SeismicActionProvenance { get; set; }
        /// <summary>F02 localized-loading declaration (ignored for F01).</summary>
        public WallLocalizedLoading WallLocalizedLoading { get; set; } = WallLocalizedLoading.NotDeclared;
        public string? WallLocalizedLoadingJustification { get; set; }
        public IReadOnlyList<FootingCombination> Combinations { get; set; } = Array.Empty<FootingCombination>();
        public bool ImportComplete { get; set; } = true;
        public IReadOnlyList<string> ImportFindings { get; set; } = Array.Empty<string>();
        /// <summary>R1-T3b: open-item text when a G_k carried over by a re-import awaits the engineer's confirmation (it is not used); null otherwise.</summary>
        public string? CarriedPermanentLoadItem { get; set; }

        public abstract FoundationType Type { get; }
        /// <summary>Support footprint (column or wall) in footing axes.</summary>
        public abstract ColumnFootprint Support();
        protected abstract IEnumerable<string> ValidateSupport();

        private static bool Pos(Length x) => x.Metre > 0 && !double.IsNaN(x.Metre) && !double.IsInfinity(x.Metre);
        private static bool Same(Length a, Length b) => ToleranceRegistry.Compare("TOL-T01", a, b).Outcome == ComparisonOutcome.Within;

        public IReadOnlyList<string> Validate()
        {
            var e = new List<string>();
            if (string.IsNullOrWhiteSpace(FootingRef)) e.Add("Footing reference required.");
            if (!Pos(L) || !Pos(B) || !Pos(Thickness)) e.Add("L, B and thickness must be finite and positive.");
            if (Profile == null) e.Add("Code profile required.");
            if (!(Fck.Megapascal > 0) || Fck.Megapascal > 50) e.Add("f_ck must be positive and ≤ 50 MPa (R1 domain).");
            if (Layout == null) e.Add("Reinforcement layout required.");
            else
            {
                if (Pos(Thickness) && !Same(Layout.Thickness, Thickness)) e.Add("Layout thickness differs from the footing thickness.");
                if (Pos(L) && Pos(B) && Detailing_.WithActualArrangement(Layout, L, B) == null)
                    e.Add("Reinforcement is not constructible: a layer has fewer than two bars inside the side covers or the mats do not fit in the thickness.");
            }
            if (Combinations == null || Combinations.Count == 0) e.Add("At least one combination required.");
            else
            {
                var ids = Combinations.Select(c => c.Input.LoadCaseId).ToArray();
                if (ids.Any(string.IsNullOrWhiteSpace) || ids.Distinct(StringComparer.Ordinal).Count() != ids.Length) e.Add("Combination IDs must be unique and non-empty.");
                if (Pos(L) && Pos(B) && Pos(Thickness) && Combinations.Any(c => !Same(c.Input.L, L) || !Same(c.Input.B, B) || !Same(c.Input.Thickness, Thickness)))
                    e.Add("Every combination must use the model geometry (L, B, thickness).");
            }
            if (SeismicActionBasis != SeismicActionBasis.NotDeclared && string.IsNullOrWhiteSpace(SeismicActionProvenance))
                e.Add("Seismic action basis declared without provenance.");
            if (Pos(L) && Pos(B)) e.AddRange(ValidateSupport());
            return e;
        }

        public FootingDesignInput ToDesignInput()
        {
            var errors = Validate();
            if (errors.Count > 0) throw new InvalidOperationException("Invalid " + Type + " model: " + string.Join(" ", errors));
            return new FootingDesignInput
            {
                FootingRef = FootingRef, Type = Type, Combinations = Combinations, Support = Support(), Layout = Layout, Fck = Fck, Profile = Profile,
                Geotechnical = Geotechnical, Detailing = Detailing, Interface = Interface, SeismicActionBasis = SeismicActionBasis,
                SeismicActionProvenance = SeismicActionProvenance,
                WallLocalizedLoading = WallLocalizedLoading, WallLocalizedLoadingJustification = WallLocalizedLoadingJustification, ImportComplete = ImportComplete, ImportFindings = ImportFindings,
                CarriedPermanentLoadItem = CarriedPermanentLoadItem,
            };
        }

        public FootingDesignResult Design() => FootingPipeline.Evaluate(ToDesignInput());

        /// <summary>
        /// Copy of this model with new plan, thickness and reinforcement (sizing candidates). Every combination is copied with the same
        /// geometry, so all combinations of a candidate are evaluated consistently. Engineer inputs and the support are unchanged.
        /// </summary>
        public FootingModuleModel WithGeometry(Length l, Length b, Length h, ReinforcementLayout layout)
        {
            var m = (FootingModuleModel)MemberwiseClone();
            m.L = l; m.B = b; m.Thickness = h; m.Layout = layout;
            m.Combinations = (Combinations ?? Array.Empty<FootingCombination>()).Select(c =>
            {
                var x = new FoundationLoadInput();
                foreach (var p in typeof(FoundationLoadInput).GetProperties().Where(p => p.CanRead && p.CanWrite)) p.SetValue(x, p.GetValue(c.Input));
                x.L = l; x.B = b; x.Thickness = h;
                return new FootingCombination(x, c.Situation, c.SlsType);
            }).ToArray();
            return m;
        }

        protected IEnumerable<string> InsidePlan(ColumnFootprint s, string what)
        {
            double L2 = L.Metre / 2, B2 = B.Metre / 2, t = 1e-9;
            if (!(s.Cx.Metre > 0) || !(s.Cy.Metre > 0)) yield return what + " dimensions must be positive.";
            else if (s.X0.Metre - s.Cx.Metre / 2 < -L2 - t || s.X0.Metre + s.Cx.Metre / 2 > L2 + t || s.Y0.Metre - s.Cy.Metre / 2 < -B2 - t || s.Y0.Metre + s.Cy.Metre / 2 > B2 + t)
                yield return what + " must lie within the footing plan.";
        }

        private static class Detailing_
        {
            public static ReinforcementLayout? WithActualArrangement(ReinforcementLayout lay, Length l, Length b) => Concrete.Detailing.WithActualArrangement(lay, l, b);
        }
    }

    /// <summary>F01 isolated column footing (concentric or eccentric column, rectangular plan).</summary>
    public sealed class F01ColumnFootingModel : FootingModuleModel
    {
        public Length ColumnCx { get; set; }
        public Length ColumnCy { get; set; }
        public Length ColumnX0 { get; set; }
        public Length ColumnY0 { get; set; }
        public override FoundationType Type => FoundationType.F01;
        public override ColumnFootprint Support() => new ColumnFootprint(ColumnCx, ColumnCy, ColumnX0, ColumnY0);
        protected override IEnumerable<string> ValidateSupport() => InsidePlan(Support(), "Column");
    }

    /// <summary>F02 isolated rectangular wall footing. The wall runs along X (length) with a thickness across Y.</summary>
    public sealed class F02WallFootingModel : FootingModuleModel
    {
        public Length WallLength { get; set; }
        public Length WallThickness { get; set; }
        public Length WallX0 { get; set; }
        public Length WallY0 { get; set; }
        public override FoundationType Type => FoundationType.F02;
        public override ColumnFootprint Support() => new ColumnFootprint(WallLength, WallThickness, WallX0, WallY0);
        protected override IEnumerable<string> ValidateSupport()
        {
            foreach (var m in InsidePlan(Support(), "Wall")) yield return m;
            if (WallThickness.Metre > 0 && WallLength.Metre < 2 * WallThickness.Metre)
                yield return "Wall length must be at least twice the wall thickness (otherwise model as F01 with a column/pier).";
        }
    }
}
