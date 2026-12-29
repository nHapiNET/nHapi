/*
  SPDX-FileCopyrightText: nHapi contributors
  SPDX-License-Identifier: MPL-2.0
*/

namespace NHapi.NUnit
{
    using global::NUnit.Framework;

    using NHapi.Base.Parser;
    using NHapi.Model.V251.Message;

    /// <summary>
    /// Tests the pharmacy dispense information message of v2.5.1 (see 4.13.17).
    /// </summary>
    [TestFixture]
    public class RdrRdrV251Tests
    {
        private const string Body =
            "MSA|AA|1\r"
            + "QRD|20260101|R|I|1\rQRF|PHM\rPID|1||A\rNTE|1||patient\r"
            + "ORC|RE|1\rRXE||A\rRXR|PO\rRXC|B|C\rRXD|1|D\rRXR|IV\rRXC|A|E\rRXD|2|F\rRXR|IM\r"
            + "ORC|RE|2\rRXD|3|G\rRXR|PO\r"
            + "DSC|next\r";

        [TestCase("RDR^RDR^RDR_RDR")]
        [TestCase("RDR^RDR")]
        public void Parse_AllGroups_ReturnsRdrRdr(string messageType)
        {
            // Arrange
            var input = CreateMessage(messageType);
            var parser = new PipeParser();

            // Act
            var message = parser.Parse(input) as RDR_RDR;

            // Assert
            Assert.That(message, Is.Not.Null);
            var definition = message.GetDEFINITION();
            var order = definition.GetORDER();
            Assert.Multiple(() =>
            {
                Assert.That(definition.PATIENT.GetNTE().GetComment(0).Value, Is.EqualTo("patient"));
                Assert.That(definition.ORDERRepetitionsUsed, Is.EqualTo(2));
                Assert.That(order.ENCODING.GetRXR().Route.Identifier.Value, Is.EqualTo("PO"));
                Assert.That(order.DISPENSERepetitionsUsed, Is.EqualTo(2));
                Assert.That(order.GetDISPENSE(0).GetRXR().Route.Identifier.Value, Is.EqualTo("IV"));
                Assert.That(order.GetDISPENSE(1).GetRXR().Route.Identifier.Value, Is.EqualTo("IM"));
                Assert.That(definition.GetORDER(1).GetDISPENSE().RXD.DispenseGiveCode.Identifier.Value, Is.EqualTo("G"));
                Assert.That(message.DSC.ContinuationPointer.Value, Is.EqualTo("next"));
                Assert.That(parser.Encode(message), Is.EqualTo(input));
            });
        }

        [TestCase("RDR^RDR^RDR_RDR")]
        [TestCase("RDR^RDR")]
        public void Parse_NonGreedyMode_ReturnsRdrRdr(string messageType)
        {
            // Arrange
            var input = CreateMessage(messageType, "MSA|AA|1\rQRD|1\rPID|1\rORC|RE|1\rRXE||A\rRXR|PO\rRXC|B|C\rRXD|1|D\rRXR|IV\r");
            var parser = new PipeParser();

            // Act
            var message = parser.Parse(input, new ParserOptions { NonGreedyMode = true }) as RDR_RDR;

            // Assert
            Assert.That(message, Is.Not.Null);
            var order = message.GetDEFINITION().GetORDER();
            Assert.Multiple(() =>
            {
                Assert.That(order.ENCODING.GetRXR().Route.Identifier.Value, Is.EqualTo("PO"));
                Assert.That(order.GetDISPENSE().GetRXR().Route.Identifier.Value, Is.EqualTo("IV"));
                Assert.That(parser.Encode(message), Is.EqualTo(input));
            });
        }

        [Test]
        public void Parse_TimingSegments_KeepTheirPlace()
        {
            // Arrange
            var input = CreateMessage(
                "RDR^RDR^RDR_RDR",
                "MSA|AA|1\rQRD|1\rORC|RE|1\rTQ1|1\rTQ2|1\rRXE||A\rTQ1|2\rRXR|PO\rRXD|1|D\rRXR|IV\r");
            var parser = new PipeParser();

            // Act
            var message = (RDR_RDR)parser.Parse(input);

            // Assert
            var order = message.GetDEFINITION().GetORDER();
            Assert.Multiple(() =>
            {
                Assert.That(order.Names, Does.Contain("TQ1").And.Contain("TQ2"));
                Assert.That(order.ENCODING.Names, Does.Contain("TQ1"));
                Assert.That(order.GetDISPENSE().GetRXR().Route.Identifier.Value, Is.EqualTo("IV"));
                Assert.That(parser.Encode(message), Is.EqualTo(input));
            });
        }

        [Test]
        public void XmlParser_AllGroups_AreKept()
        {
            // Arrange
            var input = CreateMessage("RDR^RDR^RDR_RDR");
            var pipeParser = new PipeParser();
            var xmlParser = new DefaultXMLParser();

            // Act
            var result = xmlParser.Parse(xmlParser.Encode(pipeParser.Parse(input)));

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(result, Is.InstanceOf<RDR_RDR>());
                Assert.That(pipeParser.Encode(result), Is.EqualTo(input));
            });
        }

        private static string CreateMessage(string messageType, string body = Body)
        {
            return $"MSH|^~\\&|||||||{messageType}|1|P|2.5.1\r{body}";
        }
    }
}