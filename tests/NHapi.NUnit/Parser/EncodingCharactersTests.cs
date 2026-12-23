namespace NHapi.NUnit.Parser
{
    using global::NUnit.Framework;

    using NHapi.Base;
    using NHapi.Base.Parser;
    using NHapi.Base.Util;

    [TestFixture]
    public class EncodingCharactersTests
    {
        [TestCase('|', "^~\\&")]
        [TestCase('?', "]@/$")]
        [TestCase('>', "\"£^*")]
        public void Constructor_ValidInput_ReturnsExpectedResult(char fieldSeperator, string encodingCharacters)
        {
            // Arrange / Act
            var sut = new EncodingCharacters(fieldSeperator, encodingCharacters);

            Assert.Multiple(() =>
            {
                // Assert
                Assert.That(sut.FieldSeparator, Is.EqualTo(fieldSeperator));
                Assert.That(sut.ComponentSeparator, Is.EqualTo(encodingCharacters[0]));
                Assert.That(sut.RepetitionSeparator, Is.EqualTo(encodingCharacters[1]));
                Assert.That(sut.EscapeCharacter, Is.EqualTo(encodingCharacters[2]));
                Assert.That(sut.SubcomponentSeparator, Is.EqualTo(encodingCharacters[3]));
            });
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("\r")]
        [TestCase("\t")]
        [TestCase("\n")]
        [TestCase(" ")]
        public void Constructor_EncodingCharactersAreNullEmptyOrWhiteSpace_SetsDefaultValues(string encodingCharacters)
        {
            // Arrange / Act
            var sut = new EncodingCharacters('|', encodingCharacters);

            Assert.Multiple(() =>
            {
                // Assert
                Assert.That(sut.FieldSeparator, Is.EqualTo('|'));
                Assert.That(sut.ComponentSeparator, Is.EqualTo('^'));
                Assert.That(sut.RepetitionSeparator, Is.EqualTo('~'));
                Assert.That(sut.EscapeCharacter, Is.EqualTo('\\'));
                Assert.That(sut.SubcomponentSeparator, Is.EqualTo('&'));
            });
        }

        [TestCase("^~\\ ")]
        [TestCase("]@/\t")]
        [TestCase("\"£\n*")]
        [TestCase("\"\r£*")]
        [TestCase("\"\0£*")]
        public void Constructor_EncodingCharactersContainWhiteSpaceCharactersOrNullCharacter_ThrowsHl7Exception(string encodingCharacters)
        {
            // Arrange / Act / Assert
            Assert.That(
                () => new EncodingCharacters('|', encodingCharacters),
                Throws.TypeOf<HL7Exception>());
        }

        [TestCase("^^^^")]
        [TestCase("~~~~")]
        [TestCase("^~\\\\")]
        [TestCase("^\\&&")]
        [TestCase("0000")]
        [TestCase("@#$$")]
        [TestCase("****")]
        public void Constructor_EncodingCharactersAreNotUnique_ThrowsHl7Exception(string encodingCharacters)
        {
            // Arrange / Act / Assert
            Assert.That(
                () => new EncodingCharacters('|', encodingCharacters),
                Throws.TypeOf<HL7Exception>());
        }

        [TestCase(' ')]
        [TestCase('\r')]
        [TestCase('\n')]
        [TestCase('\t')]
        [TestCase('\0')]
        public void Constructor_FieldSeperatorIsWhiteSpaceOrNullCharacter_ThrowsHl7Exception(char fieldSeperator)
        {
            // Arrange / Act / Assert
            Assert.That(
                () => new EncodingCharacters(fieldSeperator, "^~\\&"),
                Throws.TypeOf<HL7Exception>());
        }

        [TestCase('|', '^', '~', '\\', '&')]
        [TestCase('?', ']', '@', '/', '$')]
        [TestCase('>', '\\', '£', '^', '*')]
        public void Constructor_ValidInput_ReturnsExpectedResult(
            char fieldSeperator, char componentSeperator, char repetitionSeperator, char escapeCharacter, char subcomponentSeperator)
        {
            // Arrange / Act
            var sut = new EncodingCharacters(fieldSeperator, componentSeperator, repetitionSeperator, escapeCharacter, subcomponentSeperator);

            Assert.Multiple(() =>
            {
                // Assert
                Assert.That(sut.FieldSeparator, Is.EqualTo(fieldSeperator));
                Assert.That(sut.ComponentSeparator, Is.EqualTo(componentSeperator));
                Assert.That(sut.RepetitionSeparator, Is.EqualTo(repetitionSeperator));
                Assert.That(sut.EscapeCharacter, Is.EqualTo(escapeCharacter));
                Assert.That(sut.SubcomponentSeparator, Is.EqualTo(subcomponentSeperator));
            });
        }

        [Test]
        [TestCaseSource(nameof(EncodingCharactersConstructorTestData))]
        public void Constructor_ValidInput_ReturnsExpectedResult(EncodingCharacters input)
        {
            // Arrange / Act
            var sut = new EncodingCharacters(input);

            Assert.Multiple(() =>
            {
                // Assert
                Assert.That(sut.FieldSeparator, Is.EqualTo(input.FieldSeparator));
                Assert.That(sut.ComponentSeparator, Is.EqualTo(input.ComponentSeparator));
                Assert.That(sut.RepetitionSeparator, Is.EqualTo(input.RepetitionSeparator));
                Assert.That(sut.EscapeCharacter, Is.EqualTo(input.EscapeCharacter));
                Assert.That(sut.SubcomponentSeparator, Is.EqualTo(input.SubcomponentSeparator));
            });
        }

        [Test]
        public void ToString_ReturnsEncodingCharactersWithoutFieldSeperator()
        {
            // Arrange
            var encodingCharacters = "^~\\&";
            var sut = new EncodingCharacters('|', encodingCharacters);

            // Act
            var result = sut.ToString();

            // Assert
            Assert.That(result, Is.EqualTo(encodingCharacters));
        }

        [TestCase('|', "^~\\&")]
        [TestCase('?', "]@/$")]
        [TestCase('>', "\"£^*")]
        public void Clone_ReturnsClonesInstanceEncodingCharacters(char fieldSeperator, string encodingCharacters)
        {
            // Arrange
            var sut = new EncodingCharacters(fieldSeperator, encodingCharacters);

            // Act
            var clone = sut.Clone();

            // Assert
            Assert.That(clone, Is.EqualTo(sut));
        }

        [Test]
        public void FromMessage_NoEncodingCharactersInMessage_ThrowsHl7Exception()
        {
            // Arrange
            var input = "MSH|^~\\&|sys1|sys1|sys2|sys2|20180503174921||ORM^O01|1234567890|P|2.3\r"
                        + "PID|||1^^^XXX~2^^^YYY||LastName^FirstName||19660429|F\r"
                        + "PV1||I|3906||||||||||||||||100001\r"
                        + "ORC|CA|1410|3121||CA\r"
                        + "OBR|1|1410|3121|RX50^ADDOME SUPINO";

            var parser = new PipeParser();
            var message = parser.Parse(input);
            var terser = new Terser(message);

            terser.Set("MSH-2", null);

            // Action / Assert
            Assert.That(
                () => EncodingCharacters.FromMessage(message),
                Throws.TypeOf<HL7Exception>());
        }

        [Test]
        public void FromMessage_NoFieldSeperatorCharacterInMessage_ThrowsHl7Exception()
        {
            // Arrange
            var input = "MSH|^~\\&|sys1|sys1|sys2|sys2|20180503174921||ORM^O01|1234567890|P|2.3\r"
                        + "PID|||1^^^XXX~2^^^YYY||LastName^FirstName||19660429|F\r"
                        + "PV1||I|3906||||||||||||||||100001\r"
                        + "ORC|CA|1410|3121||CA\r"
                        + "OBR|1|1410|3121|RX50^ADDOME SUPINO";

            var parser = new PipeParser();
            var message = parser.Parse(input);
            var terser = new Terser(message);

            terser.Set("MSH-1", null);

            // Action / Assert
            Assert.That(
                () => EncodingCharacters.FromMessage(message),
                Throws.TypeOf<HL7Exception>());
        }

        [TestCase('|', "^~\\&")]
        [TestCase('?', "]@/$")]
        [TestCase('>', "\"£^*")]
        public void FromMessage_EncodingCharactersInMessage_ReturnsExpectedResult(char fieldSeperator, string encodingCharacters)
        {
            // Arrange
            var input = "MSH|{0}|sys1|sys1|sys2|sys2|20180503174921||ORM^O01|1234567890|P|2.3\r"
                          + "PID|||1^^^XXX~2^^^YYY||LastName^FirstName||19660429|F\r"
                          + "PV1||I|3906||||||||||||||||100001\r"
                          + "ORC|CA|1410|3121||CA\r"
                          + "OBR|1|1410|3121|RX50^ADDOME SUPINO";

            input =
                input.Replace('|', fieldSeperator)
                    .Replace('^', encodingCharacters[0]);

            input = string.Format(input, encodingCharacters);

            var parser = new PipeParser();
            var message = parser.Parse(input);

            var expected = new EncodingCharacters(fieldSeperator, encodingCharacters);

            // Act
            var actual = EncodingCharacters.FromMessage(message);

            // Assert
            Assert.That(actual, Is.EqualTo(expected));
        }

        [TestCase('|', null, '#')]
        [TestCase('|', "^~\\&", '#')]
        [TestCase('|', "^~\\&#", '#')]
        [TestCase('|', "^~\\&$", '$')]
        [TestCase('|', "^~\\&|", '#')]
        public void Constructor_TruncationCharacter_ReturnsExpectedResult(char fieldSeparator, string encodingCharacters, char expected)
        {
            // Arrange / Act
            var sut = new EncodingCharacters(fieldSeparator, encodingCharacters);

            // Assert
            Assert.That(sut.TruncationCharacter, Is.EqualTo(expected));
        }

        [Test]
        public void Constructor_TruncationCharacterNotUnique_ThrowsHl7Exception()
        {
            // Arrange / Act / Assert
            Assert.That(
                () => new EncodingCharacters('|', "^~\\&^"),
                Throws.TypeOf<HL7Exception>());
        }

        [Test]
        public void Constructor_WithTruncationCharacter_ReturnsExpectedResult()
        {
            // Arrange / Act
            var sut = new EncodingCharacters('|', '^', '~', '\\', '&', '$');

            Assert.Multiple(() =>
            {
                // Assert
                Assert.That(sut.FieldSeparator, Is.EqualTo('|'));
                Assert.That(sut.ComponentSeparator, Is.EqualTo('^'));
                Assert.That(sut.RepetitionSeparator, Is.EqualTo('~'));
                Assert.That(sut.EscapeCharacter, Is.EqualTo('\\'));
                Assert.That(sut.SubcomponentSeparator, Is.EqualTo('&'));
                Assert.That(sut.TruncationCharacter, Is.EqualTo('$'));
                Assert.That(sut.ToString(), Is.EqualTo("^~\\&"));
            });
        }

        [Test]
        public void Constructor_CopiesTruncationCharacter()
        {
            // Arrange
            var input = new EncodingCharacters('|', "^~\\&$");

            // Act
            var sut = new EncodingCharacters(input);

            // Assert
            Assert.That(sut.TruncationCharacter, Is.EqualTo('$'));
        }

        [Test]
        public void Clone_WithTruncationCharacter_ReturnsEqualInstance()
        {
            // Arrange
            var sut = new EncodingCharacters('|', "^~\\&$");

            // Act
            var clone = (EncodingCharacters)sut.Clone();

            Assert.Multiple(() =>
            {
                // Assert
                Assert.That(clone, Is.Not.SameAs(sut));
                Assert.That(clone, Is.EqualTo(sut));
                Assert.That(clone.TruncationCharacter, Is.EqualTo('$'));
                Assert.That(clone.GetHashCode(), Is.EqualTo(sut.GetHashCode()));
            });
        }

        [Test]
        public void Equals_DefaultAndExplicitDefaultTruncationCharacter_AreEqual()
        {
            // Arrange
            var fourCharacters = new EncodingCharacters('|', "^~\\&");
            var fiveCharacters = new EncodingCharacters('|', "^~\\&#");

            Assert.Multiple(() =>
            {
                // Act / Assert
                Assert.That(fiveCharacters, Is.EqualTo(fourCharacters));
                Assert.That(fiveCharacters.GetHashCode(), Is.EqualTo(fourCharacters.GetHashCode()));
            });
        }

        [Test]
        public void GetHashCode_PermutedCharacters_GiveDifferentHashCodes()
        {
            // Arrange
            var standard = new EncodingCharacters('|', "^~\\&");
            var componentAndRepetitionSwapped = new EncodingCharacters('|', "~^\\&");
            var fieldAndComponentSwapped = new EncodingCharacters('^', "|~\\&");

            // Act
            var hashCodes = new[]
            {
                standard.GetHashCode(),
                componentAndRepetitionSwapped.GetHashCode(),
                fieldAndComponentSwapped.GetHashCode(),
            };

            // Assert
            Assert.That(hashCodes, Is.Unique);
        }

        [Test]
        public void GetHashCode_ChangedCharacter_FollowsEquals()
        {
            // Arrange
            var sut = new EncodingCharacters('|', "^~\\&");
            var expected = new EncodingCharacters('|', "~^\\&");

            // Act
            sut.ComponentSeparator = '~';
            sut.RepetitionSeparator = '^';

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(sut, Is.EqualTo(expected));
                Assert.That(sut.GetHashCode(), Is.EqualTo(expected.GetHashCode()));
            });
        }

        [Test]
        public void Equals_DifferentTruncationCharacter_AreNotEqual()
        {
            // Arrange
            var hash = new EncodingCharacters('|', "^~\\&#");
            var dollar = new EncodingCharacters('|', "^~\\&$");

            // Act / Assert
            Assert.That(dollar, Is.Not.EqualTo(hash));
        }

        [TestCase(null, false, false)]
        [TestCase("", false, false)]
        [TestCase("not a version", false, false)]
        [TestCase("2.3", false, false)]
        [TestCase("2.5.1", false, false)]
        [TestCase("2.6", false, false)]
        [TestCase("2.7", true, false)]
        [TestCase("2.7.1", true, false)]
        [TestCase("2.8", true, true)]
        [TestCase("2.8.1", true, true)]
        [TestCase("2.9", true, true)]
        public void Create_FollowsRulesResolvedForVersion(
            string version, bool expectDeclaredHonoured, bool expectAlwaysInUse)
        {
            // Arrange / Act
            var declared = EncodingCharacters.Create('|', "^~\\&$", version);
            var undeclared = EncodingCharacters.Create('|', "^~\\&", version);

            Assert.Multiple(() =>
            {
                // Assert
                Assert.That(declared.HasTruncationCharacter, Is.EqualTo(expectDeclaredHonoured));
                Assert.That(declared.TruncationCharacter, Is.EqualTo(expectDeclaredHonoured ? '$' : '#'));
                Assert.That(undeclared.HasTruncationCharacter, Is.EqualTo(expectAlwaysInUse));
            });
        }

        // A custom version follows the rules of its numeric part, and an unknown later version follows the
        // highest known version below it, so neither throws or loses the truncation character.
        [TestCase("2.5-XL", "2.5", "^~\\&$", '#', false)]
        [TestCase("2.5-XL", "2.5", "^~\\&", '#', false)]
        [TestCase("2.7-XL", "2.7", "^~\\&$", '$', true)]
        [TestCase("2.7-XL", "2.7", "^~\\&", '#', false)]
        [TestCase("2.8-XL", "2.8", "^~\\&", '#', true)]
        [TestCase("2.9.1", "2.8.1", "^~\\&", '#', true)]
        [TestCase("2.9.1", "2.8.1", "^~\\&$", '$', true)]
        public void Create_CustomOrUnknownVersion_FollowsNearestLowerRules(
            string version,
            string nearestLowerVersion,
            string encodingCharacters,
            char expectedTruncationCharacter,
            bool expectedHasTruncationCharacter)
        {
            // Arrange
            var expected = EncodingCharacters.Create('|', encodingCharacters, nearestLowerVersion);

            // Act
            var sut = EncodingCharacters.Create('|', encodingCharacters, version);
            var unescaped = Escape.UnescapeText("abcde\\P\\", sut);

            Assert.Multiple(() =>
            {
                // Assert
                Assert.That(VersionRulesRegistry.Shared.Resolve(version).Version.Value, Is.EqualTo(nearestLowerVersion));
                Assert.That(sut.TruncationCharacter, Is.EqualTo(expectedTruncationCharacter));
                Assert.That(sut.HasTruncationCharacter, Is.EqualTo(expectedHasTruncationCharacter));
                Assert.That(sut.TruncationCharacter, Is.EqualTo(expected.TruncationCharacter));
                Assert.That(sut.HasTruncationCharacter, Is.EqualTo(expected.HasTruncationCharacter));
                Assert.That(
                    unescaped,
                    Is.EqualTo(expectedHasTruncationCharacter ? $"abcde{expectedTruncationCharacter}" : "abcde\\P\\"));
            });
        }

        [Test]
        public void Create_RulesWithAnotherDefaultTruncationCharacter_UsesThatDefault()
        {
            // Arrange
            var rules = new VersionRulesRegistry().Resolve("2.8")
                .WithVersion(Hl7Version.Parse("2.8-XL"))
                .WithDefaultTruncationCharacter('$');

            // Act
            var sut = EncodingCharacters.Create('|', "^~\\&", rules);

            Assert.Multiple(() =>
            {
                // Assert
                Assert.That(sut.TruncationCharacter, Is.EqualTo('$'));
                Assert.That(sut.HasTruncationCharacter, Is.True);
                Assert.That(Escape.UnescapeText("abcde\\P\\", sut), Is.EqualTo("abcde$"));
            });
        }

        [Test]
        public void Create_FallbackRules_IgnoresDeclaredTruncationCharacter()
        {
            // Arrange / Act
            var sut = EncodingCharacters.Create('|', "^~\\&$", VersionRulesRegistry.Fallback);

            Assert.Multiple(() =>
            {
                // Assert
                Assert.That(sut.ToString(), Is.EqualTo("^~\\&"));
                Assert.That(sut.HasTruncationCharacter, Is.False);
            });
        }

        [TestCase(null, "^~\\&$", '#', false)]
        [TestCase("2.6", "^~\\&$", '#', false)]
        [TestCase("2.7", "^~\\&", '#', false)]
        [TestCase("2.7", "^~\\&$", '$', true)]
        [TestCase("2.7.1", "^~\\&#", '#', true)]
        [TestCase("2.8", "^~\\&", '#', true)]
        [TestCase("2.8", "^~\\&$", '$', true)]
        public void Create_GatesTruncationCharacterOnVersion(
            string version, string encodingCharacters, char expectedTruncationCharacter, bool expectedHasTruncationCharacter)
        {
            // Arrange / Act
            var sut = EncodingCharacters.Create('|', encodingCharacters, version);
            var unescaped = Escape.UnescapeText("abcde\\P\\", sut);

            Assert.Multiple(() =>
            {
                // Assert
                Assert.That(sut.TruncationCharacter, Is.EqualTo(expectedTruncationCharacter));
                Assert.That(sut.HasTruncationCharacter, Is.EqualTo(expectedHasTruncationCharacter));
                Assert.That(
                    unescaped,
                    Is.EqualTo(expectedHasTruncationCharacter ? $"abcde{expectedTruncationCharacter}" : "abcde\\P\\"));
            });
        }

        [TestCase("2.8", "^~#&")]
        [TestCase("2.8", "#~\\&")]
        [TestCase("2.8", "^#\\&")]
        [TestCase("2.8", "^~\\#")]
        [TestCase("2.8.1", "^~#&")]
        public void Create_DefaultTruncationCharacterIsADelimiter_DoesNotSetHasTruncationCharacter(
            string version, string encodingCharacters)
        {
            // Arrange / Act
            var sut = EncodingCharacters.Create('|', encodingCharacters, version);

            // Assert
            Assert.That(sut.HasTruncationCharacter, Is.False);
        }

        [Test]
        public void Create_DefaultTruncationCharacterIsFieldSeparator_DoesNotSetHasTruncationCharacter()
        {
            // Arrange / Act
            var sut = EncodingCharacters.Create('#', "^~\\&", "2.8");

            // Assert
            Assert.That(sut.HasTruncationCharacter, Is.False);
        }

        [TestCase("2.5", "^~\\&$", '#')]
        [TestCase("2.7", "^~\\&^", '#')]
        [TestCase("2.7", "^~\\& ", '#')]
        [TestCase("2.8", "^~\\&\\", '#')]
        [TestCase("2.8", "^~\\&\t", '#')]
        [TestCase("2.8", "^~\\&|", '#')]
        [TestCase("2.8", "^~\\&$%", '$')]
        public void Create_FifthCharacterIgnoredOrExtraCharacters_ReadsMsh2LikeTheParser(
            string version, string encodingCharacters, char expectedTruncationCharacter)
        {
            // Arrange / Act
            var sut = EncodingCharacters.Create('|', encodingCharacters, version);

            Assert.Multiple(() =>
            {
                // Assert
                Assert.That(sut.ToString(), Is.EqualTo("^~\\&"));
                Assert.That(sut.TruncationCharacter, Is.EqualTo(expectedTruncationCharacter));
            });
        }

        [Test]
        public void Constructor_WithTruncationCharacterEqualToFieldSeparator_ThrowsHl7Exception()
        {
            // Arrange / Act / Assert
            Assert.That(
                () => new EncodingCharacters('|', '^', '~', '\\', '&', '|'),
                Throws.TypeOf<HL7Exception>());
        }

        [Test]
        public void Constructor_WithControlCharacterAsTruncationCharacter_ThrowsHl7Exception()
        {
            // Arrange / Act / Assert
            Assert.That(
                () => new EncodingCharacters('|', '^', '~', '\\', '&', '\x01'),
                Throws.TypeOf<HL7Exception>());
        }

        [TestCase("^~\\&|")]
        [TestCase("^~\\&\x01")]
        public void Constructor_FifthCharacterCannotBeTruncationCharacter_IsIgnored(string encodingCharacters)
        {
            // Arrange / Act
            var sut = new EncodingCharacters('|', encodingCharacters);

            Assert.Multiple(() =>
            {
                // Assert
                Assert.That(sut.TruncationCharacter, Is.EqualTo('#'));
                Assert.That(sut.HasTruncationCharacter, Is.False);
            });
        }

        private static readonly object[] EncodingCharactersConstructorTestData =
        {
            new object[] { new EncodingCharacters('|', "^~\\&") },
            new object[] { new EncodingCharacters('?', "]@/$") },
            new object[] { new EncodingCharacters('>', "\"£^*") },
        };
    }
}