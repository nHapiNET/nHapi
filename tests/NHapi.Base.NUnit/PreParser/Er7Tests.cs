namespace NHapi.Base.NUnit.PreParser
{
    using System;
    using System.Collections.Generic;
    using System.Linq;

    using global::NUnit.Framework;

    using NHapi.Base.PreParser;

    [TestFixture]
    public class Er7Tests
    {
        private const string MESSAGE = "MSH|^~\\&|x|x|x|x|199904140038||ADT^A01||P|2.2\r" +
                                       "PID|||||Smith&Booth&Jones^X^Y\r" +
                                       "NTE|a||one~two~three\r" +
                                       "NTE|b||four\r";

        [TestCase("MSH|")]
        [TestCase("MSH|^")]
        [TestCase("MSH|^~")]
        [TestCase("MSH|^~\\")]
        public void TryParseMessage_MessageNotLongEnough_ReturnsFalse(string input)
        {
            // Arrange
            var pathSpecs = Array.Empty<DatumPath>();

            // Act
            var result = Er7.TryParseMessage(input, pathSpecs, out _);

            // Assert
            Assert.That(result, Is.False);
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("   ")]
        public void TryParseMessage_MessageIsNullEmptyOrWhiteSpace_ReturnsFalse(string input)
        {
            // Arrange
            var pathSpecs = Array.Empty<DatumPath>();

            // Act
            var result = Er7.TryParseMessage(input, pathSpecs, out _);

            // Assert
            Assert.That(result, Is.False);
        }

        [TestCase("MSH|^~\\&|\rG")]
        [TestCase("MSH|^~\\&|\rGR")]
        public void TryParseMessage_MessageSegmentIsTooShort_ArgumentOutOfRangeExceptionIsIgnored(string input)
        {
            // Arrange
            var pathSpecs = Array.Empty<DatumPath>();

            // Act
            var result = Er7.TryParseMessage(input, pathSpecs, out _);

            // Assert
            Assert.That(result, Is.True);
        }

        [TestCase("NTE(0)-1", "a")]
        [TestCase("NTE(1)-1", "b")]
        [TestCase("NTE-3(0)", "one")]
        [TestCase("NTE-3(1)", "two")]
        [TestCase("PID-5", "Smith")]
        [TestCase("PID-5-1-1", "Smith")]
        [TestCase("MSH-9-2", "A01")]
        [TestCase("PID-5-1-2", "Booth")]
        public void TryParseMessage_ValidADT_A01Er7_ReturnsExpectedResult(string pathSpec, string expectedValue)
        {
            // Arrange
            var pathSpecs = new List<DatumPath> { pathSpec.FromPathSpec() };

            // Act
            var parsed = Er7.TryParseMessage(MESSAGE, pathSpecs, out var results);
            var actualResults = results.Select(r => r.Value).ToArray();

            Assert.Multiple(() =>
            {
                // Assert
                Assert.That(parsed, Is.True);
                Assert.That(actualResults, Does.Contain(expectedValue));
            });
        }

        [Test]
        public void TryParseMessage_NullMask_ReturnsValuesFromEverySegment()
        {
            // Arrange / Act
            var parsed = Er7.TryParseMessage(MESSAGE, null, out var results);

            Assert.Multiple(() =>
            {
                // Assert
                Assert.That(parsed, Is.True);
                Assert.That(results["MSH[0]-9[0]-1-1"], Is.EqualTo("ADT"));
                Assert.That(results["PID[0]-5[0]-1-2"], Is.EqualTo("Booth"));
                Assert.That(results["NTE[0]-3[2]-1-1"], Is.EqualTo("three"));
                Assert.That(results["NTE[1]-3[0]-1-1"], Is.EqualTo("four"));
            });
        }

        [Test]
        public void TryParseMessage_NullMaskAndSegmentHasNoFields_SkipsThatSegment()
        {
            // Arrange
            var message = "MSH|^~\\&|A||||2006||ADT^A01|1|P|2.5\rNTE\rNTE|x\rPID|1";

            // Act
            var parsed = Er7.TryParseMessage(message, null, out var results);

            Assert.Multiple(() =>
            {
                // Assert
                Assert.That(parsed, Is.True);
                Assert.That(results["PID[0]-1[0]-1-1"], Is.EqualTo("1"));
                Assert.That(results["NTE[1]-1[0]-1-1"], Is.EqualTo("x"));
                Assert.That(results.Keys, Has.None.StartsWith("NTE[0]"));
            });
        }

        [Test]
        public void TryParseMessage_SegmentOnlyMask_ReturnsValuesFromThatSegment()
        {
            // Arrange
            var messageMask = new List<DatumPath> { new DatumPath().Add("NTE") };

            // Act
            var parsed = Er7.TryParseMessage(MESSAGE, messageMask, out var results);

            Assert.Multiple(() =>
            {
                // Assert
                Assert.That(parsed, Is.True);
                Assert.That(results.Values, Is.EquivalentTo(new[] { "a", "one", "two", "three", "b", "four" }));
            });
        }
    }
}