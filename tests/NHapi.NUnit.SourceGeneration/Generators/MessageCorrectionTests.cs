/*
  SPDX-FileCopyrightText: nHapi contributors
  SPDX-License-Identifier: MPL-2.0
*/

namespace NHapi.NUnit.SourceGeneration.Generators
{
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Text;

    using global::NUnit.Framework;

    using NHapi.SourceGeneration;
    using NHapi.SourceGeneration.Generators;

    [TestFixture]
    public class MessageCorrectionTests
    {
        private static readonly string[] RdrRdrClasses =
        {
            "RDR_RDR", "RDR_RDR_DEFINITION", "RDR_RDR_PATIENT", "RDR_RDR_ORDER", "RDR_RDR_ENCODING", "RDR_RDR_DISPENSE",
        };

        [TestCase("MSH { QRD [ { ORC ] RXD } }", TestName = "MakeAll_RdrRdrRowsOfTwoLayoutsMixed_WritesTheStandardClasses")]
        [TestCase("MSH { QRD ORC }", TestName = "MakeAll_RdrRdrRowsOfAnotherLayout_WritesTheStandardClasses")]
        public void MakeAll_RdrRdrInV251_WritesTheStandardClasses(string databaseRows)
        {
            // Arrange
            var messages = new[]
            {
                new KeyValuePair<string, string>("RDR_RDR", "[AAA]"),
                new KeyValuePair<string, string>("RDR_RDR", "4.13.17"),
            };

            // Act
            var files = MakeAll("2.5.1", messages, databaseRows);

            // Assert
            Assert.That(files.Select(file => file.Key), Is.EquivalentTo(RdrRdrClasses));
            var message = files.Single(file => file.Key == "RDR_RDR").Value;
            var order = files.Single(file => file.Key == "RDR_RDR_ORDER").Value;
            Assert.Multiple(() =>
            {
                Assert.That(message, Does.Contain("(see chapter 4.13.17)"));
                Assert.That(message, Does.Contain("typeof(DSC)"));
                Assert.That(order, Does.Contain("typeof(RDR_RDR_ENCODING), false, false"));
                Assert.That(order, Does.Contain("typeof(RDR_RDR_DISPENSE), true, true"));
            });
        }

        [Test]
        public void MakeAll_NoRdrRdrInV251_AddsTheStandardClasses()
        {
            // Act
            var files = MakeAll("2.5.1", new KeyValuePair<string, string>[0], string.Empty);

            // Assert
            Assert.That(files.Select(file => file.Key), Is.EquivalentTo(RdrRdrClasses));
        }

        [Test]
        public void MakeAll_RreO12InV251_AddsNotesAfterRxeAndKeepsRdrRdr()
        {
            // Arrange
            var messages = new[] { new KeyValuePair<string, string>("RRE_O12", "4.13.6") };

            // Act
            var files = MakeAll("2.5.1", messages, "MSH [ENCODING RXE RXR ]ENCODING");

            // Assert
            Assert.That(files.Select(file => file.Key), Is.EquivalentTo(RdrRdrClasses.Concat(new[] { "RRE_O12", "RRE_O12_ENCODING" })));
            var encoding = files.Single(file => file.Key == "RRE_O12_ENCODING").Value;
            Assert.That(encoding, Does.Match(@"typeof\(RXE\)[^;]*;\s*this\.add\(typeof\(NTE\), false, true\);\s*this\.add\(typeof\(RXR\)"));
        }

        [TestCase("2.5")]
        [TestCase("2.6")]
        public void MakeAll_OtherVersion_UsesTheDatabase(string version)
        {
            // Arrange
            var messages = new[] { new KeyValuePair<string, string>("RDR_RDR", "1.2") };

            // Act
            var files = MakeAll(version, messages, "MSH QRD");

            // Assert
            Assert.That(files.Select(file => file.Key), Is.EqualTo(new[] { "RDR_RDR" }));
            Assert.That(files[0].Value, Does.Contain("(see chapter 1.2)").And.Contain("typeof(QRD)"));
        }

        [Test]
        public void CorrectSegments_OtherMessage_ReturnsSameSegments()
        {
            // Arrange
            var definitions = CreateDefinitions("MSH QRD");

            // Act & Assert
            Assert.That(DatabaseCorrections.CorrectSegments("RER_RER", "2.5.1", definitions), Is.SameAs(definitions));
        }

        private static List<KeyValuePair<string, string>> MakeAll(
            string version,
            IEnumerable<KeyValuePair<string, string>> messages,
            string databaseRows)
        {
            var files = new List<KeyValuePair<string, string>>();
            FileAbstraction.UsingImplementation((filePath, bytes) => files.Add(
                new KeyValuePair<string, string>(Path.GetFileNameWithoutExtension(filePath), Encoding.UTF8.GetString(bytes))));

            var directory = Path.Combine(TestContext.CurrentContext.WorkDirectory, "basepath");
            MessageGenerator.MakeAll(directory, version, messages, (_, _) => CreateDefinitions(databaseRows));

            return files;
        }

        private static SegmentDef[] CreateDefinitions(string rows)
        {
            return rows.Split(' ').Where(name => name.Length > 0)
                .Select(name => "[]{}".Contains(name[0])
                    ? new SegmentDef(name.Substring(0, 1), name.Substring(1), true, false, string.Empty)
                    : new SegmentDef(name, string.Empty, true, false, name)).ToArray();
        }
    }
}