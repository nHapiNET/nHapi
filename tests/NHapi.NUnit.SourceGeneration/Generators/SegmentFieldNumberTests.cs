/*
  SPDX-FileCopyrightText: nHapi contributors
  SPDX-License-Identifier: MPL-2.0
*/

namespace NHapi.NUnit.SourceGeneration.Generators
{
    using System.IO;
    using System.Linq;

    using global::NUnit.Framework;

    using NHapi.SourceGeneration.Generators;

    [TestFixture]
    public class SegmentFieldNumberTests
    {
        [Test]
        public void CheckFieldNumbers_NumbersInSequence_DoesNotThrow()
        {
            // Arrange
            var fields = CreateFields(1, 2, 3);

            // Act & Assert
            Assert.That(() => SegmentGenerator.CheckFieldNumbers("ABC", "2.5", fields), Throws.Nothing);
        }

        [TestCase(new[] { 2, 3 }, "field 1 is missing")]
        [TestCase(new[] { 1, 2, 4 }, "field 3 is missing")]
        [TestCase(new[] { 1, 2, 2, 3 }, "field 2 is repeated")]
        public void CheckFieldNumbers_GapOrRepeat_ThrowsInvalidDataException(int[] numbers, string expectedProblem)
        {
            // Arrange
            var fields = CreateFields(numbers);

            // Act & Assert
            Assert.That(
                () => SegmentGenerator.CheckFieldNumbers("ABC", "2.5", fields),
                Throws.TypeOf<InvalidDataException>()
                    .With.Message.Contains("ABC").And.Message.Contains("2.5").And.Message.Contains(expectedProblem));
        }

        [Test]
        public void CorrectFields_Rf1InV281_AddsField18()
        {
            // Arrange
            var numbers = Enumerable.Range(1, 25).ToArray();
            var fields = CreateFields(numbers.Where(number => number != 18).ToArray());

            // Act
            var result = DatabaseCorrections.CorrectFields("RF1", "2.8.1", fields);

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(result.Select(field => field.Field), Is.EqualTo(numbers));
                Assert.That(result[17].Type, Is.EqualTo("MO"));
            });
        }

        [TestCase("RF1", "2.8")]
        [TestCase("PID", "2.8.1")]
        public void CorrectFields_NoCorrection_ReturnsSameFields(string segment, string version)
        {
            // Arrange
            var fields = CreateFields(1, 2, 3);

            // Act & Assert
            Assert.That(DatabaseCorrections.CorrectFields(segment, version, fields), Is.EqualTo(fields));
        }

        [TestCase("2.5.1", "OBSERVATION_REQUEST_SPECIMEN")]
        [TestCase("2.6", "SPECIMEN")]
        public void CorrectGroupName_NestedSpecimenInOrlO34_IsRenamedOnlyInV251(string version, string expected)
        {
            // Act
            var result = DatabaseCorrections.CorrectGroupName("ORL_O34", version, "OBSERVATION_REQUEST", "SPECIMEN");

            // Assert
            Assert.That(result, Is.EqualTo(expected));
        }

        private static SegmentElement[] CreateFields(params int[] numbers)
        {
            return numbers.Select(number => new SegmentElement { Field = number }).ToArray();
        }
    }
}