/*
  SPDX-FileCopyrightText: nHapi contributors
  SPDX-License-Identifier: MPL-2.0
*/

namespace NHapi.Base.NUnit.Validation
{
    using global::NUnit.Framework;

    using NHapi.Base.Validation.Implementation;

    [TestFixture]
    public class StrictValidationTests
    {
        #region Constructor
        [TestCase("SI")]
        [TestCase("NM")]
        [TestCase("DT")]
        [TestCase("TM")]
        [TestCase("TSComponentOne")]
        [TestCase("DTM")]
        public void Constructor_RegistersRuleForType(string typeName)
        {
            // Arrange
            var sut = new StrictValidation();

            // Act
            var rules = sut.GetPrimitiveRules("2.5", typeName, null);

            // Assert
            Assert.That(rules, Has.Length.GreaterThan(0));
        }
        #endregion

        #region SI_Rule
        [TestCase("42")]
        [TestCase("0")]
        [TestCase("")]
        public void SI_Rule_ValidNonNegativeInteger_Passes(string value)
        {
            // Arrange
            var sut = new StrictValidation();
            var rules = sut.GetPrimitiveRules("2.5", "SI", null);

            // Act / Assert
            Assert.That(rules[0].Test(value), Is.True);
        }

        [TestCase("abc")]
        [TestCase("-1")]
        [TestCase("1.5")]
        public void SI_Rule_NonInteger_Fails(string value)
        {
            // Arrange
            var sut = new StrictValidation();
            var rules = sut.GetPrimitiveRules("2.5", "SI", null);

            // Act / Assert
            Assert.That(rules[0].Test(value), Is.False);
        }
        #endregion

        #region NM_Rule
        [TestCase("123")]
        [TestCase("-12.5")]
        [TestCase("+7")]
        [TestCase("")]
        public void NM_Rule_ValidNumber_Passes(string value)
        {
            // Arrange
            var sut = new StrictValidation();
            var rules = sut.GetPrimitiveRules("2.5", "NM", null);

            // Act / Assert
            Assert.That(rules[0].Test(value), Is.True);
        }

        [TestCase("abc")]
        [TestCase("12.3.4")]
        public void NM_Rule_NonNumber_Fails(string value)
        {
            // Arrange
            var sut = new StrictValidation();
            var rules = sut.GetPrimitiveRules("2.5", "NM", null);

            // Act / Assert
            Assert.That(rules[0].Test(value), Is.False);
        }
        #endregion

        #region DT_Rule
        [TestCase("20060101")]
        [TestCase("200601")]
        [TestCase("2006")]
        [TestCase("")]
        public void DT_Rule_ValidDate_Passes(string value)
        {
            // Arrange
            var sut = new StrictValidation();
            var rules = sut.GetPrimitiveRules("2.5", "DT", null);

            // Act / Assert
            Assert.That(rules[0].Test(value), Is.True);
        }

        [TestCase("not-a-date")]
        [TestCase("2006-01-01")]
        public void DT_Rule_InvalidDate_Fails(string value)
        {
            // Arrange
            var sut = new StrictValidation();
            var rules = sut.GetPrimitiveRules("2.5", "DT", null);

            // Act / Assert
            Assert.That(rules[0].Test(value), Is.False);
        }
        #endregion

        #region SI_NM_DT_Digits
        [TestCase("SI", "42\n")]
        [TestCase("NM", "4.2\n")]
        [TestCase("DT", "20060101\n")]
        [TestCase("SI", "\u0664\u0662")]
        [TestCase("NM", "\u0664\u0662")]
        [TestCase("DT", "\u0662\u0660\u0660\u0666")]
        public void Rule_TrailingLineFeedOrNonAsciiDigits_FailsUnlessLegacy(string typeName, string value)
        {
            // Arrange
            var sut = new StrictValidation();
            var legacy = new StrictValidation { UseLegacyPatterns = true };

            // Act & Assert
            Assert.Multiple(() =>
            {
                Assert.That(sut.GetPrimitiveRules("2.5", typeName, null)[0].Test(value), Is.False);
                Assert.That(legacy.GetPrimitiveRules("2.5", typeName, null)[0].Test(value), Is.True);
            });
        }

        [TestCase("+")]
        [TestCase(".")]
        [TestCase("5.")]
        [TestCase(".5")]
        [TestCase("-.5")]
        [TestCase("007")]
        public void NM_Rule_UnusualNumber_StillPasses(string value)
        {
            // Arrange
            var sut = new StrictValidation();

            // Act & Assert
            Assert.That(sut.GetPrimitiveRules("2.5", "NM", null)[0].Test(value), Is.True);
        }
        #endregion

        #region UseLegacyPatterns
        [Test]
        public void UseLegacyPatterns_Default_IsFalse()
        {
            // Arrange
            var sut = new StrictValidation();

            // Act & Assert
            Assert.That(sut.UseLegacyPatterns, Is.False);
        }

