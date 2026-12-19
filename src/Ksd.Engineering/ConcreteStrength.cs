using System;

namespace Ksd.Engineering.Concrete
{
    /// <summary>
    /// R1-T10 (PO decision P8): mean tensile strength f_ctm. For the grades listed in EN 1992-1-1 Table 3.1 up to C50/60 the tabulated (rounded) value is
    /// used; for any other f_ck ≤ 50 MPa the expression of the same table, 0.30·f_ck^(2/3). CES wording NOT CONFIRMED.
    /// </summary>
    public static class ConcreteStrength
    {
        private static readonly double[] Fck = { 12, 16, 20, 25, 30, 35, 40, 45, 50 };
        private static readonly double[] Tabulated = { 1.6, 1.9, 2.2, 2.6, 2.9, 3.2, 3.5, 3.8, 4.1 };

        private static int Row(double fckMPa) => Array.FindIndex(Fck, f => Math.Abs(f - fckMPa) < 1e-9);

        public static double Fctm(double fckMPa) => Row(fckMPa) is int i && i >= 0 ? Tabulated[i] : 0.30 * Math.Pow(fckMPa, 2.0 / 3.0);

        public static string Basis(double fckMPa) => Row(fckMPa) >= 0 ? "tabulated value for the listed grade (EN 1992-1-1 Table 3.1)" : "0.30·f_ck^(2/3): grade not listed";
    }
}
