/*
  SPDX-FileCopyrightText: nHapi contributors
  SPDX-License-Identifier: MPL-2.0
*/

namespace NHapi.NUnit
{
    using System.Linq;

    using global::NUnit.Framework;

    using NHapi.Base.Parser;
    using NHapi.Base.Util;
    using NHapi.Model.V251.Message;
    using NHapi.Model.V251.Segment;

    /// <summary>
    /// Tests that RRE_O12 in v2.5.1 has the notes after RXE (see 4.13.6).
    /// </summary>
    [TestFixture]
    public class RreO12V251Tests
    {
        private const string Header = "MSH|^~\\&|||||||RRE^O12^RRE_O12|1|P|2.5.1\rMSA|AA|1\rNTE|1||header\r";
        private const string Patient = "PID|1\rNTE|1||patient\r";
        private const string Order = "ORC|OK|1\rRXE||A\rNTE|1||first\rNTE|2||second\rTQ1|1\rRXR|PO\rRXC|B|C\r";
        private const string Message = Header + Patient + Order;

        [Test]
        public void Constructor_EncodingGroup_HasStandardOrder()
        {
            // Act
            var names = new RRE_O12().RESPONSE.GetORDER().ENCODING.Names;

            // Assert
            Assert.That(names, Is.EqualTo(new[] { "RXE", "NTE", "TIMING_ENCODED", "RXR", "RXC" }));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void Parse_NotesAfterRxe_AreInEncodingGroup(bool nonGreedyMode)
        {
            // Arrange
            var parser = new PipeParser();

            // Act
            var message = (RRE_O12)parser.Parse(Message, new ParserOptions { NonGreedyMode = nonGreedyMode });

            // Assert
            var encoding = message.RESPONSE.GetORDER().ENCODING;
            Assert.Multiple(() =>
            {
                Assert.That(encoding.NTEs.Select(nte => nte.GetComment(0).Value), Is.EqualTo(new[] { "first", "second" }));
                Assert.That(message.GetNTE().GetComment(0).Value, Is.EqualTo("header"));
                Assert.That(message.RESPONSE.PATIENT.GetNTE().GetComment(0).Value, Is.EqualTo("patient"));
                Assert.That(new Terser(message).Get("/RESPONSE/ORDER/ENCODING/NTE(1)-3"), Is.EqualTo("second"));
                Assert.That(parser.Encode(message), Is.EqualTo(Message));
            });
        }

        [Test]
        public void XmlParser_NotesAfterRxe_AreKept()
        {
            // Arrange
            var pipeParser = new PipeParser();
            var xmlParser = new DefaultXMLParser();

            // Act
            var result = xmlParser.Parse(xmlParser.Encode(pipeParser.Parse(Message)));

            // Assert
            Assert.That(pipeParser.Encode(result), Is.EqualTo(Message));
        }

        [TestCase("ORC|OK|1\rRXE||A\rTQ1|1\rRXR|PO\rNTE|1||note\r")]
        [TestCase("ORC|OK|1\rRXE||A\rTQ1|1\rRXR|PO\rRXC|B|C\rNTE|1||note\r")]
        public void Parse_NotesAfterRxrOrRxc_AreUnexpectedSegments(string order)
        {
            // Arrange
            var input = Header + Patient + order;

            foreach (var parser in new ParserBase[] { new PipeParser(), new LegacyPipeParser() })
            {
                // Act
                var message = (RRE_O12)parser.Parse(input);

                // Assert
                var encoding = message.RESPONSE.GetORDER().ENCODING;
                Assert.Multiple(() =>
                {
                    Assert.That(((NTE)encoding.GetStructure("NTE2")).GetComment(0).Value, Is.EqualTo("note"));
                    Assert.That(encoding.GetNTE().GetComment(0).Value, Is.Null);
                    Assert.That(parser.Encode(message), Is.EqualTo(input));
                });
            }
        }

        [TestCase("ORC|OK|1\rNTE|1||note\rRXE||A\rRXR|PO\r")]
        [TestCase("ORC|OK|1\rTQ1|1\rNTE|1||note\rRXE||A\rRXR|PO\r")]
        public void Parse_NotesBeforeRxe_LeaveRxeInOrderGroup(string orderSegments)
        {
            // Arrange
            var input = Header + Patient + orderSegments;
            var parser = new PipeParser();

            // Act
            var message = (RRE_O12)parser.Parse(input);

            // Assert
            var order = message.RESPONSE.GetORDER();
            Assert.Multiple(() =>
            {
                Assert.That(((NTE)order.GetStructure("NTE")).GetComment(0).Value, Is.EqualTo("note"));
                Assert.That(((RXE)order.GetStructure("RXE")).GiveCode.Identifier.Value, Is.EqualTo("A"));
                Assert.That(order.ENCODING.RXE.GiveCode.Identifier.Value, Is.Null);
                Assert.That(parser.Encode(message), Is.EqualTo(input));
            });
        }

        [Test]
        public void LegacyPipeParser_NotesAfterRxe_AreInEncodingGroup()
        {
            // Arrange
            var parser = new LegacyPipeParser();

            // Act
            var message = (RRE_O12)parser.Parse(Message);

            // Assert
            var encoding = message.RESPONSE.GetORDER().ENCODING;
            Assert.Multiple(() =>
            {
                Assert.That(encoding.NTEs.Select(nte => nte.GetComment(0).Value), Is.EqualTo(new[] { "first", "second" }));
                Assert.That(encoding.TIMING_ENCODEDRepetitionsUsed, Is.EqualTo(1));
                Assert.That(encoding.GetTIMING_ENCODED().TQ1.SetIDTQ1.Value, Is.EqualTo("1"));
                Assert.That(parser.Encode(message), Is.EqualTo(Message));
            });
        }

        [Test]
        public void XmlParsers_NotesAfterRxc_MoveToAfterRxe()
        {
            // Arrange
            const string start = Header + Patient + "ORC|OK|1\rRXE||A\r";
            const string end = "TQ1|1\rRXR|PO\rRXC|B|C\r";
            const string notes = "NTE|1||note\r";
            var pipeParser = new PipeParser();

            Assert.Multiple(() =>
            {
                foreach (var xmlParser in new ParserBase[] { new DefaultXMLParser(), new LegacyDefaultXMLParser() })
                {
                    // Act
                    var result = xmlParser.Parse(xmlParser.Encode(pipeParser.Parse(start + end + notes), "XML"));

                    // Assert
                    Assert.That(pipeParser.Encode(result), Is.EqualTo(start + notes + end), xmlParser.GetType().Name);
                }
            });
        }

        [TestCase("")]
        [TestCase("NTE|1||note\r")]
        public void Parse_RefillAuthorisationAcknowledgment_UsesTheSameClass(string notes)
        {
            // Arrange
            var input = $"{Header.Replace("O12^", "O26^")}{Patient}ORC|OK|1\rRXE||A\r{notes}TQ1|1\rRXR|PO\r";
            var parser = new PipeParser();

            // Act
            var message = (RRE_O12)parser.Parse(input);

            // Assert
            var encoding = message.RESPONSE.GetORDER().ENCODING;
            Assert.Multiple(() =>
            {
                Assert.That(encoding.NTERepetitionsUsed, Is.EqualTo(notes.Length == 0 ? 0 : 1));
                Assert.That(encoding.GetTIMING_ENCODED().TQ1.SetIDTQ1.Value, Is.EqualTo("1"));
                Assert.That(encoding.GetRXR().Route.Identifier.Value, Is.EqualTo("PO"));
                Assert.That(parser.Encode(message), Is.EqualTo(input));
            });
        }

        [Test]
        public void Encode_NotesAddedToEncodingGroup_AreWrittenAfterRxe()
        {
            // Arrange
            var message = new RRE_O12();
            message.MSH.FieldSeparator.Value = "|";
            message.MSH.EncodingCharacters.Value = "^~\\&";
            var encoding = message.RESPONSE.GetORDER().ENCODING;
            encoding.GetRXR().Route.Identifier.Value = "PO";
            encoding.RXE.GiveCode.Identifier.Value = "A";
            encoding.AddNTE().GetComment(0).Value = "note";

            // Act
            var result = new PipeParser().Encode(message);

            // Assert
            Assert.That(result, Does.EndWith("RXE||A\rNTE|||note\rRXR|PO\r"));
        }
    }
}