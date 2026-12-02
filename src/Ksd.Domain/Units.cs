using System;
using System.Globalization;

namespace Ksd.Domain.Units
{
    /// <summary>
    /// Strongly typed engineering quantities (FD-02 §3: global kN, m, kPa; section N, mm, MPa).
    ///
    /// Precision policy: a quantity keeps the value and unit it was created with. Conversion is a
    /// single multiplication or division by an exact power of ten, computed only when a value is
    /// requested in another unit, so no value is ever rounded to a display precision and a value read
    /// back in its own unit is bit-identical. A round trip through another unit is accurate to
    /// IEEE-754 rounding of one operation each way (relative error ≤ 2 ulp), which is documented and tested.
    /// Every constructor rejects NaN and infinities ("validated conversions").
    /// </summary>
    /// <summary>
    /// HashPolicy: equality compares values after exact power-of-ten conversion. A value converted
    /// across units can differ in the last bit from a direct construction, so any unit-dependent hash
    /// could break the Equals/GetHashCode contract. Quantities are not intended as hash keys; the hash
    /// is therefore constant (correct, if slow, in hashed collections).
    /// </summary>
    internal static class Guard
    {
        public static double Finite(double v, string what)
        {
            if (double.IsNaN(v) || double.IsInfinity(v))
                throw new ArgumentOutOfRangeException(what, v, $"{what} must be a finite number.");
            return v;
        }

        /// <summary>Exact power-of-ten scaling: multiply for positive exponents, divide for negative.</summary>
        public static double Scale(double v, int pow10)
        {
            if (pow10 == 0) return v;
            double f = Pow10(Math.Abs(pow10));
            return pow10 > 0 ? v * f : v / f;
        }

        private static double Pow10(int n)
        {
            // Powers of ten up to 1e22 are exactly representable in binary64.
            double r = 1.0;
            for (int i = 0; i < n; i++) r *= 10.0;
            return r;
        }
    }

    public enum ForceUnit { Newton = 0, Kilonewton = 3 }
    public enum LengthUnit { Millimetre = -3, Metre = 0 }
    public enum MomentUnit { NewtonMillimetre = 0, KilonewtonMetre = 6 }            // relative to N·mm
    public enum StressUnit { Kilopascal = 3, Megapascal = 6 }                          // relative to Pa; MPa = N/mm², kPa = kN/m²
    public enum AreaUnit { SquareMillimetre = -6, SquareMetre = 0 }
    public enum LineLoadUnit { NewtonPerMillimetre = 0, KilonewtonPerMetre = 1 }     // N/mm == kN/m numerically; enum value is a tag, factor 1

    public readonly struct Force : IEquatable<Force>, IComparable<Force>
    {
        public double Value { get; }
        public ForceUnit Unit { get; }
        public Force(double value, ForceUnit unit) { Value = Guard.Finite(value, "Force"); Unit = unit; }
        public static Force Kilonewtons(double v) => new Force(v, ForceUnit.Kilonewton);
        public static Force Newtons(double v) => new Force(v, ForceUnit.Newton);
        public double In(ForceUnit u) => u == Unit ? Value : Guard.Scale(Value, (int)Unit - (int)u);
        public double Kilonewton => In(ForceUnit.Kilonewton);
        public double Newton => In(ForceUnit.Newton);
        public static Force operator +(Force a, Force b) => new Force(a.Value + b.In(a.Unit), a.Unit);
        public static Force operator -(Force a, Force b) => new Force(a.Value - b.In(a.Unit), a.Unit);
        public static Force operator -(Force a) => new Force(-a.Value, a.Unit);
        public static Force operator *(Force a, double k) => new Force(a.Value * Guard.Finite(k, "factor"), a.Unit);
        public static Force operator *(double k, Force a) => a * k;
        public static Moment operator *(Force f, Length l) => Moment.KilonewtonMetres(f.Kilonewton * l.Metre);
        public static Stress operator /(Force f, Area a)
        {
            if (a.SquareMetre == 0) throw new DivideByZeroException("Area is zero.");
            return Stress.Kilopascals(f.Kilonewton / a.SquareMetre);
        }
        public bool Equals(Force o) => o.In(Unit) == Value;
        public override bool Equals(object? o) => o is Force f && Equals(f);
        public override int GetHashCode() => 0; // see HashPolicy
        public int CompareTo(Force o) => Value.CompareTo(o.In(Unit));
        public static bool operator <(Force a, Force b) => a.CompareTo(b) < 0;
        public static bool operator >(Force a, Force b) => a.CompareTo(b) > 0;
        public static bool operator <=(Force a, Force b) => a.CompareTo(b) <= 0;
        public static bool operator >=(Force a, Force b) => a.CompareTo(b) >= 0;
        public override string ToString() => Value.ToString("R", CultureInfo.InvariantCulture) + (Unit == ForceUnit.Kilonewton ? " kN" : " N");
    }

