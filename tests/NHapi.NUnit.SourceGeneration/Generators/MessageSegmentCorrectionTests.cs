/*
  SPDX-FileCopyrightText: nHapi contributors
  SPDX-License-Identifier: MPL-2.0
*/

namespace NHapi.NUnit.SourceGeneration.Generators
{
    using System.Linq;

    using global::NUnit.Framework;

    using NHapi.SourceGeneration.Generators;

    [TestFixture]
    public class MessageSegmentCorrectionTests
    {
        [Test]
        public void CorrectSegments_RreO12InV251_AddsNotesAfterRxe()
        {
            // Arrange
            var definitions = CreateDefinitions("ORC", "[", "RXE", "{", "TQ1", "}", "]");

            // Act
            var result = DatabaseCorrections.CorrectSegments("RRE_O12", "2.5.1", definitions);

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(result.Select(def => def.Name), Is.EqualTo(new[] { "ORC", "[", "RXE", "NTE", "{", "TQ1", "}", "]" }));
                Assert.That(result[3].Required, Is.False);
                Assert.That(result[3].Repeating, Is.True);
            });
        }

        [TestCase("RRE_O12", "2.5.1", "RXE NTE")]
        [TestCase("RRE_O12", "2.5", "RXE RXR")]
        [TestCase("RDE_O11", "2.5.1", "RXE RXR")]
        public void CorrectSegments_NoCorrection_ReturnsSameSegments(string message, string version, string segments)
        {
            // Arrange
            var definitions = CreateDefinitions(segments.Split(' '));

            // Act & Assert
            Assert.That(DatabaseCorrections.CorrectSegments(message, version, definitions), Is.EqualTo(definitions));
        }

        private static SegmentDef[] CreateDefinitions(params string[] names)
        {
            return names.Select(name => new SegmentDef(name, string.Empty, true, false, null)).ToArray();
        }
    }
}