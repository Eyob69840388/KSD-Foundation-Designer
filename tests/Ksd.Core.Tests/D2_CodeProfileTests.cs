using System;
using System.Linq;
using Ksd.Domain.Checks;
using Ksd.Domain.CodeProfiles;
using Xunit;

namespace Ksd.Core.Tests
{
    /// <summary>D2: versioned code-profile infrastructure (FD-05 §2, §9, §10).</summary>
    public sealed class D2_CodeProfileTests
    {
        private static readonly CodeProfile Seed = EthEc2015.Seed();

        private static GatedCheckResult Gate(CheckResult r, CodeProfile p, params string[] required) =>
            ProfileGate.Apply(new CheckDefinition(r.CheckId, "test clause", required), r, p);

        [Fact]
        public void Pending_decisions_are_preserved_and_never_activated()
        {
            foreach (var (id, pd) in new[] { ("P10", "PD-1"), ("P11", "PD-1"), ("P12", "PD-2"), ("P13", "PD-3"), ("P14", "PD-4") })
            {
                var p = Seed.Get(id);
                Assert.Equal(SourceType.PendingDecision, p.SourceType);
                Assert.Equal(pd, p.PendingDecisionId);
                Assert.Null(p.Value);
                Assert.Null(Seed.ValueOf(id));
                Assert.Equal(ParameterResolution.Unresolved, p.Resolution);
            }
            Assert.Equal(new[] { 0.5 }, Seed.Get("P10").CandidateValues);   // informational only; EV-03-PR D04: 0.5 candidate, 0.4 diagnostic only (EV-04 C)
        }

        [Fact]
        public void No_parameter_is_controlled_verified_while_C02_01_is_blocked()
        {
            Assert.DoesNotContain(Seed.Parameters, p => p.SourceType == SourceType.ControlledVerified);
            Assert.Equal(ParameterResolution.Provisional, Seed.Get("P01").Resolution);   // observed in uncontrolled copy
            Assert.Equal(0.85, Seed.ValueOf("P01"));                                    // usable for screening
            Assert.Equal(ParameterResolution.Resolved, Seed.Get("P05").Resolution);     // approved project default
        }

        [Fact]
        public void Records_carry_unit_clause_and_provenance()
        {
            var p = Seed.Get("P03");
            Assert.Equal("-", p.Unit);
            Assert.Contains("CES 149", p.Standard);
            Assert.Contains("2.4.2.4", p.Clause);
            Assert.Contains("C02-01", p.Provenance);
            Assert.Equal("kN/m3", Seed.Get("P06").Unit);
        }

        [Fact]
        public void Hash_is_deterministic_and_identifies_content()
        {
            Assert.Equal(Seed.Hash, EthEc2015.Seed().Hash);
            Assert.Equal(64, Seed.Hash.Length);
            Assert.NotEqual(Seed.Hash, EthEc2015.Seed("0.1.1-draft").Hash);
            var changed = new CodeProfile(Seed.ProfileId, Seed.Version, Seed.Jurisdiction,
                Seed.Parameters.Select(p => p.Id == "P01"
                    ? new ParameterRecord("P01", p.Name, 1.0, p.Unit, p.Standard, p.Clause, p.SourceType, p.Provenance)
                    : p));
            Assert.NotEqual(Seed.Hash, changed.Hash);
        }

        [Fact]
        public void Confirmation_creates_a_new_immutable_version()
        {
            var before = Seed.Hash;
            var confirmed = Seed.Confirm("P17", new EngineerConfirmation("PO", new DateTime(2026, 12, 2, 0, 0, 0, DateTimeKind.Utc), "Cast on blinding"), "0.1.1-draft");
            Assert.Equal(before, Seed.Hash);                                  // original unchanged
            Assert.Null(Seed.Get("P17").Confirmation);
            Assert.NotNull(confirmed.Get("P17").Confirmation);
            Assert.NotEqual(before, confirmed.Hash);
            Assert.Equal(ParameterResolution.Provisional, Seed.Get("P17").Resolution);
            Assert.Equal(ParameterResolution.Resolved, confirmed.Get("P17").Resolution);
        }

