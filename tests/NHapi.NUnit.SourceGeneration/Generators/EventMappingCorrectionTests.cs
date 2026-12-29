/*
  SPDX-FileCopyrightText: nHapi contributors
  SPDX-License-Identifier: MPL-2.0
*/

namespace NHapi.NUnit.SourceGeneration.Generators
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;

    using global::NUnit.Framework;

    using NHapi.SourceGeneration.Generators;

    [TestFixture]
    public class EventMappingCorrectionTests
    {
        [Test]
        public void CorrectEventMappings_EventsMissing_AddsThemAfterTheOthers()
        {
            // Arrange
            var mappings = new[]
            {
                new KeyValuePair<string, string>("ORU_R01", "ORU_R01"),
            };

            // Act
            var result = DatabaseCorrections.CorrectEventMappings("2.3", mappings);

            // Assert
            Assert.That(
                result.Select(mapping => $"{mapping.Key} {mapping.Value}"),
                Is.EqualTo(new[]
                {
                    "ORU_R01 ORU_R01", "MFK_M06 MFK_M01", "MFK_M08 MFK_M01", "MFK_M09 MFK_M01", "MFK_M10 MFK_M01",
                    "MFK_M11 MFK_M01", "ORR_O02 ORR_O02", "ORU_W01 ORU_R01", "RRE_O02 RRE_O01",
                }));
        }

        [Test]
        public void CorrectEventMappings_EventRepeated_ReturnsItOnceInPlace()
        {
            // Arrange
            var mappings = new[]
            {
                new KeyValuePair<string, string>("ORR_O02", "ORR_O02"),
                new KeyValuePair<string, string>("ORR_O02", "ORN_O02"),
                new KeyValuePair<string, string>("RRD_O02", "RRD_O02"),
            };

            // Act
            var result = DatabaseCorrections.CorrectEventMappings("2.3", mappings);

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(result.Take(2), Is.EqualTo(new[] { mappings[0], mappings[2] }));
                Assert.That(result.Count(mapping => mapping.Key == "ORR_O02"), Is.EqualTo(1));
            });
        }

        [Test]
        public void CorrectEventMappings_StructureIsNul_ReplacesItInPlace()
        {
            // Arrange
            var mappings = new[]
            {
                new KeyValuePair<string, string>("QRY_Q01", "NUL"),
                new KeyValuePair<string, string>("NUL_RAR", "NUL"),
            };

            // Act
            var result = DatabaseCorrections.CorrectEventMappings("2.5.1", mappings);

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(result[0], Is.EqualTo(new KeyValuePair<string, string>("QRY_Q01", "QRY_Q01")));
                Assert.That(result[1], Is.EqualTo(mappings[1]));
                Assert.That(result.Count(mapping => mapping.Key == "QRY_Q01"), Is.EqualTo(1));
            });
        }

        [Test]
        public void CorrectEventMappings_NoCorrection_ReturnsSameMappings()
        {
            // Arrange
            var mappings = new[] { new KeyValuePair<string, string>("ADT_A04", "ADT_A01") };

            // Act & Assert
            Assert.That(DatabaseCorrections.CorrectEventMappings("2.2", mappings), Is.EqualTo(mappings));
        }

        [Test]
        public void Read_ValidTable_ReturnsEventsByVersion()
        {
            // Arrange
            const string table = "# comment\r\n\r\n2.3 | MFK | M06 M08 | MFK_M01 | 8.3.1\r\n2.4 | MFK | M06 | MFK_M01 | 8.4";

            // Act
            var result = EventMappingCorrections.Read(new StringReader(table));

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(result["2.3"].Select(mapping => mapping.Key), Is.EqualTo(new[] { "MFK_M06", "MFK_M08" }));
                Assert.That(result["2.4"].Single().Value, Is.EqualTo("MFK_M01"));
                Assert.That(result["2.5"], Is.Empty);
            });
        }

        [TestCase("2.3 | MFK | M06 | MFK_M01", TestName = "Read_NoSection_Throws")]
        [TestCase("2.3 | MFK | M06 | MFK_M01 | ", TestName = "Read_EmptySection_Throws")]
        [TestCase("3 | MFK | M06 | MFK_M01 | 8.3.1", TestName = "Read_BadVersion_Throws")]
        [TestCase("2.9.9 | MFK | M06 | MFK_M01 | 8.3.1", TestName = "Read_UnknownVersion_Throws")]
        [TestCase("2.3 | MF | M06 | MFK_M01 | 8.3.1", TestName = "Read_BadMessageType_Throws")]
        [TestCase("2.3 | MFK | M06  M08 | MFK_M01 | 8.3.1", TestName = "Read_BadEvent_Throws")]
        [TestCase("2.3 | MFK | M06 | NUL | 8.3.1", TestName = "Read_BadStructure_Throws")]
        [TestCase("2.3 | MFK | m06 | MFK_M01 | 8.3.1", TestName = "Read_LowerCaseEvent_Throws")]
        [TestCase("2.3 | MFK | M06 M06 | MFK_M01 | 8.3.1", TestName = "Read_EventRepeatedInLine_Throws")]
        [TestCase("2.3 | MFK | M05 | MFK_M01 | 8.3.1\n2.3 | MFK | M05 | MFK_M05 | 8.3.1", TestName = "Read_EventRepeatedInTable_Throws")]
        public void Read_BadLine_Throws(string table)
        {
            // Act & Assert
            Assert.That(
                () => EventMappingCorrections.Read(new StringReader(table)),
                Throws.TypeOf<FormatException>().With.Message.Contains("Line "));
        }
    }
}