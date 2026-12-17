using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using Xunit;

namespace Ksd.P0.Tests
{
    /// <summary>R1 audit CI-3 (AUD-R1-006) and CI-9 (AUD-R1-010): reproducible toolchain and byte-exact evidence.</summary>
    public sealed class R1Audit_BuildAndEvidenceIntegrityTests
    {
        private static string Read(string rel) => File.ReadAllText(Path.Combine(Repo.Root(), rel));

        [Fact]
        public void Sdk_is_pinned_to_the_dotnet_8_feature_bands()
        {
            var g = Read("global.json");
            Assert.Matches(@"""version""\s*:\s*""8\.0\.\d+""", g);
            Assert.Matches(@"""rollForward""\s*:\s*""latestFeature""", g);      // 8.0.x only: never a new major
        }

        [Fact]
        public void Language_version_is_pinned_everywhere()
        {
            Assert.Contains("<LangVersion>12.0</LangVersion>", Read("Directory.Build.props"));
            var root = Repo.Root();
            var floating = Directory.GetFiles(root, "*.csproj", SearchOption.AllDirectories)
                .Where(f => !f.Contains(Path.DirectorySeparatorChar + "obj" + Path.DirectorySeparatorChar))
                .Where(f => Regex.IsMatch(File.ReadAllText(f), @"<LangVersion>\s*(latest|preview|default)\s*</LangVersion>", RegexOptions.IgnoreCase))
                .Select(Path.GetFileName).ToArray();
            Assert.Empty(floating);
        }

        [Fact]
        public void Evidence_is_protected_from_line_ending_conversion()
        {
            var lines = Read(".gitattributes").Split('\n').Select(l => l.Trim()).ToArray();
            Assert.Contains("evidence/** -text", lines);
        }

        [Theory]
        [InlineData("evidence/ev-04/windows-i02/row8/B06-reactions-20261208T180740Z.json", "c18ede3057815a0be2e9522a007c334c23221e0207841551ecec57bc312a9b68")]
        [InlineData("evidence/ev-04/windows-i02/row-r8-extract/B06-reactions-20261208T181016Z.json", "b5f33691b1b2da0f3f9aefa00d4bd1b283128d1c5fea4e400ea73fb23ef8c682")]
        public void Recorded_snapshot_hashes_match_the_working_tree_bytes(string rel, string sha)
        {
            using var h = SHA256.Create();
            var actual = BitConverter.ToString(h.ComputeHash(File.ReadAllBytes(Path.Combine(Repo.Root(), rel)))).Replace("-", "").ToLowerInvariant();
            Assert.Equal(sha, actual);
        }
    
        [Fact]
        public void FD01_to_FD05_Rev04_requirement_index_is_committed_with_all_identifiers()   // R1 audit CI-11 (AUD-R1-015)
        {
            var t = Read("docs/requirements/FD01-FD05-Rev04-Requirement-Index.md");
            foreach (var (prefix, n) in new[] { ("SRS-", 27), ("ARC-", 18), ("ETD-", 23), ("VVS-", 3) })
                for (int k = 1; k <= n; k++) Assert.Contains($"| {prefix}{k:00} |", t);
            foreach (var id in new[] { "AC01", "GT01", "GT02", "GT03" }.Concat(Enumerable.Range(1, 13).Select(k => $"RC{k:00}")))
                Assert.Contains($"| {id} |", t);
            Assert.Contains("bc4a2e79918bbdc3b6ac6b5ae6cc08694a2a3d13fe3258a64193ca5ff34ab80e", t);   // FD-05 Rev04 source hash
        }
    }
}
