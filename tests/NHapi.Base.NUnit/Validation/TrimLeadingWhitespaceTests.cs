/*
  SPDX-FileCopyrightText: nHapi contributors
  SPDX-License-Identifier: MPL-2.0
*/

namespace NHapi.Base.NUnit.Validation
{
    using global::NUnit.Framework;

    using NHapi.Base.Validation.Implementation;

    [TestFixture]
    public class TrimLeadingWhitespaceTests
    {
        #region Test
        [Test]
        public void Test_AlwaysReturnsTrue()
        {
            // Arrange
            var sut = new TrimLeadingWhitespace();

            // Act / Assert
            Assert.Multiple(() =>
            {
                Assert.That(sut.Test("  value"), Is.True);
                Assert.That(sut.Test("value"), Is.True);
                Assert.That(sut.Test(null), Is.True);
                Assert.That(sut.Test(string.Empty), Is.True);
            });
        }
        #endregion

        #region Correct
        [Test]
        public void Correct_NullInput_ReturnsNull()
        {
            // Arrange
            var sut = new TrimLeadingWhitespace();

            // Act
            var result = sut.Correct(null);

            // Assert
            Assert.That(result, Is.Null);
        }

        [Test]
        public void Correct_NoLeadingWhitespace_ReturnsValueUnchanged()
        {
            // Arrange
            var sut = new TrimLeadingWhitespace();

            // Act
            var result = sut.Correct("hello");

            // Assert
            Assert.That(result, Is.EqualTo("hello"));
        }

        [Test]
        public void Correct_LeadingSpaces_TrimsSpaces()
        {
            // Arrange
            var sut = new TrimLeadingWhitespace();

            // Act
            var result = sut.Correct("   hello");

            // Assert
            Assert.That(result, Is.EqualTo("hello"));
        }

        [Test]
        public void Correct_LeadingTabs_TrimsTabs()
        {
            // Arrange
            var sut = new TrimLeadingWhitespace();

            // Act
            var result = sut.Correct("\t\thello");

            // Assert
            Assert.That(result, Is.EqualTo("hello"));
        }

        [TestCase("\u00A0\u2003hello", "hello")]
        [TestCase("\r\n\v\f hello", "hello")]
        [TestCase("\u200Bhello", "\u200Bhello")]
        [TestCase(" hello  world ", "hello  world ")]
        [TestCase(" \uD83D\uDE00 ", "\uD83D\uDE00 ")]
        public void Correct_VariousInput_TrimsOnlyLeadingWhitespace(string value, string expected)
        {
            // Arrange
            var sut = new TrimLeadingWhitespace();

            // Act
            var result = sut.Correct(value);

            // Assert
            Assert.That(result, Is.EqualTo(expected));
        }

        [Test]
        public void Correct_NothingToTrim_ReturnsSameInstance()
        {
            // Arrange
            var value = new string('x', 5);
            var sut = new TrimLeadingWhitespace();

            // Act
            var result = sut.Correct(value);

            // Assert
            Assert.That(result, Is.SameAs(value));
        }

        [Test]
        public void Correct_AllWhitespace_ReturnsNull()
        {
            // Arrange
            var sut = new TrimLeadingWhitespace();

            // Act
            var result = sut.Correct("   ");

            // Assert
            Assert.That(result, Is.Null);
        }

        [Test]
        public void Correct_EmptyString_ReturnsNull()
        {
            // Arrange
            var sut = new TrimLeadingWhitespace();

            // Act
            var result = sut.Correct(string.Empty);

            // Assert
            Assert.That(result, Is.Null);
        }
        #endregion

        #region Description
        [Test]
        public void Description_ReturnsExpectedText()
        {
            // Arrange
            var sut = new TrimLeadingWhitespace();

            // Act / Assert
            Assert.That(sut.Description, Is.EqualTo("Leading whitespace removed"));
        }
        #endregion

        #region SectionReference
        [Test]
        public void SectionReference_ReturnsNull()
        {
            // Arrange
            var sut = new TrimLeadingWhitespace();

            // Act / Assert
            Assert.That(sut.SectionReference, Is.Null);
        }
        #endregion

        #region Obsolete
        [Test]
        public void ObsoleteTest_DelegatesToNewMethod()
        {
            // Arrange
            var sut = new TrimLeadingWhitespace();

            // Act / Assert
#pragma warning disable CS0618
            Assert.That(sut.test("value"), Is.True);
#pragma warning restore CS0618
        }

        [Test]
        public void ObsoleteCorrect_DelegatesToNewMethod()
        {
            // Arrange
            var sut = new TrimLeadingWhitespace();

            // Act / Assert
#pragma warning disable CS0618
            Assert.That(sut.correct("  hello"), Is.EqualTo("hello"));
#pragma warning restore CS0618
        }
        #endregion
    }
}
