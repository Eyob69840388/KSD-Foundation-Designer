using System;
using System.Collections.Generic;
using System.Linq;
using Ksd.Domain.Units;
using Ksd.Engineering.Actions;
using Ksd.Engineering.Contact;

namespace Ksd.Engineering.Loads
{
    /// <summary>Basis for net pressure reporting (FD-03 ETD-02 / E04 §3: block if the reference is undefined).</summary>
    public enum NetPressureBasis
    {
        /// <summary>No reference supplied: net pressure is not reported.</summary>
        NotAvailable,
        /// <summary>σ'v0 computed from explicitly supplied ORIGINAL-ground unit weights and the water table.</summary>
        ComputedOriginalEffectiveOverburden,
        /// <summary>Reference pressure supplied by the geotechnical report (its stated basis).</summary>
        Supplied,
    }

    /// <summary>Rectangular stem / pedestal footprint at founding level, displacing backfill (base-centroid coordinates).</summary>
    public sealed class StemFootprint
    {
        public StemFootprint(Length cx, Length cy, Length x0, Length y0) { Cx = cx; Cy = cy; X0 = x0; Y0 = y0; }
        public Length Cx { get; }
        public Length Cy { get; }
        public Length X0 { get; }
        public Length Y0 { get; }
    }

    /// <summary>
    /// Inputs for one concurrent load case (FD-03 ETD-02, E04 §3). Coordinates: origin at the base plan
    /// centroid on the founding plane, z upward. All factors are explicit (no defaults): they come from the
    /// imported combination. Flags state whether the structural action already contains the foundation
    /// weight, backfill or surcharge, so nothing is counted twice (FD-01 SRS-18).
    /// </summary>
    public sealed class FoundationLoadInput
    {
        public string LoadCaseId { get; set; } = "";
        public Length L { get; set; }
        public Length B { get; set; }
        public Length Thickness { get; set; }
        /// <summary>Depth of the founding plane below finished grade (≥ thickness).</summary>
        public Length FoundingDepth { get; set; }
        public StemFootprint? Stem { get; set; }
        /// <summary>Concrete unit weight (kN/m³) and its source (code-profile P06 value or actual material).</summary>
        public double ConcreteUnitWeight { get; set; }
        public string ConcreteUnitWeightSource { get; set; } = "";
        /// <summary>Backfill unit weight above the water table (kN/m³).</summary>
        public double? BackfillUnitWeight { get; set; }
        /// <summary>Backfill saturated unit weight below the water table (kN/m³).</summary>
        public double? BackfillSaturatedUnitWeight { get; set; }
        /// <summary>Water-table depth below finished grade (null: no groundwater above the founding plane).</summary>
        public Length? WaterTableDepth { get; set; }
        /// <summary>Unit weight of water (kN/m³): explicit input, required when groundwater is present.</summary>
        public double? WaterUnitWeight { get; set; }
        /// <summary>Uniform surcharge on finished grade over the backfill area (kPa).</summary>
        public double Surcharge { get; set; }
        /// <summary>Structural action from the supported member (signed, any point; transferred to the base centroid by D4).</summary>
        public PointAction StructuralAction { get; set; }
        public double PermanentFactor { get; set; } = double.NaN;
        /// <summary>
        /// R1 audit CI-6 (AUD-R1-005), opt-in: γ_G,inf for the stabilising permanent actions (foundation concrete and backfill added by KSD)
        /// on the GT02 sliding resistance side. Null (default): the combination's <see cref="PermanentFactor"/> is used (unchanged behaviour;
        /// which rule R1 adopts is a PO decision). It never changes the action side, bearing or structural checks.
        /// </summary>
        public double? FavourablePermanentFactor { get; set; }
        /// <summary>
        /// AUD-R1-020, optional: characteristic PERMANENT part G_k of the column force at the support–footing joint (kN, compression +),
        /// excluding foundation, backfill and surcharge weight. With <see cref="PermanentFactor"/> it splits the combination's factored N
        /// into γ_G·G_k and a variable remainder, so RC09 can use the minimum normal force acting with the shear (CES 149 §6.2.5(1)).
        /// Null (default) or without provenance: the split is not known and RC09 takes σ_n = 0. Used by RC09 only.
        /// </summary>
        public double? ColumnPermanentCharacteristicKN { get; set; }
        /// <summary>AUD-R1-020: source of <see cref="ColumnPermanentCharacteristicKN"/> (required for it to be used).</summary>
        public string? ColumnPermanentProvenance { get; set; }
        public double SurchargeFactor { get; set; } = double.NaN;
        public double UpliftFactor { get; set; } = double.NaN;
        public bool? StructuralActionIncludesFoundationWeight { get; set; }
        public bool? StructuralActionIncludesBackfill { get; set; }
        public bool? StructuralActionIncludesSurcharge { get; set; }
        /// <summary>
        /// R1 audit CI-10 (AUD-R1-012), opt-in declaration for the stem/pedestal concrete between the slab top and finished grade
        /// (γc·A_stem·(D_f − h)). Null (default): unchanged R1 assumption that the structural action includes it (not added).
        /// False: KSD adds it (permanent factor, at the stem centroid, also in the punching column force). True: declared included.
        /// </summary>
        public bool? StructuralActionIncludesStemWeight { get; set; }
        public NetPressureBasis NetBasis { get; set; } = NetPressureBasis.NotAvailable;
        public double? SuppliedNetReference { get; set; }
        public double? OriginalSoilUnitWeight { get; set; }
        public double? OriginalSoilSaturatedUnitWeight { get; set; }
    }