        [TestCaseSource(nameof(LegacyRules))]
        public void UseLegacyPatterns_True_RestoresEarlierRule(string typeName, string pattern, string section)
        {
            // Arrange
            var sut = new StrictValidation { UseLegacyPatterns = true };
            var expected = new RegexPrimitiveRule(pattern, section);
            var values = new[]
            {
                null, string.Empty, "\"\"", "garbage", "-1", "4.2", "1.2.3", "42\n", "\u0664\u0662", "2006", "20061301",
                "2006-01-01", "2400", "08:00", "+0100", "20060101 1230", "202404012400",
                "+", "-", ".", "+.", "5.", ".5", "-.5", "+-1", "1-", "1..2", "007", "4.2 ", " 42", "\n",
            };

            // Act
            var rule = sut.GetPrimitiveRules("2.5", typeName, null)[0];
            var currentRule = new StrictValidation().GetPrimitiveRules("2.5", typeName, null)[0];

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(rule.Description, Is.Not.EqualTo(currentRule.Description));
                Assert.That(rule.SectionReference, Is.EqualTo(expected.SectionReference));
                foreach (var value in values)
                {
                    Assert.That(rule.Test(value), Is.EqualTo(expected.Test(value)), $"'{value}'");
                    Assert.That(rule.Correct(value), Is.EqualTo(value));
                }
            });
        }

        [Test]
        public void UseLegacyPatterns_ChangedAfterRulesWereRead_TakesEffect()
        {
            // Arrange
            var sut = new StrictValidation();
            var rule = sut.GetPrimitiveRules("2.5", "TM", null)[0];

            // Act
            var before = rule.Test("2400");
            sut.UseLegacyPatterns = true;
            var after = rule.Test("2400");

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(before, Is.False);
                Assert.That(after, Is.True);
            });
        }

        [Test]
        public void UseLegacyPatterns_BindingsCleared_AddsNothingBack()
        {
            // Arrange
            var sut = new StrictValidation();
            sut.PrimitiveRuleBindings.Clear();

            // Act
            sut.UseLegacyPatterns = true;

            // Assert
            Assert.That(sut.PrimitiveRuleBindings, Is.Empty);
        }
        #endregion

        #region SectionReference
        [TestCase("DT", "Version 2.5 Section 2.A.21")]
        [TestCase("TM", "Version 2.5 Section 2.A.75")]
        [TestCase("TSComponentOne", "Version 2.5 Section 2.A.22")]
        [TestCase("DTM", "Version 2.5 Section 2.A.22")]
        public void SectionReference_DateAndTimeRules_NameTheSection(string typeName, string expected)
        {
            // Arrange
            var sut = new StrictValidation();

            // Act & Assert
            Assert.That(sut.GetPrimitiveRules("2.5", typeName, null)[0].SectionReference, Is.EqualTo(expected));
        }
        #endregion

        #region Invalid values
        [TestCase("SI", "1")]
        [TestCase("NM", "1")]
        [TestCase("NM", "1.1")]
        [TestCase("DT", "1")]
        [TestCase("TM", "1")]
        [TestCase("TSComponentOne", "1")]
        [TestCase("DTM", "1")]
        public void Rule_InvalidValue_Fails(string typeName, string start)
        {
            // Arrange
            var value = start + new string('1', 1000) + "x";
            var rule = new StrictValidation().GetPrimitiveRules("2.5", typeName, null)[0];

            // Act & Assert
            Assert.That(rule.Test(value), Is.False);
        }
        #endregion

#pragma warning disable SA1201
        private const string LegacyDateTime =
            @"(\d{4}([01]\d(\d{2}([012]\d([0-5]\d([0-5]\d(\.\d(\d(\d(\d)?)?)?)?)?)?)?)?)?)?([\+\-]\d{4})?";

        private static readonly object[] LegacyRules =
        {
            new object[] { "SI", @"^\d*$", "SI Fields should contain non-negative integers" },
            new object[] { "NM", @"^(\+|\-)?\d*\.?\d*$", "NM Fields should only contain numbers / decimals" },
            new object[] { "DT", @"^(\d{4}([01]\d(\d{2})?)?)?$", "Version 2.5 Section 2.16.24" },
            new object[]
            {
                "TM",
                @"([012]\d([0-5]\d([0-5]\d(\.\d(\d(\d(\d)?)?)?)?)?)?)?([\+\-]\d{4})?",
                "Version 2.5 Section 2.16.79",
            },
            new object[] { "TSComponentOne", LegacyDateTime, "Version 2.5 Section 2.16.25" },
            new object[] { "DTM", LegacyDateTime, "Version 2.5 Section 2.16.25" },
        };
#pragma warning restore SA1201
    }
}