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
    }
}
