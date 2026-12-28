/*
  SPDX-FileCopyrightText: nHapi contributors
  SPDX-License-Identifier: MPL-2.0
*/

namespace NHapi.NUnit.Parser
{
    using System.Linq;

    using global::NUnit.Framework;

    using NHapi.Base.Model;
    using NHapi.Base.Parser;
    using NHapi.Base.Util;
    using NHapi.Model.V251.Message;

    /// <summary>
    /// Tests for <see cref="ParserOptions.EscapeSubcomponentDelimiterInPrimitive"/>.
    /// </summary>
    [TestFixture]
    public class EscapeSubcomponentDelimiterInPrimitiveTests
    {
        private const string Link = "https://example.org/?x=1&y=2";

        private static readonly ParserOptions On = new ParserOptions { EscapeSubcomponentDelimiterInPrimitive = true };

        // the field as it arrives, the value of each repetition and the field as it's written
        private static readonly object[] JoinedValues =
        {
            new object[] { Link, new[] { Link }, @"https://example.org/?x=1\T\y=2" },
            new object[] { "a", new[] { "a" }, "a" },
            new object[] { "a&b&c", new[] { "a&b&c" }, @"a\T\b\T\c" },
            new object[] { "a&&c", new[] { "a&&c" }, @"a\T\\T\c" },
            new object[] { "a & b", new[] { "a & b" }, @"a \T\ b" },
            new object[] { "&b", new[] { "&b" }, @"\T\b" },
            new object[] { "a&", new[] { "a&" }, @"a\T\" },
            new object[] { "a&&", new[] { "a&&" }, @"a\T\\T\" },
            new object[] { "&", new[] { "&" }, @"\T\" },
            new object[] { "a&^c", new[] { "a&" }, @"a\T\^c" },
            new object[] { "a&^&", new[] { "a&" }, @"a\T\" },
            new object[] { @"a\T\b&c", new[] { "a&b&c" }, @"a\T\b\T\c" },
            new object[] { @"a\S\b&c\E\d", new[] { @"a^b&c\d" }, @"a\S\b\T\c\E\d" },
            new object[] { "a&b^c", new[] { "a&b" }, @"a\T\b^c" },
            new object[] { "a&b^c&d", new[] { "a&b" }, @"a\T\b^c&d" },
            new object[] { "a^b&c", new[] { "a" }, "a^b&c" },
            new object[] { "a&b~c~d&e^f", new[] { "a&b", "c", "d&e" }, @"a\T\b~c~d\T\e^f" },
        };

        #region Parse
        [Test]
        public void Parse_OptionOn_JoinsTheFirstComponent(
            [Values("ST", "TX", "FT")] string type,
            [ValueSource(nameof(JoinedValues))] object[] testCase,
            [Values] bool legacy)
        {
            // Arrange
            var parser = CreatePipeParser(legacy);

            // Act
            var message = parser.Parse(Oru(type, (string)testCase[0]), On);

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(GetValues(message), Is.EqualTo((string[])testCase[1]));
                Assert.That(GetObx5(parser.Encode(message)), Is.EqualTo((string)testCase[2]));
                Assert.That(Terser.NumSubComponents(GetObx(message).GetField(5, 0), 1), Is.EqualTo(1));
            });
        }

        [TestCase("NM", "2.5.1", "1&2")]
        [TestCase("SI", "2.5.1", "1&2")]
        [TestCase("ID", "2.5.1", "A&B")]
        [TestCase("IS", "2.5.1", "A&B")]
        [TestCase("DT", "2.5.1", "20240101&x")]
        [TestCase("TM", "2.5.1", "1200&x")]
        [TestCase("DTM", "2.6", "20240101&x")]
        [TestCase("ST", "2.1", "a&b")]
        [TestCase("ST", "2.3", "a&b")]
        [TestCase("ST", "2.8.1", "a&b")]
        public void Parse_OptionOn_JoinsEveryPrimitiveType(string type, string version, string value)
        {
            // Arrange
            var parser = new PipeParser();

            // Act
            var message = parser.Parse(Oru(type, value, version), On);

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(GetValues(message), Is.EqualTo(new[] { value }));
                Assert.That(GetObx5(parser.Encode(message)), Is.EqualTo(value.Replace("&", @"\T\")));
            });
        }

        [Test]
        public void Parse_OptionOn_LeavesCompositeTypesAlone(
            [Values("a&b^c&d", "a&^c", "a&", "&", "&b")] string value,
            [Values] bool legacy)
        {
            // Arrange
            var parser = CreatePipeParser(legacy);
            var expected = parser.Parse(Oru("CE", value), new ParserOptions());

            // Act
            var message = parser.Parse(Oru("CE", value), On);

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(GetObx5(parser.Encode(message)), Is.EqualTo(GetObx5(parser.Encode(expected))));
                Assert.That(
                    Terser.NumSubComponents(GetObx(message).GetField(5, 0), 1),
                    Is.EqualTo(Terser.NumSubComponents(GetObx(expected).GetField(5, 0), 1)));
            });
        }

        [Test]
        public void Parse_OptionOnWithoutAType_AcceptsWhatParsesWithoutTheOption(
            [Values("&", "")] string value,
            [Values] bool legacy)
        {
            // Arrange
            var parser = CreatePipeParser(legacy);

            // Act
            var message = parser.Parse(Oru(string.Empty, value), On);

            // Assert
            Assert.That(GetObx5(parser.Encode(message)), Is.Empty);
        }

        [Test]
        public void Parse_OptionOnWithASplitEscapeSequence_ReadsEachPartOnItsOwn([Values] bool legacy)
        {
            // Arrange
            var parser = CreatePipeParser(legacy);

            // Act
            var message = parser.Parse(Oru("ST", @"a\X4&1\b"), On);

            // Assert
            Assert.That(GetValues(message), Is.EqualTo(new[] { @"a\X4&1\b" }));
        }

        [TestCase("a&b", "c&d", "c&d", @"c\T\d")]
        [TestCase("a&b&c", "d&e", "d&e", @"d\T\e")]
        [TestCase("a", "c&d", "c&d", @"c\T\d")]
        [TestCase("a&b", "c", "c", "c")]
        [TestCase("a&b", "c&", "c&", @"c\T\")]
        [TestCase("a&b", "&d", "&d", @"\T\d")]
        [TestCase("a&b^x", "c&d^y&z", "c&d", @"c\T\d^y&z")]
        public void Parse_SegmentParsedAgain_JoinsTheNewValue(string first, string second, string value, string output)
        {
            foreach (var firstOptions in new[] { On, new ParserOptions() })
            {
                // Arrange
                var parser = new PipeParser();
                var message = parser.Parse(Oru("ST", first), firstOptions);
                var obx = GetObx(message);

                // Act
                parser.Parse(obx, $"OBX|1|ST|X||{second}", new EncodingCharacters('|', null), On);

                // Assert
                Assert.Multiple(() =>
                {
                    Assert.That(GetValues(message), Is.EqualTo(new[] { value }));
                    Assert.That(GetObx5(parser.Encode(message)), Is.EqualTo(output));
                });
            }
        }

        [Test]
        public void Parse_MessageParsedAgain_JoinsTheNewValue([Values("ST", "CE")] string firstType, [Values] bool legacy)
        {
            // Arrange
            var parser = CreatePipeParser(legacy);
            var message = parser.Parse(Oru(firstType, "a&b"), On);

            // Act
            if (parser is PipeParser pipeParser)
            {
                pipeParser.Parse(message, Oru("ST", "c&d"), On);
            }
            else
            {
                ((LegacyPipeParser)parser).Parse(GetObx(message), "OBX|1|ST|X||c&d", new EncodingCharacters('|', null), On);
            }

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(GetValues(message), Is.EqualTo(new[] { "c&d" }));
                Assert.That(GetObx5(parser.Encode(message)), Is.EqualTo(@"c\T\d"));
            });
        }

        [Test]
        public void Parse_LaterComponentWithoutText_IsLeftOutWhenWritten([Values] bool option)
        {
            // Arrange
            var parser = new PipeParser();
            var options = new ParserOptions { EscapeSubcomponentDelimiterInPrimitive = option };

            // Act
            var message = parser.Parse(Oru("ST", "a^&"), options);

            // Assert
            Assert.That(GetObx5(parser.Encode(message)), Is.EqualTo("a"));
        }

        [Test]
        public void Parse_OptionOn_LeavesOtherFieldsAlone()
        {
            // Arrange
            var parser = new PipeParser();
            var text = Oru("ST", "x") + "NTE|1||a&b\rZZZ|1|2|3|4|a&b\r";

            // Act
            var encoded = parser.Encode(parser.Parse(text, On));

            // Assert
            Assert.That(encoded, Does.Contain("NTE|1||a&b\r").And.Contain("ZZZ|1|2|3|4|a&b\r"));
        }

        [Test]
        public void Parse_OptionOn_UsesTheSeparatorOfTheMessage([Values] bool legacy)
        {
            // Arrange
            var parser = CreatePipeParser(legacy);
            var text = "MSH|^~\\@|A|B|C|D|20240101||ORU^R01|1|P|2.5.1\rPID|1\rOBR|1\rOBX|1|ST|X||a@b&c\r";

            // Act
            var message = parser.Parse(text, On);

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(GetValues(message), Is.EqualTo(new[] { "a@b&c" }));
                Assert.That(GetObx5(parser.Encode(message)), Is.EqualTo(@"a\T\b&c"));
            });
        }

