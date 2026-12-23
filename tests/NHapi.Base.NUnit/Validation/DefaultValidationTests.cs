/*
  SPDX-FileCopyrightText: nHapi contributors
  SPDX-License-Identifier: MPL-2.0
*/

namespace NHapi.Base.NUnit.Validation
{
    using System.Linq;

    using global::NUnit.Framework;

    using NHapi.Base.Validation.Implementation;

    [TestFixture]
    public class DefaultValidationTests
    {
        #region Constructor
        [TestCase("FT")]
        [TestCase("ST")]
        [TestCase("TX")]
        public void Constructor_RegistersWhitespaceRuleForType(string typeName)
        {
            // Arrange
            var sut = new DefaultValidation();

            // Act
            var rules = sut.GetPrimitiveRules("2.5", typeName, null);

            // Assert
            Assert.That(rules, Has.Length.GreaterThan(0));
        }

        [TestCase("ID")]
        [TestCase("IS")]
        public void Constructor_RegistersSizeRuleForType(string typeName)
        {
            // Arrange
            var sut = new DefaultValidation();

            // Act
            var rules = sut.GetPrimitiveRules("2.5", typeName, null);

            // Assert
            Assert.That(rules, Has.Length.GreaterThan(0));
        }

        [Test]
        public void Constructor_NoRulesRegisteredForUnboundType()
        {
            // Arrange
            var sut = new DefaultValidation();

            // Act
            var rules = sut.GetPrimitiveRules("2.5", "CWE", null);

            // Assert
            Assert.That(rules, Is.Empty);
        }

        [Test]
        public void Constructor_BindsRulesInAFixedOrder()
        {
            // Arrange
            var sut = new DefaultValidation();

            // Act
            var bindings = sut.PrimitiveRuleBindings.Cast<RuleBinding>().Select(b => $"{b.Scope} {b.Version}");

            // Assert
            var expected = new[]
            {
                "FT *", "ST *", "TX *",
                "FT 2.2", "FT 2.3", "FT 2.3.1", "FT 2.4", "FT 2.5", "FT 2.5.1",
                "FT *", "ID *", "IS *",
            };
            Assert.That(bindings, Is.EqualTo(expected));
        }

        [TestCase("2.1", false, new[] { "Leading whitespace kept", "Maximum size <= 65536 characters" })]
        [TestCase(
            "2.5.1",
            false,
            new[] { "Leading whitespace kept", "Leading whitespace removed", "Maximum size <= 65536 characters" })]
        [TestCase("2.6", false, new[] { "Leading whitespace kept", "Maximum size <= 65536 characters" })]
        [TestCase("2.6", true, new[] { "Leading whitespace removed", "Maximum size <= 65536 characters" })]
        public void GetPrimitiveRules_Ft_TrimsOnlyWhereTheVersionOrSettingSaysSo(
            string version,
            bool useLegacyTextTrimming,
            string[] expected)
        {
            // Arrange
            var sut = new DefaultValidation { UseLegacyTextTrimming = useLegacyTextTrimming };

            // Act
            var rules = sut.GetPrimitiveRules(version, "FT", null);

            // Assert
            Assert.That(rules.Select(r => r.Description), Is.EqualTo(expected));
        }
        #endregion

        #region SizeRule
        [TestCase("FT", 65536)]
        [TestCase("ID", 200)]
        [TestCase("IS", 200)]
        public void SizeRule_ValueWithinLimit_Passes(string typeName, int limit)
        {
            // Arrange
            var sut = new DefaultValidation();
            var rules = sut.GetPrimitiveRules("2.5", typeName, null);

            // Act
            var withinLimit = new string('x', limit);
            var allPass = true;
            foreach (var rule in rules)
            {
                if (!rule.Test(withinLimit))
                {
                    allPass = false;
                }
            }

            // Assert
            Assert.That(allPass, Is.True);
        }

        [TestCase("ID", 201)]
        [TestCase("IS", 201)]
        public void SizeRule_ValueOverLimit_Fails(string typeName, int overLimitLength)
        {
            // Arrange
            var sut = new DefaultValidation();
            var rules = sut.GetPrimitiveRules("2.5", typeName, null);
            var value = new string('x', overLimitLength);

            // Act
            var anyFails = false;
            foreach (var rule in rules)
            {
                if (!rule.Test(value))
                {
                    anyFails = true;
                }
            }

            // Assert
            Assert.That(anyFails, Is.True);
        }
        #endregion
    }
}
