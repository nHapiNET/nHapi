/*
  SPDX-FileCopyrightText: nHapi contributors
  SPDX-License-Identifier: MPL-2.0
*/

namespace NHapi.Base.NUnit.Parser
{
    using System.Collections.Generic;

    using global::NUnit.Framework;

    using NHapi.Base.Parser;
    using NHapi.Base.Util;
    using NHapi.Model.V26.Message;

    /// <summary>
    /// Pins how <see cref="PipeParser"/> splits segments, fields, repetitions and components, so that
    /// changes to the split implementation can be shown to give identical results.
    /// </summary>
    [TestFixture]
    public class PipeParserSplitTests
    {
        private const string Alphabet = "a|^~&\r";

        private const int MaxCompositeLength = 5;

        #region Split
        [TestCaseSource(nameof(SingleCharacterDelimiterCases))]
        public void Split_SingleCharacterDelimiter_ReturnsExpectedComponents(
            string composite, string delimiter, string[] expected)
        {
            // Act
            var actual = PipeParser.Split(composite, delimiter);

            // Assert
            Assert.That(actual, Is.EqualTo(expected));
        }

        [TestCase("abc", "")]
        [TestCase("abc", null)]
        public void Split_EmptyOrNullDelimiter_ReturnsWholeComposite(string composite, string delimiter)
        {
            // Act
            var actual = PipeParser.Split(composite, delimiter);

            // Assert
            Assert.That(actual, Is.EqualTo(new[] { "abc" }));
        }

        [TestCase("", "")]
        [TestCase(null, null)]
        public void Split_EmptyCompositeAndDelimiter_ReturnsEmptyArray(string composite, string delimiter)
        {
            // Act
            var actual = PipeParser.Split(composite, delimiter);

            // Assert
            Assert.That(actual, Is.Empty);
        }

        [Test]
        public void Split_MultiCharacterDelimiter_ReturnsEachDelimiterCharacterAsAComponent()
        {
            // Act
            var actual = PipeParser.Split("a|b^^c|", "|^");

            // Assert
            Assert.That(actual, Is.EqualTo(new[] { "a", "|", "b", "^", "^", "c", "|" }));
        }

        [TestCaseSource(nameof(DifferentialCases))]
        public void Split_GivesSameResultAsLegacyPipeParserSplit(string composite, string delimiter)
        {
            // Arrange
            var expected = LegacyPipeParser.Split(composite, delimiter);

            // Act
            var actual = PipeParser.Split(composite, delimiter);

            // Assert
            Assert.That(actual, Is.EqualTo(expected));
        }

        [TestCase("|")]
        [TestCase("^")]
        [TestCase("~")]
        [TestCase("&")]
        [TestCase("\r")]
        [TestCase("|^")]
        [TestCase("~&\r")]
        public void Split_EveryShortComposite_GivesSameResultAsLegacyPipeParserSplit(string delimiter)
        {
            // Arrange
            var composites = AllComposites(Alphabet, MaxCompositeLength);

            // Act & Assert
            Assert.Multiple(() =>
            {
                foreach (var composite in composites)
                {
                    Assert.That(
                        PipeParser.Split(composite, delimiter),
                        Is.EqualTo(LegacyPipeParser.Split(composite, delimiter)),
                        $"Composite \"{Escape(composite)}\" split on \"{Escape(delimiter)}\"");
                }
            });
        }

        [TestCase('|')]
        [TestCase('^')]
        [TestCase('~')]
        [TestCase('&')]
        [TestCase('\r')]
        public void Split_CharDelimiter_GivesSameResultAsStringDelimiter(char delimiter)
        {
            // Arrange
            var composites = AllComposites(Alphabet, MaxCompositeLength);
            composites.Add(null);

            // Act & Assert
            Assert.Multiple(() =>
            {
                foreach (var composite in composites)
                {
                    Assert.That(
                        PipeParser.Split(composite, delimiter),
                        Is.EqualTo(PipeParser.Split(composite, delimiter.ToString())),
                        $"Composite \"{Escape(composite)}\" split on '{Escape(delimiter.ToString())}'");
                }
            });
        }
        #endregion

