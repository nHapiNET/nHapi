/*
  SPDX-FileCopyrightText: nHapi contributors
  SPDX-License-Identifier: MPL-2.0
*/

namespace NHapi.Base.NUnit.Validation
{
    using global::NUnit.Framework;

    using NHapi.Base.Validation.Implementation;

    [TestFixture]
    public class RegexPrimitiveRuleTests
    {
        #region Test
        [Test]
        public void Test_NullValue_ReturnsTrue()
        {
            // Arrange
            var sut = new RegexPrimitiveRule(@"^\d+$", "digits only");

            // Act / Assert
            Assert.That(sut.Test(null), Is.True);
        }

        [Test]
        public void Test_EmptyString_ReturnsTrue()
        {
            // Arrange
            var sut = new RegexPrimitiveRule(@"^\d+$", "digits only");

            // Act / Assert
            Assert.That(sut.Test(string.Empty), Is.True);
        }

        [Test]
        public void Test_QuotedEmptyString_ReturnsTrue()
        {
            // Arrange
            var sut = new RegexPrimitiveRule(@"^\d+$", "digits only");

            // Act / Assert
            Assert.That(sut.Test("\"\""), Is.True);
        }

        [Test]
        public void Test_ValueMatchingPattern_ReturnsTrue()
        {
            // Arrange
            var sut = new RegexPrimitiveRule(@"^\d+$", "digits only");

            // Act / Assert
            Assert.That(sut.Test("12345"), Is.True);
        }

        [Test]
        public void Test_ValueNotMatchingPattern_ReturnsFalse()
        {
            // Arrange
            var sut = new RegexPrimitiveRule(@"^\d+$", "digits only");

            // Act / Assert
            Assert.That(sut.Test("abc"), Is.False);
        }
        #endregion

        #region Correct
        [Test]
        public void Correct_ReturnsOriginalValueUnchanged()
        {
            // Arrange
            var sut = new RegexPrimitiveRule(@"^\d+$", "digits only");

            // Act
            var result = sut.Correct("any value");

            // Assert
            Assert.That(result, Is.EqualTo("any value"));
        }
        #endregion

        #region Description
        [Test]
        public void Description_ContainsRegexPattern()
        {
            // Arrange
            var sut = new RegexPrimitiveRule(@"^\d+$", "ref");

            // Act / Assert
            Assert.That(sut.Description, Does.Contain(@"^\d+$"));
        }
        #endregion

        #region SectionReference
        [Test]
        public void SectionReference_ReturnsValuePassedToConstructor()
        {
            // Arrange
            var sut = new RegexPrimitiveRule(@".*", "Version 2.5 Section 2.16.24");

            // Act / Assert
            Assert.That(sut.SectionReference, Is.EqualTo("Version 2.5 Section 2.16.24"));
        }
        #endregion

        #region Obsolete
        [Test]
        public void ObsoleteTest_DelegatesToNewMethod()
        {
            // Arrange
            var sut = new RegexPrimitiveRule(@"^\d+$", "digits only");

            // Act / Assert
#pragma warning disable CS0618
            Assert.Multiple(() =>
            {
                Assert.That(sut.test("123"), Is.True);
                Assert.That(sut.test("abc"), Is.False);
            });
#pragma warning restore CS0618
        }

        [Test]
        public void ObsoleteCorrect_DelegatesToNewMethod()
        {
            // Arrange
            var sut = new RegexPrimitiveRule(@"^\d+$", "digits only");

            // Act / Assert
#pragma warning disable CS0618
            Assert.That(sut.correct("value"), Is.EqualTo("value"));
#pragma warning restore CS0618
        }
        #endregion
    }
}