    public readonly struct Length : IEquatable<Length>, IComparable<Length>
    {
        public double Value { get; }
        public LengthUnit Unit { get; }
        public Length(double value, LengthUnit unit) { Value = Guard.Finite(value, "Length"); Unit = unit; }
        public static Length Metres(double v) => new Length(v, LengthUnit.Metre);
        public static Length Millimetres(double v) => new Length(v, LengthUnit.Millimetre);
        public double In(LengthUnit u) => u == Unit ? Value : Guard.Scale(Value, (int)Unit - (int)u);
        public double Metre => In(LengthUnit.Metre);
        public double Millimetre => In(LengthUnit.Millimetre);
        public static Length operator +(Length a, Length b) => new Length(a.Value + b.In(a.Unit), a.Unit);
        public static Length operator -(Length a, Length b) => new Length(a.Value - b.In(a.Unit), a.Unit);
        public static Length operator -(Length a) => new Length(-a.Value, a.Unit);
        public static Length operator *(Length a, double k) => new Length(a.Value * Guard.Finite(k, "factor"), a.Unit);
        public static Area operator *(Length a, Length b) => Area.SquareMetres(a.Metre * b.Metre);
        public bool Equals(Length o) => o.In(Unit) == Value;
        public override bool Equals(object? o) => o is Length l && Equals(l);
        public override int GetHashCode() => 0; // see HashPolicy
        public int CompareTo(Length o) => Value.CompareTo(o.In(Unit));
        public static bool operator <(Length a, Length b) => a.CompareTo(b) < 0;
        public static bool operator >(Length a, Length b) => a.CompareTo(b) > 0;
        public static bool operator <=(Length a, Length b) => a.CompareTo(b) <= 0;
        public static bool operator >=(Length a, Length b) => a.CompareTo(b) >= 0;
        public override string ToString() => Value.ToString("R", CultureInfo.InvariantCulture) + (Unit == LengthUnit.Metre ? " m" : " mm");
    }

    public readonly struct Moment : IEquatable<Moment>, IComparable<Moment>
    {
        public double Value { get; }
        public MomentUnit Unit { get; }
        public Moment(double value, MomentUnit unit) { Value = Guard.Finite(value, "Moment"); Unit = unit; }
        public static Moment KilonewtonMetres(double v) => new Moment(v, MomentUnit.KilonewtonMetre);
        public static Moment NewtonMillimetres(double v) => new Moment(v, MomentUnit.NewtonMillimetre);
        public double In(MomentUnit u) => u == Unit ? Value : Guard.Scale(Value, (int)Unit - (int)u);
        public double KilonewtonMetre => In(MomentUnit.KilonewtonMetre);
        public double NewtonMillimetre => In(MomentUnit.NewtonMillimetre);
        public static Moment operator +(Moment a, Moment b) => new Moment(a.Value + b.In(a.Unit), a.Unit);
        public static Moment operator -(Moment a, Moment b) => new Moment(a.Value - b.In(a.Unit), a.Unit);
        public static Moment operator -(Moment a) => new Moment(-a.Value, a.Unit);
        public static Moment operator *(Moment a, double k) => new Moment(a.Value * Guard.Finite(k, "factor"), a.Unit);
        public static Force operator /(Moment m, Length l)
        {
            if (l.Metre == 0) throw new DivideByZeroException("Lever arm is zero.");
            return Force.Kilonewtons(m.KilonewtonMetre / l.Metre);
        }
        public bool Equals(Moment o) => o.In(Unit) == Value;
        public override bool Equals(object? o) => o is Moment m && Equals(m);
        public override int GetHashCode() => 0; // see HashPolicy
        public int CompareTo(Moment o) => Value.CompareTo(o.In(Unit));
        public static bool operator <(Moment a, Moment b) => a.CompareTo(b) < 0;
        public static bool operator >(Moment a, Moment b) => a.CompareTo(b) > 0;
        public static bool operator <=(Moment a, Moment b) => a.CompareTo(b) <= 0;
        public static bool operator >=(Moment a, Moment b) => a.CompareTo(b) >= 0;
        public override string ToString() => Value.ToString("R", CultureInfo.InvariantCulture) + (Unit == MomentUnit.KilonewtonMetre ? " kN·m" : " N·mm");
    }

