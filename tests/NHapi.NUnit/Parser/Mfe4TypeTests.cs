/*
  SPDX-FileCopyrightText: nHapi contributors
  SPDX-License-Identifier: MPL-2.0
*/

namespace NHapi.NUnit.Parser
{
    using System;
    using System.Linq;

    using global::NUnit.Framework;

    using NHapi.Base;
    using NHapi.Base.Model;
    using NHapi.Base.Parser;
    using NHapi.Base.Util;
    using NHapi.Base.Validation.Implementation;

    /// <summary>
    /// Tests for the data type of MFE-4, which MFE-5 gives from v2.3.1.
    /// </summary>
    [TestFixture]
    public class Mfe4TypeTests
    {
        private static readonly ParserOptions On = new ParserOptions { EscapeSubcomponentDelimiterInPrimitive = true };

        private static readonly ParserOptions Off = new ParserOptions();

        private static readonly Func<Type>[] UnusableTypes =
        {
            () => throw new InvalidOperationException(),
            () => throw new HL7Exception("unknown"),
            () => null,
            () => typeof(string),
            () => typeof(AbstractPrimitive),
            () => typeof(NoConstructorType),
            () => typeof(ThrowingConstructorType),
            () => typeof(ThrowingValueType),
        };

        #region Pipe
        [Test]
        public void Parse_KnownType_TypesTheKey(
            [Values("2.3.1", "2.4", "2.5", "2.5.1", "2.6", "2.7", "2.7.1", "2.8", "2.8.1")] string version,
            [Values] bool legacy)
        {
            // Arrange
            var parser = CreatePipeParser(legacy);
            var type = string.CompareOrdinal(version, "2.6") < 0 ? "CE" : "CWE";

            // Act
            var message = parser.Parse(Mfn(version, "BUD^Buddhist^HL70006", type), Off);

            // Assert
            var key = GetKeys(message).Single();
            Assert.Multiple(() =>
            {
                Assert.That(key.Data, Is.InstanceOf<IComposite>());
                Assert.That(key.Data.GetType().Name, Is.EqualTo(type));
                Assert.That(key.Data.GetType().Namespace, Does.EndWith($"V{version.Replace(".", string.Empty)}.Datatype"));
                Assert.That(Terser.Get(GetMfe(message), 4, 0, 2, 1), Is.EqualTo("Buddhist"));
                Assert.That(GetMfeText(parser.Encode(message)), Is.EqualTo($"MFE|MAD|1||BUD^Buddhist^HL70006|{type}"));
            });
        }

        [Test]
        public void Parse_GenericMessage_TypesTheKey(
            [Values("2.3.1", "2.5.1", "2.8.1")] string version,
            [Values] bool legacy)
        {
            // Arrange
            var parser = CreatePipeParser(legacy);
            var text = Mfn(version, "a&b", "ST").Replace("MFN^M02", "MFN^Z99");

            // Act
            var message = parser.Parse(text, On);

            // Assert
            var key = ((Varies)((ISegment)message.GetStructure("MFE")).GetField(4, 0)).Data;
            Assert.Multiple(() =>
            {
                Assert.That(message, Is.InstanceOf<GenericMessage>());
                Assert.That(key.TypeName, Is.EqualTo("ST"));
                Assert.That(key.ToString(), Is.EqualTo("a&b"));
            });
        }