    /// <summary>One vertical load contribution (down-positive kN) with its point, factor and inclusion status.</summary>
    public sealed class LoadContribution
    {
        internal LoadContribution(string name, double characteristicKN, double factor, double x, double y, bool addedToResultant, string note)
        {
            Name = name; CharacteristicKN = characteristicKN; Factor = factor; X = x; Y = y; AddedToResultant = addedToResultant; Note = note;
        }

        public string Name { get; }
        /// <summary>Characteristic vertical force, positive downward (uplift negative).</summary>
        public double CharacteristicKN { get; }
        public double Factor { get; }
        public double DesignKN => CharacteristicKN * Factor;
        public double X { get; }
        public double Y { get; }
        /// <summary>False when the structural action already contains it (reported, not added again).</summary>
        public bool AddedToResultant { get; }
        public string Note { get; }
    }

    public sealed class LoadAccountingResult
    {
        public bool IsValid { get; internal set; }
        /// <summary>
        /// True when the inputs passed validation and every action was accounted into a finite resultant on the
        /// founding plane (contributions and <see cref="EffectiveResultant"/> are complete). Independent of the
        /// compression-only contact solution: a legitimate uplift/overturning case has ActionsAccounted = true and
        /// IsValid = false. EQU/UPL use this; bearing/structural checks require <see cref="IsValid"/>.
        /// </summary>
        public bool ActionsAccounted { get; internal set; }
        public string Detail { get; internal set; } = "";
        public string LoadCaseId { get; internal set; } = "";
        public IReadOnlyList<LoadContribution> Contributions { get; internal set; } = Array.Empty<LoadContribution>();
        public IReadOnlyList<string> Assumptions { get; internal set; } = Array.Empty<string>();
        /// <summary>Resultant of all added contributions about the base centroid on the founding plane (incl. uplift).</summary>
        public PointAction EffectiveResultant { get; internal set; }
        /// <summary>Total downward vertical force before water uplift (kN).</summary>
        public double TotalVerticalKN { get; internal set; }
        /// <summary>Design water uplift on the base (kN, upward).</summary>
        public double UpliftKN { get; internal set; }
        /// <summary>Design water pressure on the base u (kPa).</summary>
        public double BaseWaterPressure { get; internal set; }
        /// <summary>Characteristic (unfactored) water pressure at the founding level u0 = γw·hw (kPa); 0 when dry.</summary>
        public double CharacteristicBaseWaterPressure { get; internal set; }
        /// <summary>Effective (skeleton) vertical force N' = total − uplift (kN): the D5 input.</summary>
        public double EffectiveVerticalKN { get; internal set; }
        public RectangularContactInput? ContactInput { get; internal set; }
        public ContactResult? Contact { get; internal set; }
        /// <summary>Gross total base pressure = effective contact pressure + base water pressure (kPa).</summary>
        public double GrossMaxPressure { get; internal set; }
        public double GrossAveragePressure { get; internal set; }
        /// <summary>Net pressure = effective contact pressure − net reference (kPa); null when the basis is not available.</summary>
        public double? NetMaxPressure { get; internal set; }
        public double? NetAveragePressure { get; internal set; }
        public double? NetReference { get; internal set; }
        public string NetBasisNote { get; internal set; } = "";
        /// <summary>Design downward distributed loads used for structural cuts (kPa): slab over the whole plan;
        /// backfill and surcharge outside the stem footprint (always computed from geometry, even when the
        /// structural action already includes them in its vertical force).</summary>
        public double SlabDownwardPressure { get; internal set; }
        public double BackfillDownwardPressure { get; internal set; }
        public double SurchargeDownwardPressure { get; internal set; }
        public StemFootprint? Stem { get; internal set; }
        public Length Thickness { get; internal set; }
        /// <summary>
        /// Design column (loaded-area) force at the top of the foundation, kN down + (punching load basis, RC06).
        /// = vertical structural action − design weights the structural action already includes (foundation,
        /// backfill, surcharge), taken with the declared combination factors. Consistent with
        /// <see cref="StructuralUpwardForce"/>: the structural upward force over the whole plan equals this value.
        /// </summary>
        public double ColumnLoadKN { get; internal set; }
        public Length L { get; internal set; }
        public Length B { get; internal set; }
        /// <summary>
        /// R1 audit CI-1: the imported structural action exactly as supplied (design values, its own point). Used to derive the
        /// action at the column–slab interface (slab top), which decides the punching scope (CES 149 §6.4.3(3): the moment
        /// transferred from the column to the slab, not the base resultant).
        /// </summary>
        public PointAction StructuralAction { get; internal set; }
        /// <summary>R1 audit CI-6: opt-in γ_G,inf for the GT02 resistance side (null: not applied).</summary>
        public double? FavourablePermanentFactor { get; internal set; }
        /// <summary>AUD-R1-020: the combination's permanent factor γ_G, and the declared permanent column force with its source (RC09 only).</summary>
        public double PermanentFactor { get; internal set; }
        public double? ColumnPermanentCharacteristicKN { get; internal set; }
        public string? ColumnPermanentProvenance { get; internal set; }