        [Fact]
        public void Pending_decision_cannot_be_adopted_by_confirmation_or_construction()
        {
            Assert.Throws<InvalidOperationException>(() => Seed.Confirm("P10", new EngineerConfirmation("x", DateTime.UtcNow, "y"), "v2"));
            Assert.Throws<InvalidOperationException>(() => Seed.Confirm("P01", new EngineerConfirmation("x", DateTime.UtcNow, "y"), "v2")); // not a confirmation item
            Assert.Throws<ArgumentException>(() => Seed.Confirm("P17", new EngineerConfirmation("x", DateTime.UtcNow, "y"), Seed.Version));
            Assert.Throws<ArgumentException>(() => new ParameterRecord("PX", "x", 0.4, "-", "s", "c", SourceType.PendingDecision, "p", "PD-1"));
            Assert.Throws<ArgumentException>(() => new ParameterRecord("PX", "x", null, "-", "s", "c", SourceType.PendingDecision, "p"));
            Assert.Throws<ArgumentException>(() => new ParameterRecord("PX", "x", 1, "-", "s", "c", SourceType.Override, "p"));
            Assert.Throws<ArgumentException>(() => new EngineerConfirmation(" ", DateTime.UtcNow, "r"));
            Assert.Throws<ArgumentException>(() => new CodeProfile("A", "1", "j", new[] { Seed.Get("P01"), Seed.Get("P01") }));
        }

        // ------------------------------------------------------------------ gate
        [Fact]
        public void Pass_with_unresolved_mandatory_parameter_is_blocked()
        {
            var pass = CheckResult.Evaluate("PUNCH-FACE", 2.0, 4.0);
            var g = Gate(pass, Seed, "P03", "P10");
            Assert.Equal(CheckStatus.Blocked, g.Status);
            Assert.Equal(CheckStatus.Pass, g.Underlying.Status);          // computed result retained
            Assert.Contains("P10", g.UnresolvedParameters);
            Assert.Equal(Seed.Hash, g.ProfileHash);
        }

        [Fact]
        public void Fail_with_unresolved_parameter_is_blocked_not_final_fail()
        {
            var fail = CheckResult.Evaluate("PUNCH-FACE", 4.0, 3.5904, CheckBasis.Screening);
            var g = Gate(fail, Seed, "P10");
            Assert.Equal(CheckStatus.Blocked, g.Status);
            Assert.Equal(CheckStatus.Fail, g.Underlying.Status);
        }

        [Fact]
        public void Pass_with_provisional_parameters_is_not_verified()
        {
            var g = Gate(CheckResult.Evaluate("SHEAR", 100, 200), Seed, "P03", "P07", "P08");
            Assert.Equal(CheckStatus.NotVerified, g.Status);
            Assert.Equal(new[] { "P03", "P07", "P08" }, g.ProvisionalParameters);
        }

        [Fact]
        public void Unconfirmed_parameter_blocks_final_pass_until_confirmed()
        {
            var check = CheckResult.Evaluate("COVER", 50, 60);
            Assert.Equal(CheckStatus.NotVerified, Gate(check, Seed, "P17").Status);
            var confirmed = Seed.Confirm("P17", new EngineerConfirmation("PO", DateTime.UtcNow, "confirmed"), "0.1.1");
            Assert.Equal(CheckStatus.Pass, Gate(check, confirmed, "P17").Status);
        }

        [Fact]
        public void Only_resolved_parameters_allow_final_pass()
        {
            Assert.Equal(CheckStatus.Pass, Gate(CheckResult.Evaluate("X", 1, 2), Seed, "P05").Status);
        }

        [Fact]
        public void Unknown_required_parameter_is_unresolved()
        {
            var g = Gate(CheckResult.Evaluate("X", 1, 2), Seed, "P99");
            Assert.Equal(CheckStatus.Blocked, g.Status);
            Assert.Contains("P99", g.UnresolvedParameters);
        }

        [Fact]
        public void Gate_never_upgrades_blocked_or_not_verified_results()
        {
            var nv = CheckResult.Evaluate("X", null, 2);
            Assert.Equal(CheckStatus.NotVerified, Gate(nv, Seed, "P05").Status);
            var bl = CheckResult.Evaluate("X", 1, 2, blockedReason: "capability unavailable");
            Assert.Equal(CheckStatus.Blocked, Gate(bl, Seed, "P05").Status);
        }
    }
}