        [Test]
        public void Parse_Version23_LeavesTheKeyAlone([Values("MFN^M02", "MFN^Z99")] string messageType, [Values] bool legacy)
        {
            // Arrange
            var parser = CreatePipeParser(legacy);
            var text = Mfn("2.3", "a&b^c", "ST").Replace("MFN^M02", messageType);

            // Act
            var message = parser.Parse(text, On);

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(GetMfe(message).GetField(4, 0), Is.InstanceOf<NHapi.Model.V23.Datatype.CE>());
                Assert.That(GetMfeText(parser.Encode(message)), Is.EqualTo("MFE|MAD|1||a&b^c|ST"));
            });
        }

        [Test]
        public void Parse_Version23WithoutKeyType_AddsNoField()
        {
            // Act
            var message = new PipeParser().Parse(Mfn("2.3", "a", string.Empty), Off);

            // Assert
            Assert.That(GetMfe(message).NumFields(), Is.EqualTo(4));
        }

        [Test]
        public void Parse_Repetitions_TakeTheirOwnType([Values] bool legacy)
        {
            // Arrange
            var parser = CreatePipeParser(legacy);

            // Act
            var message = parser.Parse(Mfn("2.5.1", "3A^RM17~BUD^Buddhist~x~y~z^1", "PL~CE~ST~ZZ"), Off);

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(
                    GetKeys(message).Select(k => k.Data.GetType().Name),
                    Is.EqualTo(new[] { "PL", "CE", "ST", "GenericPrimitive", "GenericComposite" }));
                Assert.That(
                    GetMfeText(parser.Encode(message)),
                    Is.EqualTo("MFE|MAD|1||3A^RM17~BUD^Buddhist~x~y~z^1|PL~CE~ST~ZZ"));
            });
        }

        [Test]
        public void Parse_UnusableType_LeavesTheKeyAsItIs(
            [Values("", "\"\"", "ZZ", "ce", "CE[]", "CE, x", "~CE", "DTM")] string type,
            [Values("2.3.1", "2.4")] string version,
            [Values] bool legacy)
        {
            // Arrange
            var parser = CreatePipeParser(legacy);
            var text = Mfn(version, "a&b^c^^d", type);

            // Act
            var message = parser.Parse(text, On);

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(GetKeys(message).Single().Data, Is.InstanceOf<GenericComposite>());
                Assert.That(GetMfeText(parser.Encode(message)), Is.EqualTo(GetMfeText(text).TrimEnd('|')));
            });
        }

        [TestCase("CE", "a&b^c^^d&&e^^f^g^h&i^j")]
        [TestCase("PL", "a&b^c^^d&1&ISO&x^^^^^^^^^^^z")]
        [TestCase("ST", "a&b^c&d^e")]
        [TestCase("NM", "1^2")]
        [TestCase("CE", @"a\T\b^c\S\d")]
        public void Parse_OptionOff_WritesTheKeyBackAsItArrived(string type, string value)
        {
            foreach (var parser in new[] { CreatePipeParser(false), CreatePipeParser(true) })
            {
                // Act
                var message = parser.Parse(Mfn("2.5.1", value, type), Off);

                // Assert
                Assert.Multiple(() =>
                {
                    Assert.That(GetKeys(message).Single().TypeName, Is.EqualTo(type));
                    Assert.That(GetMfeText(parser.Encode(message)), Is.EqualTo($"MFE|MAD|1||{value}|{type}"));
                });
            }
        }

        [Test]
        public void Parse_OptionOn_JoinsPrimitiveKeys(
            [Values("2.3.1", "2.5.1", "2.8.1")] string version,
            [Values] bool legacy)
        {
            // Arrange
            var parser = CreatePipeParser(legacy);

            // Act
            var message = parser.Parse(Mfn(version, "a&b^c&d~e&f~g&~h&i", "ST~PL~ST~ZZ"), On);

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(Terser.Get(GetMfe(message), 4, 0, 1, 1), Is.EqualTo("a&b"));
                Assert.That(Terser.Get(GetMfe(message), 4, 1, 1, 1), Is.EqualTo("e"));
                Assert.That(Terser.Get(GetMfe(message), 4, 2, 1, 1), Is.EqualTo("g&"));
                Assert.That(Terser.Get(GetMfe(message), 4, 3, 1, 1), Is.EqualTo("h"));
                Assert.That(
                    GetMfeText(parser.Encode(message)),
                    Is.EqualTo(@"MFE|MAD|1||a\T\b^c&d~e&f~g\T\~h&i|ST~PL~ST~ZZ"));
            });
        }

        [Test]
        public void Parse_SegmentParsedAgain_UsesTheNewType(
            [Values("CE", "NM", "ST", "ZZ")] string firstType,
            [Values("CE", "PL", "ST", "ZZ")] string secondType,
            [Values] bool legacy)
        {
            // Arrange
            var parser = CreatePipeParser(legacy);
            parser.ValidationContext = new StrictValidation();
            var message = parser.Parse(Mfn("2.5.1", "1", firstType), Off);

            // Act
            ParseSegment(parser, GetMfe(message), $"MFE|MAD|1||x&y^z|{secondType}");

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(
                    GetKeys(message).Single().Data.GetType().Name,
                    Is.EqualTo(secondType == "ZZ" ? "GenericComposite" : secondType));
                Assert.That(GetMfeText(parser.Encode(message)), Is.EqualTo($"MFE|MAD|1||x&y^z|{secondType}"));
            });
        }

        [Test]
        public void Parse_ValueNotAllowedForItsType_NamesTheField([Values] bool legacy)
        {
            // Arrange
            var parser = CreatePipeParser(legacy);
            var text = Mfn("2.5.1", new string('x', 201), "ID");

            // Act / Assert
            Assert.That(
                () => parser.Parse(text, Off),
                Throws.InstanceOf<HL7Exception>()
                    .With.Property(nameof(HL7Exception.SegmentName)).EqualTo("MFE")
                    .And.Property(nameof(HL7Exception.FieldPosition)).EqualTo(4));
        }

        [TestCaseSource(nameof(UnusableTypes))]
        public void Parse_FactoryGivesNoUsableType_LeavesTheKeyAsItIs(Func<Type> getType)
        {
            // Arrange
            var factory = new CustomTypeFactory(getType);
            var text = Mfn("2.5.1", "a&b^c", "CE");
            var parsers = new ParserBase[] { new PipeParser(factory), new LegacyPipeParser(factory) };

            foreach (var parser in parsers)
            {
                foreach (var options in new[] { Off, On })
                {
                    // Act
                    var message = parser.Parse(text, options);

                    // Assert
                    Assert.Multiple(() =>
                    {
                        Assert.That(GetKeys(message).Single().Data, Is.InstanceOf<GenericComposite>());
                        Assert.That(GetMfeText(parser.Encode(message)), Is.EqualTo("MFE|MAD|1||a&b^c|CE"));
                    });
                }
            }
        }

        [Test]
        public void Parse_FactoryThrowsFatalException_IsNotHidden()
        {
            // Arrange
            var parser = new PipeParser(new CustomTypeFactory(() => throw new OutOfMemoryException()));

            // Act / Assert
            Assert.That(
                () => parser.Parse(Mfn("2.5.1", "a", "CE"), Off),
                Throws.InstanceOf<OutOfMemoryException>());
        }

        [Test]
        public void Parse_Acknowledgement_IsNotAffected(
            [Values("2.3", "2.3.1", "2.5.1", "2.8.1")] string version,
            [Values] bool option,
            [Values] bool legacy)
        {
            // Arrange
            var parser = CreatePipeParser(legacy);
            var text = Msh("MFK^M01", version) + "MSA|AA|1\rMFI|PRA||UPD|||AL\rMFA|MAD|1||S|a&b^c|ST\r";

            // Act
            var message = parser.Parse(text, option ? On : Off);

            // Assert
            Assert.That(parser.Encode(message), Does.Contain("MFA|MAD|1||S|a&b^c|ST"));
        }
        #endregion

        #region XML
        [Test]
        public void Parse_Xml_TypesTheKey([Values("2.3.1", "2.5.1", "2.8.1")] string version, [Values] bool legacy)
        {
            // Arrange
            var parser = CreateXmlParser(legacy);
            var xml = parser.Encode(new PipeParser().Parse(Mfn(version, "3A^RM17~x~y", "PL~ST~ZZ"), Off));

            // Act
            var message = parser.Parse(xml, Off);

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(xml, Does.Contain("<PL.1>"));
                Assert.That(
                    GetKeys(message).Select(k => k.Data.GetType().Name),
                    Is.EqualTo(new[] { "PL", "ST", "GenericPrimitive" }));
                Assert.That(
                    GetMfeText(new PipeParser().Encode(message)),
                    Is.EqualTo("MFE|MAD|1||3A^RM17~x~y|PL~ST~ZZ"));
            });
        }

        [Test]
        public void Parse_XmlWithNestedParts_FollowsTheOption([Values] bool option, [Values] bool legacy)
        {
            // Arrange
            var parser = CreateXmlParser(legacy);
            var xml = parser.Encode(new PipeParser().Parse(Mfn("2.5.1", "PLACEHOLDER", "ST"), Off))
                .Replace("PLACEHOLDER", "<CE.1><CE.1>a</CE.1><CE.2>b</CE.2></CE.1>");

            // Act
            var message = parser.Parse(xml, option ? On : Off);

            // Assert
            Assert.That(GetKeys(message).Single().Data.ToString(), Is.EqualTo(option ? "a&b" : "a"));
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

        private static void ParseSegment(ParserBase parser, ISegment segment, string text)
        {
            var encodingCharacters = new EncodingCharacters('|', null);
            if (parser is PipeParser pipeParser)
            {
                pipeParser.Parse(segment, text, encodingCharacters);
            }
            else
            {
                ((LegacyPipeParser)parser).Parse(segment, text, encodingCharacters);
            }
        }

        private static ISegment GetMfe(IMessage message)
        {
            return new Terser(message).GetSegment("/.MFE");
        }

        private static Varies[] GetKeys(IMessage message)
        {
            return GetMfe(message).GetField(4).Cast<Varies>().ToArray();
        }

        private static string GetMfeText(string message)
        {
            return message.Split('\r').Single(s => s.StartsWith("MFE"));
        }

        private static string Mfn(string version, string key, string type)
        {
            return Msh("MFN^M02", version) + $"MFI|STF||UPD|||NE\rMFE|MAD|1||{key}|{type}\rSTF|1\r";
        }

        private static string Msh(string messageType, string version)
        {
            return $"MSH|^~\\&|A|B|C|D|20240101||{messageType}|1|P|{version}\r";
        }

        private class CustomTypeFactory : DefaultModelClassFactory
        {
            private readonly Func<Type> getType;

            public CustomTypeFactory(Func<Type> getType)
            {
                this.getType = getType;
            }

            public override Type GetTypeClass(string theName, string theVersion)
            {
                return getType();
            }
        }

        private class NoConstructorType : AbstractPrimitive
        {
            public NoConstructorType()
                : base(null)
            {
            }
        }

        private class ThrowingConstructorType : AbstractPrimitive
        {
            public ThrowingConstructorType(IMessage message)
                : base(message)
            {
                throw new InvalidOperationException();
            }
        }

        private class ThrowingValueType : AbstractPrimitive
        {
            public ThrowingValueType(IMessage message)
                : base(message)
            {
            }

            public override string Value
            {
                get => null;
                set => throw new NotSupportedException();
            }
        }
    }
}