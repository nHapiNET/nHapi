namespace NHapi.Base.NUnit.Parser
{
    using global::NUnit.Framework;

    using NHapi.Base.NUnit.Parser.ChoiceModel;
    using NHapi.Base.Parser;

    /// <summary>
    /// Tests that <see cref="PipeParser"/> accepts any choice element as the first segment
    /// of a group, see https://github.com/nHapiNET/nHapi/issues/794.
    /// </summary>
    [TestFixture]
    public class PipeParserChoiceElementTests
    {
        private const string MessageHeader =
            "MSH|^~\\&|HIS|MedCenter|LIS|MedCenter|20060307110114||CHC^O01|MSGID20060307110114|P|2.4\r";

        private static readonly ParserOptions ThrowOnUnexpectedSegment =
            new ParserOptions { UnexpectedSegmentBehaviour = UnexpectedSegmentBehaviour.ThrowHl7Exception };

        [Test]
        public void Parse_SecondChoiceElementFirstInGroup_PopulatesChoiceElement()
        {
            // Arrange
            var message = MessageHeader
                          + "ORC|NW|1016314\r"
                          + "RXO|65862000330^MIRTAZAPINE^NDC|1\r"
                          + "NTE|1||a note\r";
            var parsed = new CHC_O01();
            var parser = new PipeParser();

            // Act
            parser.Parse(parsed, message, ThrowOnUnexpectedSegment);

            // Assert
            var detail = parsed.ORDER.ORDER_DETAIL;
            Assert.Multiple(() =>
            {
                Assert.That(detail.RXO.RequestedGiveCode.Identifier.Value, Is.EqualTo("65862000330"));
                Assert.That(detail.OBR.SetIDOBR.Value, Is.Null);
                Assert.That(detail.NTE.GetComment()[0].Value, Is.EqualTo("a note"));
            });
        }

        [Test]
        public void Parse_FirstChoiceElementFirstInGroup_PopulatesChoiceElement()
        {
            // Arrange
            var message = MessageHeader
                          + "ORC|NW|1016314\r"
                          + "OBR|1|1016314||003038^Urinalysis^L\r";
            var parsed = new CHC_O01();
            var parser = new PipeParser();

            // Act
            parser.Parse(parsed, message, ThrowOnUnexpectedSegment);

            // Assert
            var detail = parsed.ORDER.ORDER_DETAIL;
            Assert.Multiple(() =>
            {
                Assert.That(detail.OBR.SetIDOBR.Value, Is.EqualTo("1"));
                Assert.That(detail.RXO.RequestedGiveCode.Identifier.Value, Is.Null);
            });
        }

        [Test]
        public void Parse_NonChoiceRequiredElementSkipped_ThrowsHl7Exception()
        {
            // Arrange
            var message = MessageHeader
                          + "ORC|NW|1016314\r"
                          + "RXO|65862000330^MIRTAZAPINE^NDC|1\r";
            var parsed = new NCH_O01();
            var parser = new PipeParser();

            // Act / Assert
            Assert.That(
                () => parser.Parse(parsed, message, ThrowOnUnexpectedSegment),
                Throws.TypeOf<HL7Exception>());
        }
    }
}