        #region Parse
        [Test]
        public void Parse_EmptyFieldsAndLoneRepetitionSeparators_GiveExpectedRepetitionCounts()
        {
            // Arrange
            var message =
                "MSH|^~\\&|SENDING|FACILITY|RECEIVING|FACILITY|20261218120000||ADT^A01^ADT_A01|MSG00001|P|2.6\r"
                + "EVN|A01|20261218120000\r"
                + "PID|1||~|~~|a~|~b||\r";
            var parser = new PipeParser();

            // Act
            var adt = (ADT_A01)parser.Parse(message);

            // Assert
            var terser = new Terser(adt);
            Assert.Multiple(() =>
            {
                Assert.That(adt.PID.GetField(2), Is.Empty, "PID-2 is empty");
                Assert.That(adt.PID.GetField(3), Has.Length.EqualTo(1), "PID-3 is a lone ~");
                Assert.That(adt.PID.GetField(4), Has.Length.EqualTo(2), "PID-4 is ~~");
                Assert.That(adt.PID.GetField(5), Has.Length.EqualTo(1), "PID-5 is a~");
                Assert.That(adt.PID.GetField(6), Has.Length.EqualTo(2), "PID-6 is ~b");
                Assert.That(adt.PID.GetField(7), Is.Empty, "PID-7 is empty before a trailing delimiter");
                Assert.That(terser.Get("/PID-5(0)-1"), Is.EqualTo("a"));
                Assert.That(terser.Get("/PID-6(1)-1"), Is.EqualTo("b"));
            });
        }

        [Test]
        public void Parse_DefaultEncodingCharacters_SetsMsh1AndMsh2WithoutSplittingThem()
        {
            // Arrange
            var message =
                "MSH|^~\\&|SENDING|FACILITY|RECEIVING|FACILITY|20261218120000||ADT^A01^ADT_A01|MSG00001|P|2.6\r"
                + "EVN|A01|20261218120000\r"
                + "PID|1||12345\r";
            var parser = new PipeParser();

            // Act
            var adt = (ADT_A01)parser.Parse(message);

            // Assert
            var terser = new Terser(adt);
            Assert.Multiple(() =>
            {
                Assert.That(terser.Get("/MSH-1"), Is.EqualTo("|"));
                Assert.That(terser.Get("/MSH-2"), Is.EqualTo("^~\\&"));
                Assert.That(adt.MSH.GetField(2), Has.Length.EqualTo(1));
            });
        }

        [Test]
        public void Parse_CustomEncodingCharacters_SplitsOnThemAndRoundTrips()
        {
            // Arrange
            var message =
                "MSH#$*@%#SENDING#FACILITY#RECEIVING#FACILITY#20261218120000##ADT$A01$ADT_A01#MSG00002#P#2.6\r"
                + "EVN#A01#20261218120000\r"
                + "PID#1##A1$$$HOSP%1.2.3%ISO*B2##Smith$John\r";
            var parser = new PipeParser();

            // Act
            var adt = (ADT_A01)parser.Parse(message);
            var encoded = parser.Encode(adt);

            // Assert
            var terser = new Terser(adt);
            Assert.Multiple(() =>
            {
                Assert.That(terser.Get("/MSH-1"), Is.EqualTo("#"));
                Assert.That(terser.Get("/MSH-2"), Is.EqualTo("$*@%"));
                Assert.That(terser.Get("/MSH-9-2"), Is.EqualTo("A01"));
                Assert.That(adt.PID.GetField(3), Has.Length.EqualTo(2));
                Assert.That(terser.Get("/PID-3(1)-1"), Is.EqualTo("B2"));
                Assert.That(terser.Get("/PID-5-1"), Is.EqualTo("Smith"));
                Assert.That(terser.Get("/PID-5-2"), Is.EqualTo("John"));
                Assert.That(terser.Get("/PID-3(0)-4-2"), Is.EqualTo("1.2.3"));
                Assert.That(encoded, Is.EqualTo(message));
            });
        }

        [Test]
        public void Parse_EscapedDelimiters_AreUnescapedAfterSplitting()
        {
            // Arrange
            var message =
                "MSH|^~\\&|SENDING|FACILITY|RECEIVING|FACILITY|20261218120000||ADT^A01^ADT_A01|MSG00003|P|2.6\r"
                + "EVN|A01|20261218120000\r"
                + "PID|1||12345||O\\F\\Brien^Mary\\S\\Ann\\R\\Jo\\T\\Co\r";
            var parser = new PipeParser();

            // Act
            var adt = (ADT_A01)parser.Parse(message);

            // Assert
            var terser = new Terser(adt);
            Assert.Multiple(() =>
            {
                Assert.That(adt.PID.GetField(5), Has.Length.EqualTo(1));
                Assert.That(terser.Get("/PID-5-1"), Is.EqualTo("O|Brien"));
                Assert.That(terser.Get("/PID-5-2"), Is.EqualTo("Mary^Ann~Jo&Co"));
            });
        }