        /// <summary>
        /// Integral of the STRUCTURAL net upward pressure (gross total reaction − actual distributed downward
        /// loads; ETD-02/E04 §3) over the axis-aligned rectangle [x0,x1]×[y0,y1] clipped to the base (kN).
        /// Not the geotechnical net pressure.
        /// </summary>
        public double StructuralUpwardForce(double x0, double x1, double y0, double y1)
        {
            if (!IsValid || Contact == null || !Contact.IsMathematicallyValid) throw new InvalidOperationException("No valid contact solution.");
            double L2 = L.Metre / 2, B2 = B.Metre / 2;
            x0 = Math.Max(x0, -L2); x1 = Math.Min(x1, L2); y0 = Math.Max(y0, -B2); y1 = Math.Min(y1, B2);
            if (!(x1 > x0) || !(y1 > y0)) return 0;
            // effective contact pressure over contact polygon ∩ rectangle
            IReadOnlyList<PlanPoint> poly = Contact.ContactPolygon;
            poly = RigidContactSolver.Clip(poly, -x0, 1, 0);
            poly = RigidContactSolver.Clip(poly, x1, -1, 0);
            poly = RigidContactSolver.Clip(poly, -y0, 0, 1);
            poly = RigidContactSolver.Clip(poly, y1, 0, -1);
            var m = RigidContactSolver.Moments(poly);
            double eff = Contact.CoefA * m[0] + Contact.CoefBx * m[1] + Contact.CoefBy * m[2];
            double area = (x1 - x0) * (y1 - y0);
            double stemArea = 0;
            if (Stem != null)
            {
                double sx0 = Stem.X0.Metre - Stem.Cx.Metre / 2, sx1 = Stem.X0.Metre + Stem.Cx.Metre / 2;
                double sy0 = Stem.Y0.Metre - Stem.Cy.Metre / 2, sy1 = Stem.Y0.Metre + Stem.Cy.Metre / 2;
                stemArea = Math.Max(0, Math.Min(x1, sx1) - Math.Max(x0, sx0)) * Math.Max(0, Math.Min(y1, sy1) - Math.Max(y0, sy0));
            }
            return eff + (BaseWaterPressure - SlabDownwardPressure) * area - (BackfillDownwardPressure + SurchargeDownwardPressure) * (area - stemArea);
        }

