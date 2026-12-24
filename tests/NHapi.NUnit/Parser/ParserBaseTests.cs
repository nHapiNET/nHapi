namespace NHapi.NUnit.Parser
{
    using System;
    using System.Collections.Generic;

    using global::NUnit.Framework;

    using NHapi.Base;
    using NHapi.Base.Model;
    using NHapi.Base.Parser;
    using NHapi.Base.Util;
    using NHapi.Base.Validation;
    using NHapi.Base.Validation.Implementation;
    using NHapi.Model.V26.Message;

    [TestFixture]
    public class ParserBaseTests
    {
        private const string Er7Message = "MSH|^~\\&|||||||ADT^A01|1|D|2.6\r";

        [TestCase("2.1", typeof(Model.V21.Segment.MSH))]
        [TestCase("2.2", typeof(Model.V22.Segment.MSH))]
        [TestCase("2.3", typeof(Model.V23.Segment.MSH))]
        [TestCase("2.3.1", typeof(Model.V231.Segment.MSH))]
        [TestCase("2.4", typeof(Model.V24.Segment.MSH))]
        [TestCase("2.5", typeof(Model.V25.Segment.MSH))]
        [TestCase("2.5.1", typeof(Model.V251.Segment.MSH))]
        [TestCase("2.6", typeof(Model.V26.Segment.MSH))]
        [TestCase("2.7", typeof(Model.V27.Segment.MSH))]
        [TestCase("2.7.1", typeof(Model.V271.Segment.MSH))]
        [TestCase("2.8", typeof(Model.V28.Segment.MSH))]
        [TestCase("2.8.1", typeof(Model.V281.Segment.MSH))]
        public void MakeControlMSH_ValidVersion_ReturnsExpectedMsh(string version, Type expectedType)
        {
            // Arrange
            var factory = new DefaultModelClassFactory();

            // Act
            var msh = ParserBase.MakeControlMSH(version, factory);

            // Assert
            Assert.That(msh, Is.InstanceOf(expectedType));
        }

        [Test]
        public void MakeControlMSH_UnknownVersion_ThrowsHL7Exception()
        {
            // Arrange
            var version = "1";
            var factory = new DefaultModelClassFactory();

            // Act / Assert
            Assert.That(() => ParserBase.MakeControlMSH(version, factory), Throws.TypeOf<HL7Exception>());
        }

        [TestCase("MSH|^~\\&|||||||ADT^A04|1|D|2.4\r", "ADT_A01")] // mapped to ADT_A01
        [TestCase("MSH|^~\\&|||||||ACK|1|D|2.4\r", "ACK")] // shouldn't be a map entry, so should return an ACK
        [TestCase("MSH|^~\\&|||||||ADT^A01|1|D|2.1\r", "ADT_A01")] // no maps so should map to self
        public void EventMapMappsCorrectly(string input, string expectedName)
        {
            // Arrange
            var sut = new PipeParser();

            // Act
            var message = sut.Parse(input);

            // Assert
            Assert.That(message.GetStructureName(), Is.EqualTo(expectedName));
        }

        [TestCase("2.1", typeof(GenericMessage.V21))]
        [TestCase("2.2", typeof(GenericMessage.V22))]
        [TestCase("2.3", typeof(GenericMessage.V23))]
        [TestCase("2.3.1", typeof(GenericMessage.V231))]
        [TestCase("2.4", typeof(GenericMessage.V24))]
        [TestCase("2.5", typeof(GenericMessage.V25))]
        [TestCase("2.5.1", typeof(GenericMessage.V251))]
        [TestCase("2.6", typeof(GenericMessage.V26))]
        [TestCase("2.7", typeof(GenericMessage.V27))]
        [TestCase("2.7.1", typeof(GenericMessage.V271))]
        [TestCase("2.8", typeof(GenericMessage.V28))]
        [TestCase("2.8.1", typeof(GenericMessage.V281))]
        public void Parse_UnknownMessageType_ReturnsGenericMessage(string version, Type expectedType)
        {
            // Arrange
            // a valid ORU_R01 message in which MSH-9 has been changed
            var input = $"MSH|^~\\&|LABGL1||DMCRES||19951002185200||ZZZ^ZZZ|LABGL1199510021852632|P|{version}\r"
                        + "PID|||T12345||TEST^PATIENT^P||19601002|M||||||||||123456\r"
                        + "PV1|||NER|||||||GSU||||||||E||||||||||||||||||||||||||19951002174900|19951006\r"
                        + "OBR|1||09527539437000040|7000040^ETHANOL^^^ETOH|||19951002180500|||||||19951002182500||||1793561||0952753943||19951002185200||100|F||^^^^^RT\r"
                        + "OBX||NM|7000040^ETHANOL^^^ETOH|0001|224|mg/dL|||||F|||19951002185200||182\r"
                        + "NTE|||          Reference Ranges\r" + "NTE|||          ****************\r"
                        + "NTE|||           Normal:              Negative\r"
                        + "NTE|||           Toxic Concentration: >80 mg/dL\r";

            var expectedMsh5 = "DMCRES";
            var expectedObx2 = "NM";

            var sut = new PipeParser();

            // Act
            var message = sut.Parse(input);
            sut.Encode(message);

            var terser = new Terser(message);

            Assert.Multiple(() =>
            {
                // Assert
                Assert.That(message.GetType(), Is.EqualTo(expectedType));
                Assert.That(terser.Get("/MSH-5"), Is.EqualTo(expectedMsh5));
                Assert.That(terser.Get("/OBX-2"), Is.EqualTo(expectedObx2));
            });
        }

        #region SupportsEncoding
        [TestCase("Xml", true)]
        [TestCase("VB", false)]
        [TestCase(null, false)]
        public void SupportsEncoding_LegacyXmlParser_AcceptsOnlyXmlInAnyCase(string encoding, bool expected)
        {
            // Arrange (this parser needs its own cases because its Encode doesn't check the name)
#pragma warning disable CS0618
            var sut = new LegacyDefaultXMLParser();
#pragma warning restore CS0618

            // Act & Assert
            Assert.That(sut.SupportsEncoding(encoding), Is.EqualTo(expected));
        }
        #endregion

        #region Encode
        [TestCaseSource(nameof(SupportedEncodings))]
        public void Encode_DefaultEncodingInAnyCase_RunsOnlyTheRulesForThatEncoding(ParserBase sut, string encoding)
        {
            // Arrange
            var message = new PipeParser().Parse(Er7Message);
            var expected = sut.Encode(message);
            var expectedRules = sut.DefaultEncoding == "XML" ? "XML" : "ER7";
            var validation = new RecordingValidation();
            sut.ValidationContext = validation;

            // Act
            var actual = sut.Encode(message, encoding);

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(actual, Is.EqualTo(expected));
                Assert.That(validation.RequestedEncodings, Is.Not.Empty.And.All.EqualTo(expectedRules));
            });
        }

        [TestCaseSource(nameof(UnsupportedEncodings))]
        public void Encode_UnsupportedEncoding_ThrowsEncodingNotSupportedException(ParserBase sut, string encoding)
        {
            // Arrange
            var message = new PipeParser().Parse(Er7Message);

            // Act & Assert
            Assert.That(() => sut.Encode(message, encoding), Throws.TypeOf<EncodingNotSupportedException>());
        }

        [Test]
        public void Encode_LegacyXmlParserWithAnotherName_StillReturnsXml()
        {
            // Arrange
            var message = new PipeParser().Parse(Er7Message);
#pragma warning disable CS0618
            var sut = new LegacyDefaultXMLParser();
#pragma warning restore CS0618
            var expected = sut.Encode(message);

            // Act
            var actual = sut.Encode(message, "VB");

            // Assert
            Assert.That(actual, Is.EqualTo(expected));
        }
        #endregion

        #region Custom Parsers
        [Test]
        public void ParseAndEncode_CustomParserNamesItsEncodingInLowerCase_RunsOnlyTheXmlRules()
        {
            // Arrange
            var message = new PipeParser().Parse(Er7Message);
            var xml = new DefaultXMLParser().Encode(message);
            var parseValidation = new RecordingValidation();
            var encodeValidation = new RecordingValidation();
            var parser = new LowerCaseXmlParser { ValidationContext = parseValidation };
            var encoder = new LowerCaseXmlParser { ValidationContext = encodeValidation };

            // Act
            parser.Parse(xml);
            encoder.Encode(message);

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(parseValidation.RequestedEncodings, Is.EqualTo(new[] { "XML" }));
                Assert.That(encodeValidation.RequestedEncodings, Is.EqualTo(new[] { "XML" }));
            });
        }
        #endregion

        #region Unknown Test Value
        /*
           These tests were copied from ParserTest.java in the hapi project
           It is unclear what the tests are actually proving.
         */

        [Test]
        public void Parse_WithTruncationCharacter()
        {
            // Arrange
            var input = "MSH|^~\\&#|Send App|Send Fac|Rec App|Rec Fac|20070504141816||ORM^O01||P|2.7\r"
                        + "PID|||12345678||Lastname^^INI^^PREFIX||19340207|F|||Street 15^^S GRAVENHAGE^^2551HL^NEDERLAND|||||||||||||||NL\r"
                        + "ORC|NW|8100088345^ORDERNR||LN1||C|^^^20070504080000||20070504141816|||0^Doctor\r"
                        + "OBR|1|8100088345^ORDERNR||ADR^Something||||||||||||0^Doctor\r"
                        + "OBX|1|ST|ADR^Something||item1^item2^item3^^item5||||||F\r";

            var sut = new PipeParser();

            // Act
            var message = sut.Parse(input);
            var encoded = sut.Encode(message);

            // Assert
            Assert.That(encoded, Is.EqualTo(input));
        }

        [Test]
        public void Test1714219()
        {
            // Arrange
            var input = "MSH|^~\\&|Send App|Send Fac|Rec App|Rec Fac|20070504141816||ORM^O01||P|2.2\r"
                        + "PID|||12345678||Lastname^^INI^^PREFIX||19340207|F|||Street 15^^S GRAVENHAGE^^2551HL^NEDERLAND|||||||||||||||NL\r"
                        + "ORC|NW|8100088345^ORDERNR||LN1||C|^^^20070504080000||20070504141816|||0^Doctor\r"
                        + "OBR|1|8100088345^ORDERNR||ADR^Something||||||||||||0^Doctor\r"
                        + "OBX|1|ST|ADR^Something||item1^item2^item3^^item5||||||F\r";

            var sut = new PipeParser();

            // Act
            var message = sut.Parse(input);
            var encoded = sut.Encode(message);

            // Assert
            Assert.That(encoded, Is.EqualTo(input));
        }

        [Test]
        public void Test17142192()
        {
            // Arrange
            var input = "MSH|^~\\&|Send App|Send Fac|Rec App|Rec Fac|20070504141816||ORM^O01||P|2.3\r"
                        + "PID|||12345678||Lastname^^INI^^PREFIX||19340207|F|||Street 15^^S GRAVENHAGE^^2551HL^NEDERLAND|||||||||||||||NL\r"
                        + "ORC|NW|8100088345^ORDERNR||LN1||C|^^^20070504080000||20070504141816|||0^Doctor\r"
                        + "OBR|1|8100088345^ORDERNR||ADR^Something||||||||||||0^Doctor\r"
                        + "OBX|1|RP|ADR^Something||http://TRACEMASTERVUE/TMVWebAPIClient/ShowTIFFImage.aspx?ECGID=0595f00-317e-11e2-4823-00201fe00029||||||F\r";

            var sut = new PipeParser();

            // Act
            var message = sut.Parse(input);
            var encoded = sut.Encode(message);

            // Assert
            Assert.That(encoded, Is.EqualTo(input));
        }

        [Test]
        public void TestParserDoesntFailWithoutValidationExceptionHandlerFactory()
        {
            var adt = new ADT_A01();

            SetMessageHeader(adt, "ADT", "A01", "T");

            var sut = new PipeParser();
            var xmlParser = new DefaultXMLParser();

            var msg = sut.Encode(adt);
            adt = (ADT_A01)sut.Parse(msg);

            msg = xmlParser.Encode(adt);
            xmlParser.Parse(msg);
        }

        #endregion