        [Test]
        public void Parse_TypicalMessage_RoundTripsByteForByte()
        {
            // Arrange
            var message =
                "MSH|^~\\&|SENDING|FACILITY|RECEIVING|FACILITY|20261218120000||ADT^A01^ADT_A01|MSG00004|P|2.6\r"
                + "EVN|A01|20261218120000\r"
                + "PID|1||12345^^^HOSP&1.2.3&ISO^MR~67890^^^NHS^NH||O\\F\\Brien^Mary\\S\\Ann^^^^^L||19800101|F|||"
                + "1 High Street^^Leeds^^LS1 1AA^GBR\r"
                + "PV1|1|I|WARD1^BED2^^HOSP||||1234^Smith^John\r";
            var parser = new PipeParser();

            // Act
            var encoded = parser.Encode(parser.Parse(message));

            // Assert
            Assert.That(encoded, Is.EqualTo(message));
        }
        #endregion

#pragma warning disable SA1201
        private static IEnumerable<TestCaseData> SingleCharacterDelimiterCases()
        {
            yield return new TestCaseData(null, "|", new string[0]).SetName("Split_NullComposite");
            yield return new TestCaseData(string.Empty, "|", new string[0]).SetName("Split_EmptyComposite");
            yield return new TestCaseData("a", "|", new[] { "a" }).SetName("Split_NoDelimiter");
            yield return new TestCaseData("|", "|", new string[] { null }).SetName("Split_LoneDelimiter");
            yield return new TestCaseData("||", "|", new string[] { null, null }).SetName("Split_TwoDelimiters");
            yield return new TestCaseData("a|", "|", new[] { "a" }).SetName("Split_TrailingDelimiter");
            yield return new TestCaseData("a||", "|", new[] { "a", null }).SetName("Split_TwoTrailingDelimiters");
            yield return new TestCaseData("|a", "|", new[] { null, "a" }).SetName("Split_LeadingDelimiter");
            yield return new TestCaseData("a||b", "|", new[] { "a", null, "b" }).SetName("Split_ConsecutiveDelimiters");
            yield return new TestCaseData("~", "~", new string[] { null }).SetName("Split_LoneRepetitionSeparator");
            yield return new TestCaseData("^~\\&", "~", new[] { "^", "\\&" }).SetName("Split_Msh2OnRepetitionSeparator");
            yield return new TestCaseData("MSH|^~\\&|A", "|", new[] { "MSH", "^~\\&", "A" }).SetName("Split_MshOnFieldSeparator");
            yield return new TestCaseData("O\\F\\Brien|x", "|", new[] { "O\\F\\Brien", "x" }).SetName("Split_EscapeSequenceIsNotSplit");
            yield return new TestCaseData("a\rb\r", "\r", new[] { "a", "b" }).SetName("Split_SegmentDelimiter");
        }

        private static IEnumerable<TestCaseData> DifferentialCases()
        {
            var composites = new[]
            {
                null, string.Empty, "a", "|", "||", "|||", "a|", "a||", "|a", "|a|", "a||b", "~", "~~", "a~", "~a",
                "^~\\&", "MSH|^~\\&|A||B|", "O\\F\\Brien", "a^b&c~d|e", "\r", "a\rb\r\r",
            };
            var delimiters = new[] { "|", "^", "~", "&", "\r", "|^", string.Empty, null };

            foreach (var composite in composites)
            {
                foreach (var delimiter in delimiters)
                {
                    yield return new TestCaseData(composite, delimiter);
                }
            }
        }

        /// <summary>
        /// Builds every string of up to <paramref name="maxLength"/> characters from <paramref name="alphabet"/>,
        /// including the empty string.
        /// </summary>
        private static List<string> AllComposites(string alphabet, int maxLength)
        {
            var composites = new List<string> { string.Empty };
            var previous = new List<string> { string.Empty };
            for (var length = 1; length <= maxLength; length++)
            {
                var current = new List<string>();
                foreach (var prefix in previous)
                {
                    foreach (var character in alphabet)
                    {
                        current.Add(prefix + character);
                    }
                }

                composites.AddRange(current);
                previous = current;
            }

            return composites;
        }

        private static string Escape(string value)
        {
            return value?.Replace("\r", "\\r") ?? "null";
        }
#pragma warning restore SA1201
    }
}