    /// <summary>Stress or pressure. kPa = kN/m² (soil pressure); MPa = N/mm² (section stress).</summary>
    public readonly struct Stress : IEquatable<Stress>, IComparable<Stress>
    {
        public double Value { get; }
        public StressUnit Unit { get; }
        public Stress(double value, StressUnit unit) { Value = Guard.Finite(value, "Stress"); Unit = unit; }
        public static Stress Kilopascals(double v) => new Stress(v, StressUnit.Kilopascal);
        public static Stress Megapascals(double v) => new Stress(v, StressUnit.Megapascal);
        public double In(StressUnit u) => u == Unit ? Value : Guard.Scale(Value, (int)Unit - (int)u);
        public double Kilopascal => In(StressUnit.Kilopascal);
        public double Megapascal => In(StressUnit.Megapascal);
        public static Stress operator +(Stress a, Stress b) => new Stress(a.Value + b.In(a.Unit), a.Unit);
        public static Stress operator -(Stress a, Stress b) => new Stress(a.Value - b.In(a.Unit), a.Unit);
        public static Stress operator *(Stress a, double k) => new Stress(a.Value * Guard.Finite(k, "factor"), a.Unit);
        public static Force operator *(Stress s, Area a) => Force.Kilonewtons(s.Kilopascal * a.SquareMetre);
        public bool Equals(Stress o) => o.In(Unit) == Value;
        public override bool Equals(object? o) => o is Stress s && Equals(s);
        public override int GetHashCode() => 0; // see HashPolicy
        public int CompareTo(Stress o) => Value.CompareTo(o.In(Unit));
        public static bool operator <(Stress a, Stress b) => a.CompareTo(b) < 0;
        public static bool operator >(Stress a, Stress b) => a.CompareTo(b) > 0;
        public static bool operator <=(Stress a, Stress b) => a.CompareTo(b) <= 0;
        public static bool operator >=(Stress a, Stress b) => a.CompareTo(b) >= 0;
        public override string ToString() => Value.ToString("R", CultureInfo.InvariantCulture) + (Unit == StressUnit.Kilopascal ? " kPa" : " MPa");
    }

    public readonly struct Area : IEquatable<Area>
    {
        public double Value { get; }
        public AreaUnit Unit { get; }
        public Area(double value, AreaUnit unit) { Value = Guard.Finite(value, "Area"); Unit = unit; }
        public static Area SquareMetres(double v) => new Area(v, AreaUnit.SquareMetre);
        public static Area SquareMillimetres(double v) => new Area(v, AreaUnit.SquareMillimetre);
        public double In(AreaUnit u) => u == Unit ? Value : Guard.Scale(Value, (int)Unit - (int)u);
        public double SquareMetre => In(AreaUnit.SquareMetre);
        public double SquareMillimetre => In(AreaUnit.SquareMillimetre);
        public bool Equals(Area o) => o.In(Unit) == Value;
        public override bool Equals(object? o) => o is Area a && Equals(a);
        public override int GetHashCode() => 0; // see HashPolicy
        public override string ToString() => Value.ToString("R", CultureInfo.InvariantCulture) + (Unit == AreaUnit.SquareMetre ? " m²" : " mm²");
    }

    /// <summary>Line load. 1 kN/m = 1 N/mm exactly, so conversion is the identity.</summary>
    public readonly struct LineLoad : IEquatable<LineLoad>
    {
        public double Value { get; }
        public LineLoadUnit Unit { get; }
        public LineLoad(double value, LineLoadUnit unit) { Value = Guard.Finite(value, "LineLoad"); Unit = unit; }
        public static LineLoad KilonewtonsPerMetre(double v) => new LineLoad(v, LineLoadUnit.KilonewtonPerMetre);
        public static LineLoad NewtonsPerMillimetre(double v) => new LineLoad(v, LineLoadUnit.NewtonPerMillimetre);
        public double KilonewtonPerMetre => Value;
        public double NewtonPerMillimetre => Value;
        public bool Equals(LineLoad o) => o.Value == Value;
        public override bool Equals(object? o) => o is LineLoad l && Equals(l);
        public override int GetHashCode() => 0; // see HashPolicy
        public override string ToString() => Value.ToString("R", CultureInfo.InvariantCulture) + (Unit == LineLoadUnit.KilonewtonPerMetre ? " kN/m" : " N/mm");
    }
}