#pragma warning disable CS0618
        private static IEnumerable<TestCaseData> SupportedEncodings()
        {
            yield return new TestCaseData(new PipeParser(), "VB");
            yield return new TestCaseData(new PipeParser(), "vb");
            yield return new TestCaseData(new PipeParser(), "Vb");
            yield return new TestCaseData(new LegacyPipeParser(), "vb");
            yield return new TestCaseData(new DefaultXMLParser(), "xml");
            yield return new TestCaseData(new DefaultXMLParser(), "Xml");
            yield return new TestCaseData(new LegacyDefaultXMLParser(), "xml");
        }

        // XMLParserTests covers the names that XMLParser doesn't support.
        private static IEnumerable<TestCaseData> UnsupportedEncodings()
        {
            yield return new TestCaseData(new PipeParser(), "XML");
            yield return new TestCaseData(new PipeParser(), "ER7");
            yield return new TestCaseData(new PipeParser(), null);
            yield return new TestCaseData(new LegacyPipeParser(), "XML");
            yield return new TestCaseData(new LegacyPipeParser(), null);
        }
#pragma warning restore CS0618

        private static void SetMessageHeader(IMessage msg, string messageCode, string messageTriggerEvent, string processingId)
        {
            var msh = (ISegment)msg.GetStructure("MSH");

            var version27 = new Version("2.7");
            var messageVersion = new Version(msg.Version);

            Terser.Set(msh, 1, 0, 1, 1, "|");
            Terser.Set(msh, 2, 0, 1, 1, version27 > messageVersion ? "^~\\&" : "^~\\&#");
            Terser.Set(msh, 7, 0, 1, 1, DateTime.Now.ToString("yyyyMMddHHmmssK"));
            Terser.Set(msh, 9, 0, 1, 1, messageCode);
            Terser.Set(msh, 9, 0, 2, 1, messageTriggerEvent);
            Terser.Set(msh, 10, 0, 1, 1, Guid.NewGuid().ToString());
            Terser.Set(msh, 11, 0, 1, 1, processingId);
            Terser.Set(msh, 12, 0, 1, 1, msg.Version);
        }

#pragma warning disable SA1201
        private sealed class RecordingValidation : ValidationContextImpl
        {
            public List<string> RequestedEncodings { get; } = new List<string>();

            public override IEncodingRule[] GetEncodingRules(string theVersion, string theEncoding)
            {
                RequestedEncodings.Add(theEncoding);
                return base.GetEncodingRules(theVersion, theEncoding);
            }
        }

        private sealed class LowerCaseXmlParser : DefaultXMLParser
        {
            public override string DefaultEncoding => "xml";
        }
#pragma warning restore SA1201
    }
}