        /// <summary>
        /// First moment of the STRUCTURAL net upward pressure over [x0,x1]×[y0,y1] (clipped to the base) about the
        /// line coordinate = <paramref name="about"/> parallel to the other axis: ∫ p_struct·(c − about) dA (kN·m),
        /// with c = x for <paramref name="aboutXCoordinate"/> = true, else c = y. Exact polygon integrals (FD-03 ETD-05).
        /// </summary>
        public double StructuralUpwardMoment(double x0, double x1, double y0, double y1, bool aboutXCoordinate, double about)
        {
            if (!IsValid || Contact == null || !Contact.IsMathematicallyValid) throw new InvalidOperationException("No valid contact solution.");
            if (double.IsNaN(about) || double.IsInfinity(about)) throw new ArgumentOutOfRangeException(nameof(about));
            double L2 = L.Metre / 2, B2 = B.Metre / 2;
            x0 = Math.Max(x0, -L2); x1 = Math.Min(x1, L2); y0 = Math.Max(y0, -B2); y1 = Math.Min(y1, B2);
            if (!(x1 > x0) || !(y1 > y0)) return 0;
            IReadOnlyList<PlanPoint> poly = Contact.ContactPolygon;
            poly = RigidContactSolver.Clip(poly, -x0, 1, 0);
            poly = RigidContactSolver.Clip(poly, x1, -1, 0);
            poly = RigidContactSolver.Clip(poly, -y0, 0, 1);
            poly = RigidContactSolver.Clip(poly, y1, 0, -1);
            var m = RigidContactSolver.Moments(poly);   // [A, ∫x, ∫y, ∫x², ∫xy, ∫y²]
            double a = Contact.CoefA, bx = Contact.CoefBx, by = Contact.CoefBy, c = about;
            double eff = aboutXCoordinate
                ? a * (m[1] - c * m[0]) + bx * (m[3] - c * m[1]) + by * (m[4] - c * m[2])
                : a * (m[2] - c * m[0]) + bx * (m[4] - c * m[1]) + by * (m[5] - c * m[2]);
            double RectMoment(double rx0, double rx1, double ry0, double ry1)
            {
                if (!(rx1 > rx0) || !(ry1 > ry0)) return 0;
                double ar = (rx1 - rx0) * (ry1 - ry0);
                return ar * ((aboutXCoordinate ? (rx0 + rx1) / 2 : (ry0 + ry1) / 2) - c);
            }
            double full = RectMoment(x0, x1, y0, y1), stem = 0;
            if (Stem != null)
            {
                double sx0 = Stem.X0.Metre - Stem.Cx.Metre / 2, sx1 = Stem.X0.Metre + Stem.Cx.Metre / 2;
                double sy0 = Stem.Y0.Metre - Stem.Cy.Metre / 2, sy1 = Stem.Y0.Metre + Stem.Cy.Metre / 2;
                stem = RectMoment(Math.Max(x0, sx0), Math.Min(x1, sx1), Math.Max(y0, sy0), Math.Min(y1, sy1));
            }
            return eff + (BaseWaterPressure - SlabDownwardPressure) * full - (BackfillDownwardPressure + SurchargeDownwardPressure) * (full - stem);
        }
    }