        [Test]
        public void Parse_SegmentOnItsOwn_UsesTheGivenSeparator()
        {
            // Arrange
            var obx = new ORU_R01().GetPATIENT_RESULT().GetORDER_OBSERVATION().GetOBSERVATION().OBX;

            // Act
            new PipeParser().Parse(obx, "OBX|1|ST|X||a@b", new EncodingCharacters('|', "^~\\@"), On);

            // Assert
            Assert.That(((Varies)obx.GetField(5, 0)).Data.ToString(), Is.EqualTo("a@b"));
        }

        [Test]
        public void Parse_OptionOnWithFallbackType_JoinsTheFirstComponent([Values("", "ZZ")] string type)
        {
            // Arrange
            var options = new ParserOptions
            {
                DefaultObx2Type = "ST",
                InvalidObx2Type = "ST",
                EscapeSubcomponentDelimiterInPrimitive = true,
            };

            // Act
            var message = new PipeParser().Parse(Oru(type, Link), options);

            // Assert
            Assert.That(GetValues(message), Is.EqualTo(new[] { Link }));
        }

        [Test]
        public void Parse_OptionOff_KeepsTheSubcomponents([Values] bool legacy)
        {
            // Arrange
            var parser = CreatePipeParser(legacy);

            // Act
            var message = parser.Parse(Oru("ST", Link), new ParserOptions());

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(new ParserOptions().EscapeSubcomponentDelimiterInPrimitive, Is.False);
                Assert.That(Terser.Get(GetObx(message), 5, 0, 1, 1), Is.EqualTo("https://example.org/?x=1"));
                Assert.That(Terser.Get(GetObx(message), 5, 0, 1, 2), Is.EqualTo("y=2"));
                Assert.That(GetObx5(parser.Encode(message)), Is.EqualTo(Link));
            });
        }

        [Test]
        public void Parse_XmlWithoutASubcomponentSeparator_KeepsTheParts([Values] bool legacy)
        {
            // Arrange
            var parser = CreateXmlParser(legacy);
            var xml = parser.Encode(new PipeParser().Parse(Oru("ST", "PLACEHOLDER")))
                .Replace("PLACEHOLDER", "<CE.1><CE.1>a</CE.1><CE.2>b</CE.2></CE.1>")
                .Replace(@"^~\&amp;</MSH.2>", @"^~\</MSH.2>");

            // Act
            var message = parser.Parse(xml, On);

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(Terser.Get((ISegment)message.GetStructure("MSH"), 2, 0, 1, 1), Is.EqualTo(@"^~\"));
                Assert.That(GetValues(message), Is.EqualTo(new[] { "a" }));
                Assert.That(Terser.Get(GetObx(message), 5, 0, 1, 2), Is.EqualTo("b"));
            });
        }

        [Test]
        public void Parse_XmlWithNestedParts_JoinsThem([Values] bool legacy)
        {
            // Arrange
            var parser = CreateXmlParser(legacy);
            var xml = parser.Encode(new PipeParser().Parse(Oru("ST", "PLACEHOLDER")))
                .Replace("PLACEHOLDER", "<CE.1><CE.1>a</CE.1><CE.2>b</CE.2></CE.1><CE.2>c</CE.2>");

            // Act
            var message = parser.Parse(xml, On);

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(GetValues(message), Is.EqualTo(new[] { "a&b" }));
                Assert.That(Terser.Get(GetObx(message), 5, 0, 2, 1), Is.EqualTo("c"));
            });
        }
        #endregion

        #region FixOBX5
        [Test]
        public void FixOBX5_TypedField_JoinsTheParts()
        {
            // Arrange
            var obx = GetObx(new PipeParser().Parse(Oru("ST", "a&b"), new ParserOptions()));

            // Act
            Varies.FixOBX5(obx, new DefaultModelClassFactory(), On);

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(((Varies)obx.GetField(5, 0)).Data.ToString(), Is.EqualTo("a&b"));
                Assert.That(Terser.NumSubComponents(obx.GetField(5, 0), 1), Is.EqualTo(1));
            });
        }

        [Test]
        public void FixOBX5_MessageWithoutEncodingCharacters_UsesTheUsualSeparator()
        {
            // Arrange
            var obx = new ORU_R01().GetPATIENT_RESULT().GetORDER_OBSERVATION().GetOBSERVATION().OBX;
            obx.ValueType.Value = "ST";
            Terser.Set(obx, 5, 0, 1, 1, "a");
            Terser.Set(obx, 5, 0, 1, 2, "b");

            // Act
            Varies.FixOBX5(obx, new DefaultModelClassFactory(), On);

            // Assert
            Assert.That(((Varies)obx.GetField(5, 0)).Data.ToString(), Is.EqualTo("a&b"));
        }
        #endregion

        #region Encode
        [Test]
        public void Encode_Xml_CarriesTheWholeText([Values] bool legacy)
        {
            // Arrange
            var parser = CreateXmlParser(legacy);
            var message = new PipeParser().Parse(Oru("ST", Link), On);

            // Act
            var xml = parser.Encode(message);

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(xml, Does.Contain("<OBX.5>https://example.org/?x=1&amp;y=2</OBX.5>"));
                Assert.That(GetValues(parser.Parse(xml, On)), Is.EqualTo(new[] { Link }));
            });
        }
        #endregion

        private static ParserBase CreatePipeParser(bool legacy)
        {
            return legacy ? (ParserBase)new LegacyPipeParser() : new PipeParser();
        }

        private static ParserBase CreateXmlParser(bool legacy)
        {
            return legacy ? (ParserBase)new LegacyDefaultXMLParser() : new DefaultXMLParser();
        }

        private static ISegment GetObx(IMessage message)
        {
            // from v2.6 the first OBX of the structure belongs to the patient
            return new Terser(message).GetSegment(
                string.CompareOrdinal(message.Version, "2.6") < 0
                    ? "/.OBX"
                    : "/PATIENT_RESULT/ORDER_OBSERVATION/OBSERVATION/OBX");
        }

        private static string[] GetValues(IMessage message)
        {
            return GetObx(message).GetField(5).Select(f => ((IPrimitive)((Varies)f).Data).Value).ToArray();
        }

        private static string GetObx5(string message)
        {
            return message.Split('\r').Single(s => s.StartsWith("OBX")).Split('|').ElementAtOrDefault(5) ?? string.Empty;
        }

        private static string Oru(string type, string value, string version = "2.5.1")
        {
            return $"MSH|^~\\&|A|B|C|D|20240101||ORU^R01|1|P|{version}\r"
                 + "PID|1\r"
                 + "OBR|1\r"
                 + $"OBX|1|{type}|X||{value}\r";
        }
    }
}