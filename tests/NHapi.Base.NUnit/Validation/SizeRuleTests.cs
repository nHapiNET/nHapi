/*
  SPDX-FileCopyrightText: nHapi contributors
  SPDX-License-Identifier: MPL-2.0
*/

namespace NHapi.Base.NUnit.Validation
{
    using global::NUnit.Framework;

    using NHapi.Base.Validation.Implementation;

    [TestFixture]
    public class SizeRuleTests
    {
        #region Test
        [Test]
        public void Test_NullValue_ReturnsTrue()
        {
            // Arrange
            var sut = new SizeRule(10);

            // Act / Assert
            Assert.That(sut.Test(null), Is.True);
        }

        [Test]
        public void Test_ValueWithinLimit_ReturnsTrue()
        {
            // Arrange
            var sut = new SizeRule(10);

            // Act / Assert
            Assert.That(sut.Test("short"), Is.True);
        }

        [Test]
        public void Test_ValueExactlyAtLimit_ReturnsTrue()
        {
            // Arrange
            var sut = new SizeRule(5);

            // Act / Assert
            Assert.That(sut.Test("exact"), Is.True);
        }

        [Test]
        public void Test_ValueOverLimit_ReturnsFalse()
        {
            // Arrange
            var sut = new SizeRule(5);

            // Act / Assert
            Assert.That(sut.Test("toolong"), Is.False);
        }
        #endregion

        #region Correct
        [Test]
        public void Correct_ReturnsOriginalValueUnchanged()
        {
            // Arrange
            var sut = new SizeRule(5);

            // Act
            var result = sut.Correct("toolong");

            // Assert
            Assert.That(result, Is.EqualTo("toolong"));
        }
        #endregion

        #region Description
        [Test]
        public void Description_ContainsMaxCharLimit()
        {
            // Arrange
            var sut = new SizeRule(200);

            // Act / Assert
            Assert.That(sut.Description, Does.Contain("200"));
        }
        #endregion

        #region SectionReference
        [Test]
        public void SectionReference_ReturnsNull()
        {
            // Arrange
            var sut = new SizeRule(200);

            // Act / Assert
            Assert.That(sut.SectionReference, Is.Null);
        }
        #endregion

        #region Obsolete
        [Test]
        public void ObsoleteTest_DelegatesToNewMethod()
        {
            // Arrange
            var sut = new SizeRule(5);

            // Act / Assert
#pragma warning disable CS0618
            Assert.Multiple(() =>
            {
                Assert.That(sut.test("ok"), Is.True);
                Assert.That(sut.test("toolong"), Is.False);
            });
#pragma warning restore CS0618
        }

        [Test]
        public void ObsoleteCorrect_DelegatesToNewMethod()
        {
            // Arrange
            var sut = new SizeRule(5);

            // Act / Assert
#pragma warning disable CS0618
            Assert.That(sut.correct("value"), Is.EqualTo("value"));
#pragma warning restore CS0618
        }
        #endregion
    }
}