    /// <summary>
    /// Foundation load accounting (FD-03 ETD-02; E04 §3). Total-stress convention: saturated soil weights plus
    /// explicit water pressure on the base (never also a buoyant weight). Lateral water and earth pressures on
    /// the sides are taken as self-balancing (rectangular, symmetric embedment) and are not included.
    /// The geotechnical bearing check is NOT performed here.
    /// </summary>
    public static class FoundationLoadAccounting
    {
        public const string StemWeightName = "Stem/pedestal concrete self-weight";
        public static LoadAccountingResult Evaluate(FoundationLoadInput i)
        {
            if (i == null) throw new ArgumentNullException(nameof(i));
            var r = new LoadAccountingResult { LoadCaseId = i.LoadCaseId, L = i.L, B = i.B, Stem = i.Stem, Thickness = i.Thickness, StructuralAction = i.StructuralAction, FavourablePermanentFactor = i.FavourablePermanentFactor,
                PermanentFactor = i.PermanentFactor, ColumnPermanentCharacteristicKN = i.ColumnPermanentCharacteristicKN, ColumnPermanentProvenance = i.ColumnPermanentProvenance };
            string? err = Validate(i);
            if (err != null) { r.Detail = err; return r; }

            double L = i.L.Metre, B = i.B.Metre, h = i.Thickness.Metre, Df = i.FoundingDepth.Metre, A = L * B;
            double hb = Df - h;
            double sA = 0, sx = 0, sy = 0;
            if (i.Stem != null) { sA = i.Stem.Cx.Metre * i.Stem.Cy.Metre; sx = i.Stem.X0.Metre; sy = i.Stem.Y0.Metre; }
            double Abf = A - sA;
            double dw = i.WaterTableDepth?.Metre ?? double.PositiveInfinity;
            var assumptions = new List<string>
            {
                "Total-stress convention: saturated backfill below the water table plus explicit water pressure on the base; no buoyant weight.",
                "Lateral earth and water pressures on the foundation sides are self-balancing and not included.",
                "Stem/pedestal and column weight are part of the structural action; the stem only displaces backfill.",
                "Geotechnical bearing resistance is not checked here (separate check; allowable pressure is not ULS resistance).",
            };
            if (sA > 0) assumptions.Add($"EV-02B: backfill and surcharge act on A − A_stem; the support footprint A_stem = {sA:R} m² is concrete, not soil (no double counting).");
            else assumptions.Add("EV-02B: no support footprint supplied: backfill and surcharge act on the full plan (historical basis; not the corrected EV-02B volume).");
            var contributions = new List<LoadContribution>();
            var actions = new List<PointAction>();

            // structural action, transferred by D4 (TransferTo inside Resultant) to the base centroid on the founding plane
            actions.Add(i.StructuralAction);
            var sAt = LoadTransfer.Resultant(new[] { i.StructuralAction }, Point3.Origin);
            contributions.Add(new LoadContribution("Structural action (vertical)", -sAt.F.KN.Z, 1.0, sAt.At.M.X, sAt.At.M.Y, true,
                "Imported combination action, already factored; moments transferred to the founding plane with r × F (D4)."));

            void AddVertical(string name, double wk, double factor, double x, double y, bool alreadyIncluded, string note)
            {
                contributions.Add(new LoadContribution(name, wk, factor, x, y, !alreadyIncluded,
                    alreadyIncluded ? note + " Already included in the structural action: reported, not added again." : note));
                if (!alreadyIncluded && wk * factor != 0)
                    actions.Add(new PointAction(new Point3(x, y, 0), new ForceVector(0, 0, -wk * factor), new MomentVector(0, 0, 0), name));
            }

            // concrete slab
            double Wc = i.ConcreteUnitWeight * A * h;
            AddVertical("Foundation concrete self-weight", Wc, i.PermanentFactor, 0, 0, i.StructuralActionIncludesFoundationWeight!.Value,
                $"γc·L·B·h = {i.ConcreteUnitWeight:R}·{L:R}·{B:R}·{h:R} ({i.ConcreteUnitWeightSource}).");

            // backfill (above and below water table)
            double hbAbove = Math.Min(hb, Math.Max(0, dw)), hbBelow = hb - hbAbove;
            double gB = i.BackfillUnitWeight ?? 0, gBs = i.BackfillSaturatedUnitWeight ?? 0;
            double wBf = gB * hbAbove + gBs * hbBelow;       // kPa over backfill area
            double bx = Abf > 0 ? -sA * sx / Abf : 0, by = Abf > 0 ? -sA * sy / Abf : 0;
            double Wb = wBf * Abf;
            AddVertical("Backfill weight", Wb, i.PermanentFactor, bx, by, i.StructuralActionIncludesBackfill!.Value,
                $"(γ·{hbAbove:R} + γsat·{hbBelow:R})·(A − A_stem) with γ = {gB:R}, γsat = {gBs:R} kN/m³, A − A_stem = {Abf:R} m².");

            // stem/pedestal concrete (R1 audit CI-10, opt-in declaration)
            if (i.Stem != null && hb > 0 && i.StructuralActionIncludesStemWeight.HasValue)
            {
                double Wst = i.ConcreteUnitWeight * sA * hb;
                AddVertical(StemWeightName, Wst, i.PermanentFactor, sx, sy, i.StructuralActionIncludesStemWeight.Value,
                    $"γc·A_stem·(D_f − h) = {i.ConcreteUnitWeight:R}·{sA:R}·{hb:R} (R1 audit CI-10).");
                if (!i.StructuralActionIncludesStemWeight.Value)
                    assumptions[assumptions.FindIndex(a => a.StartsWith("Stem/pedestal and column weight"))] =
                        "Stem/pedestal weight between the slab top and finished grade is added by KSD (engineer declaration, R1 audit CI-10); column weight above grade is part of the structural action.";
            }

            // surcharge
            double Ws = i.Surcharge * Abf;
            AddVertical("Surcharge on backfill", Ws, i.SurchargeFactor, bx, by, i.StructuralActionIncludesSurcharge!.Value,
                $"q·(A − A_stem) = {i.Surcharge:R}·{Abf:R}.");

            // water pressure on the base
            double hw = Math.Max(0, Df - dw);
            double u = hw > 0 ? i.WaterUnitWeight!.Value * hw : 0;
            double U = u * A;
            if (U > 0)
            {
                contributions.Add(new LoadContribution("Water uplift on base", -U, i.UpliftFactor, 0, 0, true,
                    $"γw·hw·A = {i.WaterUnitWeight:R}·{hw:R}·{A:R} (upward)."));
                actions.Add(new PointAction(Point3.Origin, new ForceVector(0, 0, U * i.UpliftFactor), new MomentVector(0, 0, 0), "uplift"));
            }

            var res = LoadTransfer.Resultant(actions, Point3.Origin);
            r.EffectiveResultant = res;
            r.UpliftKN = U * i.UpliftFactor;
            r.BaseWaterPressure = u * i.UpliftFactor;
            r.CharacteristicBaseWaterPressure = u;
            r.EffectiveVerticalKN = -res.F.KN.Z;
            r.TotalVerticalKN = r.EffectiveVerticalKN + r.UpliftKN;
            r.SlabDownwardPressure = i.PermanentFactor * i.ConcreteUnitWeight * h;
            r.BackfillDownwardPressure = i.PermanentFactor * wBf;
            r.SurchargeDownwardPressure = i.SurchargeFactor * i.Surcharge;
            r.Contributions = contributions;
            // the stem/pedestal weight bears on the slab through the support: it stays in (or is added to) the punching column force
            r.ColumnLoadKN = contributions[0].DesignKN - contributions.Skip(1).Where(c => !c.AddedToResultant && c.Name != StemWeightName).Sum(c => c.DesignKN)
                + contributions.Where(c => c.AddedToResultant && c.Name == StemWeightName).Sum(c => c.DesignKN);
            if (contributions.Skip(1).Any(c => !c.AddedToResultant))
                assumptions.Add("Weights declared as included in the structural action are removed from it with the declared combination factors to obtain the column force (punching load basis).");
            r.Assumptions = assumptions;

            r.ActionsAccounted = new[] { res.F.KN.X, res.F.KN.Y, res.F.KN.Z, res.M.KNm.X, res.M.KNm.Y, res.M.KNm.Z }.All(v => !double.IsNaN(v) && !double.IsInfinity(v))
                && contributions.All(c => !double.IsNaN(c.DesignKN) && !double.IsInfinity(c.DesignKN));
            r.ContactInput = RectangularContactInput.FromResultantAtBaseCentroid(i.L, i.B, res);
            r.Contact = RigidContactSolver.Solve(r.ContactInput);
            if (!r.Contact.IsMathematicallyValid)
            {
                r.Detail = "Contact solution not valid: " + r.Contact.Status + " — " + r.Contact.Detail;
                return r;
            }
            r.GrossMaxPressure = r.Contact.MaxPressure.Kilopascal + r.BaseWaterPressure;
            r.GrossAveragePressure = r.EffectiveVerticalKN / A + r.BaseWaterPressure;

            // net pressure (geotechnical convention; separate from structural pressures)
            switch (i.NetBasis)
            {
                case NetPressureBasis.Supplied:
                    r.NetReference = i.SuppliedNetReference!.Value;
                    r.NetBasisNote = "Net reference supplied by the geotechnical report; compare only on the report's basis.";
                    break;
                case NetPressureBasis.ComputedOriginalEffectiveOverburden:
                {
                    double g0 = i.OriginalSoilUnitWeight!.Value, g0s = i.OriginalSoilSaturatedUnitWeight ?? 0;
                    double above = Math.Min(Df, Math.Max(0, dw)), below = Df - above;
                    double sigma = g0 * above + g0s * below, u0 = below > 0 ? i.WaterUnitWeight!.Value * below : 0;
                    r.NetReference = sigma - u0;
                    r.NetBasisNote = $"σ'v0 = γ0·{above:R} + γ0,sat·{below:R} − γw·{below:R} (original ground, unfactored).";
                    break;
                }
                default:
                    r.NetBasisNote = "Net pressure NOT AVAILABLE: no net reference basis supplied (ETD-02: block if undefined).";
                    break;
            }
            if (r.NetReference.HasValue)
            {
                r.NetMaxPressure = r.Contact.MaxPressure.Kilopascal - r.NetReference.Value;
                r.NetAveragePressure = r.EffectiveVerticalKN / A - r.NetReference.Value;
            }
            r.IsValid = true;
            r.Detail = "Load accounting complete.";
            return r;
        }

