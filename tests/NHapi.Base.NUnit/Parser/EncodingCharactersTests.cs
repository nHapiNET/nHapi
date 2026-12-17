/*
  SPDX-FileCopyrightText: nHapi contributors
  SPDX-License-Identifier: MPL-2.0
*/

namespace NHapi.Base.NUnit.Parser
{
    using global::NUnit.Framework;

    using NHapi.Base.Model;
    using NHapi.Base.Parser;

    [TestFixture]
    public class EncodingCharactersTests
    {
        #region Constructor_FieldSeparator_EncodingCharacters
        [Test]
        public void Constructor_NullEncodingCharacters_UsesDefaults()
        {
            // Arrange / Act
            var sut = new EncodingCharacters('|', null);

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(sut.FieldSeparator, Is.EqualTo('|'));
                Assert.That(sut.ComponentSeparator, Is.EqualTo('^'));
                Assert.That(sut.RepetitionSeparator, Is.EqualTo('~'));
                Assert.That(sut.EscapeCharacter, Is.EqualTo('\\'));
                Assert.That(sut.SubcomponentSeparator, Is.EqualTo('&'));
            });
        }

        [Test]
        public void Constructor_EmptyEncodingCharacters_UsesDefaults()
        {
            // Arrange / Act
            var sut = new EncodingCharacters('|', string.Empty);

            // Assert
            Assert.That(sut.ComponentSeparator, Is.EqualTo('^'));
        }

        [Test]
        public void Constructor_WhitespaceEncodingCharacters_UsesDefaults()
        {
            // Arrange / Act
            var sut = new EncodingCharacters('|', "   ");

            // Assert
            Assert.That(sut.ComponentSeparator, Is.EqualTo('^'));
        }

        [Test]
        public void Constructor_ValidEncodingCharacters_SetsCharacters()
        {
            // Arrange / Act
            var sut = new EncodingCharacters('|', "^~\\&");

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(sut.ComponentSeparator, Is.EqualTo('^'));
                Assert.That(sut.RepetitionSeparator, Is.EqualTo('~'));
                Assert.That(sut.EscapeCharacter, Is.EqualTo('\\'));
                Assert.That(sut.SubcomponentSeparator, Is.EqualTo('&'));
            });
        }

        [Test]
        public void Constructor_WhitespaceFieldSeparator_ThrowsHL7Exception()
        {
            // Act & Assert
            Assert.That(
                () => new EncodingCharacters(' ', "^~\\&"),
                Throws.TypeOf<HL7Exception>());
        }

        [Test]
        public void Constructor_NullCharFieldSeparator_ThrowsHL7Exception()
        {
            // Act & Assert
            Assert.That(
                () => new EncodingCharacters(char.MinValue, "^~\\&"),
                Throws.TypeOf<HL7Exception>());
        }

        [Test]
        public void Constructor_NonUniqueEncodingCharacters_ThrowsHL7Exception()
        {
            // Act & Assert
            Assert.That(
                () => new EncodingCharacters('|', "^^\\&"),
                Throws.TypeOf<HL7Exception>());
        }

        [Test]
        public void Constructor_WhitespaceInEncodingCharacters_ThrowsHL7Exception()
        {
            // Act & Assert
            Assert.That(
                () => new EncodingCharacters('|', "^ \\&"),
                Throws.TypeOf<HL7Exception>());
        }

        #endregion

        #region Constructor_FiveChars
        [Test]
        public void Constructor_FiveChars_SetsAllCharacters()
        {
            // Arrange / Act
            var sut = new EncodingCharacters('|', '^', '~', '\\', '&');

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(sut.FieldSeparator, Is.EqualTo('|'));
                Assert.That(sut.ComponentSeparator, Is.EqualTo('^'));
                Assert.That(sut.RepetitionSeparator, Is.EqualTo('~'));
                Assert.That(sut.EscapeCharacter, Is.EqualTo('\\'));
                Assert.That(sut.SubcomponentSeparator, Is.EqualTo('&'));
            });
        }

        #endregion

        #region Constructor_Copy
        [Test]
        public void Constructor_Copy_CopiesAllCharacters()
        {
            // Arrange
            var original = new EncodingCharacters('|', "^~\\&");

            // Act
            var copy = new EncodingCharacters(original);

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(copy.FieldSeparator, Is.EqualTo(original.FieldSeparator));
                Assert.That(copy.ComponentSeparator, Is.EqualTo(original.ComponentSeparator));
                Assert.That(copy.RepetitionSeparator, Is.EqualTo(original.RepetitionSeparator));
                Assert.That(copy.EscapeCharacter, Is.EqualTo(original.EscapeCharacter));
                Assert.That(copy.SubcomponentSeparator, Is.EqualTo(original.SubcomponentSeparator));
            });
        }

        #endregion

        #region Properties
        [Test]
        public void Properties_Setters_UpdateValues()
        {
            // Arrange
            var sut = new EncodingCharacters('|', "^~\\&");

            // Act
            sut.FieldSeparator = '!';
            sut.ComponentSeparator = '@';
            sut.RepetitionSeparator = '#';
            sut.EscapeCharacter = '$';
            sut.SubcomponentSeparator = '%';

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(sut.FieldSeparator, Is.EqualTo('!'));
                Assert.That(sut.ComponentSeparator, Is.EqualTo('@'));
                Assert.That(sut.RepetitionSeparator, Is.EqualTo('#'));
                Assert.That(sut.EscapeCharacter, Is.EqualTo('$'));
                Assert.That(sut.SubcomponentSeparator, Is.EqualTo('%'));
            });
        }

        #endregion

        #region FromMessage
        [Test]
        public void FromMessage_ValidMessage_ReturnsEncodingCharacters()
        {
            // Arrange
            var parser = new PipeParser();
            var msg = parser.Parse(
                "MSH|^~\\&|Send|Recv|||||ADT^A01^ADT_A01|1|P|2.6\r");

            // Act
            var sut = EncodingCharacters.FromMessage(msg);

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(sut.FieldSeparator, Is.EqualTo('|'));
                Assert.That(sut.ComponentSeparator, Is.EqualTo('^'));
                Assert.That(sut.RepetitionSeparator, Is.EqualTo('~'));
                Assert.That(sut.EscapeCharacter, Is.EqualTo('\\'));
                Assert.That(sut.SubcomponentSeparator, Is.EqualTo('&'));
            });
        }

        [Test]
        public void FromMessage_MissingMsh2_ThrowsHL7Exception()
        {
            // Arrange: create an unpopulated message
            var msg = new NHapi.Model.V26.Message.ADT_A01();

            // Act / Assert
            Assert.That(() => EncodingCharacters.FromMessage(msg), Throws.TypeOf<HL7Exception>());
        }

        #endregion

        #region ToString
        [Test]
        public void ToString_ReturnsEncodingCharactersString()
        {
            // Arrange
            var sut = new EncodingCharacters('|', "^~\\&");

            // Act / Assert
            Assert.That(sut.ToString(), Is.EqualTo("^~\\&"));
        }

        #endregion

        #region Clone
        [Test]
        public void Clone_ReturnsEqualButDistinctInstance()
        {
            // Arrange
            var sut = new EncodingCharacters('|', "^~\\&");

            // Act
            var clone = (EncodingCharacters)sut.Clone();

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(clone, Is.EqualTo(sut));
                Assert.That(clone, Is.Not.SameAs(sut));
            });
        }

        #endregion

        #region Equals
        [Test]
        public void Equals_SameValues_ReturnsTrue()
        {
            // Arrange
            var a = new EncodingCharacters('|', "^~\\&");
            var b = new EncodingCharacters('|', "^~\\&");

            // Act & Assert
            Assert.That(a.Equals(b), Is.True);
        }

        [Test]
        public void Equals_DifferentFieldSeparator_ReturnsFalse()
        {
            // Arrange
            var a = new EncodingCharacters('|', "^~\\&");
            var b = new EncodingCharacters('!', "^~\\&");

            // Act & Assert
            Assert.That(a.Equals(b), Is.False);
        }

        [Test]
        public void Equals_DifferentEncodingChars_ReturnsFalse()
        {
            // Arrange
            var a = new EncodingCharacters('|', "^~\\&");
            var b = new EncodingCharacters('|', "@~\\&");

            // Act & Assert
            Assert.That(a.Equals(b), Is.False);
        }

        [Test]
        public void Equals_Null_ReturnsFalse()
        {
            // Arrange
            var a = new EncodingCharacters('|', "^~\\&");

            // Act & Assert
            Assert.That(a.Equals(null), Is.False);
        }

        [Test]
        public void Equals_DifferentType_ReturnsFalse()
        {
            // Arrange
            var a = new EncodingCharacters('|', "^~\\&");

            // Act & Assert
            Assert.That(a.Equals("not an EncodingCharacters"), Is.False);
        }

        #endregion

        #region GetHashCode
        [Test]
        public void GetHashCode_EqualInstances_ReturnSameHashCode()
        {
            // Arrange
            var a = new EncodingCharacters('|', "^~\\&");
            var b = new EncodingCharacters('|', "^~\\&");

            // Act & Assert
            Assert.That(a.GetHashCode(), Is.EqualTo(b.GetHashCode()));
        }

        #endregion
    }
}