        private static string? Validate(FoundationLoadInput i)
        {
            bool Pos(double v) => v > 0 && !double.IsInfinity(v);
            bool NonNeg(double v) => v >= 0 && !double.IsInfinity(v);
            if (string.IsNullOrWhiteSpace(i.LoadCaseId)) return "Load case ID required.";
            if (!Pos(i.L.Metre) || !Pos(i.B.Metre) || !Pos(i.Thickness.Metre)) return "L, B and thickness must be positive.";
            if (i.FoundingDepth.Metre < i.Thickness.Metre) return "Founding depth must be at least the foundation thickness.";
            if (i.Stem != null)
            {
                // EV-02B / EV02-T07: the displaced volume must lie within the backfill prism (no negative soil volume); other geometry needs
                // explicit engineer-supplied volumes and is outside R1.
                double sx = i.Stem.Cx.Metre, sy = i.Stem.Cy.Metre, x0 = i.Stem.X0.Metre, y0 = i.Stem.Y0.Metre, t = 1e-9;
                if (!Pos(sx) || !Pos(sy) || double.IsNaN(x0) || double.IsInfinity(x0) || double.IsNaN(y0) || double.IsInfinity(y0))
                    return "Stem footprint dimensions must be finite and positive and its position finite (EV-02B).";
                if (Math.Abs(x0) + sx / 2 > i.L.Metre / 2 + t || Math.Abs(y0) + sy / 2 > i.B.Metre / 2 + t)
                    return "Stem footprint must lie within the foundation plan (EV-02B: no negative soil volume; other geometry needs engineer-supplied volumes).";
            }
            if (!Pos(i.ConcreteUnitWeight) || string.IsNullOrWhiteSpace(i.ConcreteUnitWeightSource)) return "Concrete unit weight and its source are required.";
            foreach (var (f, n) in new[] { (i.PermanentFactor, "permanent"), (i.SurchargeFactor, "surcharge"), (i.UpliftFactor, "uplift") })
                if (!NonNeg(f)) return $"Explicit non-negative {n} factor required (from the imported combination).";
            if (i.FavourablePermanentFactor is double gInf && !(NonNeg(gInf) && gInf <= i.PermanentFactor))
                return "Favourable permanent factor γ_G,inf must be finite, ≥ 0 and not greater than the combination's permanent factor (R1 audit CI-6).";
            if (i.ColumnPermanentCharacteristicKN is double gk && (double.IsNaN(gk) || double.IsInfinity(gk)))
                return "Permanent part of the column force must be finite when supplied (AUD-R1-020).";
            if (i.StructuralActionIncludesFoundationWeight == null || i.StructuralActionIncludesBackfill == null || i.StructuralActionIncludesSurcharge == null)
                return "State whether the structural action already includes foundation weight, backfill and surcharge (no double counting).";
            if (!NonNeg(i.Surcharge)) return "Surcharge must be ≥ 0.";
            double hb = i.FoundingDepth.Metre - i.Thickness.Metre;
            double dw = i.WaterTableDepth?.Metre ?? double.PositiveInfinity;
            if (i.WaterTableDepth.HasValue && i.WaterTableDepth.Value.Metre < 0) return "Water-table depth must be ≥ 0 (below finished grade).";
            if (hb > 0 && (i.BackfillUnitWeight == null || !NonNeg(i.BackfillUnitWeight.Value))) return "Backfill unit weight required when backfill exists.";
            if (hb > dw && (i.BackfillSaturatedUnitWeight == null || !NonNeg(i.BackfillSaturatedUnitWeight.Value))) return "Saturated backfill unit weight required below the water table.";
            if (dw < i.FoundingDepth.Metre && (i.WaterUnitWeight == null || !Pos(i.WaterUnitWeight.Value))) return "Unit weight of water required when groundwater is above the founding plane.";
            if (i.Stem != null)
            {
                double L2 = i.L.Metre / 2, B2 = i.B.Metre / 2;
                if (!Pos(i.Stem.Cx.Metre) || !Pos(i.Stem.Cy.Metre)) return "Stem dimensions must be positive.";
                if (Math.Abs(i.Stem.X0.Metre) + i.Stem.Cx.Metre / 2 > L2 || Math.Abs(i.Stem.Y0.Metre) + i.Stem.Cy.Metre / 2 > B2)
                    return "Stem footprint must lie within the base.";
            }
            if (i.NetBasis == NetPressureBasis.Supplied && (i.SuppliedNetReference == null || double.IsNaN(i.SuppliedNetReference.Value) || double.IsInfinity(i.SuppliedNetReference.Value)))
                return "Supplied net reference value required.";
            if (i.NetBasis == NetPressureBasis.ComputedOriginalEffectiveOverburden)
            {
                if (i.OriginalSoilUnitWeight == null || !NonNeg(i.OriginalSoilUnitWeight.Value)) return "Original-ground unit weight required for computed net reference.";
                if (dw < i.FoundingDepth.Metre && (i.OriginalSoilSaturatedUnitWeight == null || !NonNeg(i.OriginalSoilSaturatedUnitWeight.Value)))
                    return "Original-ground saturated unit weight required below the water table.";
            }
            return null;
        }
    }
}
