/* This Source Code Form is subject to the terms of the Mozilla Public
 * License, v. 2.0. If a copy of the MPL was not distributed with this
 * file, You can obtain one at https://mozilla.org/MPL/2.0/. */

namespace NHapi.Base.NUnit.Model.Primitive
{
    using System;

    using global::NUnit.Framework;

    using NHapi.Base.Model.Primitive;

    /// <summary>
    /// Tests for <see cref="CommonTS"/>.
    /// </summary>
    /// <remarks>
    /// Before issue #917 was fixed, a value without an offset gained the machine's local offset
    /// (even "+0000" on a UTC machine), and a negative offset with no time was dropped. Asserting on
    /// the exact value detects both defects in any timezone.
    /// </remarks>
    [TestFixture]
    public class CommonTSTests
    {
        #region Value
        [TestCase("2006")]
        [TestCase("200607")]
        [TestCase("20060704")]
        [TestCase("20060704-0500")]
        [TestCase("20060704+0100")]
        [TestCase("20060704+0000")]
        [TestCase("200607041230")]
        [TestCase("200607041230-0500")]
        [TestCase("2006070412")]
        [TestCase("2006070412+0530")]
        public void Value_IsPreservedExactly(string value)
        {
            // Act
            var ts = new CommonTS(value);

            // Assert
            Assert.That(ts.Value, Is.EqualTo(value));
        }

        [Test]
        public void Value_DateWithNoOffset_HasNoGMTOffset()
        {
            // Act
            var ts = new CommonTS("20060704");

            // Assert
            Assert.That(ts.GMTOffset, Is.EqualTo(CommonTM.GMTOffsetNotSetValue));
        }

        [Test]
        public void Value_DateWithNegativeOffset_KeepsGMTOffset()
        {
            // Act
            var ts = new CommonTS("20060704-0500");

            // Assert
            Assert.That(ts.GMTOffset, Is.EqualTo(-500));
        }
        #endregion

        #region GetValueAsDate
        [TestCase("2006", 2006, 1, 1, 0, 0, 0)]
        [TestCase("200607", 2006, 7, 1, 0, 0, 0)]
        [TestCase("20060704", 2006, 7, 4, 0, 0, 0)]
        [TestCase("2006070412", 2006, 7, 4, 12, 0, 0)]
        [TestCase("200607041230", 2006, 7, 4, 12, 30, 0)]
        [TestCase("20060704123045", 2006, 7, 4, 12, 30, 45)]
        public void GetValueAsDate_WithoutOffset_ReturnsValueAsWritten(
            string value, int year, int month, int day, int hour, int minute, int second)
        {
            // Act
            var date = new CommonTS(value).GetValueAsDate();

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(date, Is.EqualTo(new DateTime(year, month, day, hour, minute, second)));
                Assert.That(date?.Kind, Is.EqualTo(DateTimeKind.Unspecified));
            });
        }

        [TestCase("2006+0100", 2006, 1, 1, 0, 0, 1, 0)]
        [TestCase("200607-0500", 2006, 7, 1, 0, 0, -5, 0)]
        [TestCase("2006070412+0530", 2006, 7, 4, 12, 0, 5, 30)]
        [TestCase("200607041230-0330", 2006, 7, 4, 12, 30, -3, -30)]
        public void GetValueAsDate_WithOffset_ConvertsToLocalTime(
            string value, int year, int month, int day, int hour, int minute, int offsetHours, int offsetMinutes)
        {
            // Arrange
            var expected = new DateTimeOffset(
                year, month, day, hour, minute, 0, new TimeSpan(offsetHours, offsetMinutes, 0)).LocalDateTime;

            // Act
            var date = new CommonTS(value).GetValueAsDate();

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(date, Is.EqualTo(expected));
                Assert.That(date?.Kind, Is.EqualTo(DateTimeKind.Local));
            });
        }

        [TestCase("20060704123045.1", 1000000)]
        [TestCase("20060704123045.1234", 1234000)]
        [TestCase("20060704123045.0001", 1000)]
        public void GetValueAsDate_FractionalSeconds_KeepsFullPrecision(string value, long fractionTicks)
        {
            // Act
            var date = new CommonTS(value).GetValueAsDate();

            // Assert
            Assert.That(date, Is.EqualTo(new DateTime(2006, 7, 4, 12, 30, 45).AddTicks(fractionTicks)));
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("\"\"")]
        public void GetValueAsDate_NoValue_ReturnsNull(string value)
        {
            // Act / Assert
            Assert.That(new CommonTS(value).GetValueAsDate(), Is.Null);
        }
        #endregion

        #region GetValueAsDateTimeOffset
        [TestCase("2006+0100", 2006, 1, 1, 0, 0, 1, 0)]
        [TestCase("200607-0500", 2006, 7, 1, 0, 0, -5, 0)]
        [TestCase("2006070412+0530", 2006, 7, 4, 12, 0, 5, 30)]
        [TestCase("200607041230-0000", 2006, 7, 4, 12, 30, 0, 0)]
        public void GetValueAsDateTimeOffset_WithOffset_KeepsOffset(
            string value, int year, int month, int day, int hour, int minute, int offsetHours, int offsetMinutes)
        {
            // Act
            var date = new CommonTS(value).GetValueAsDateTimeOffset();

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(date?.DateTime, Is.EqualTo(new DateTime(year, month, day, hour, minute, 0)));
                Assert.That(date?.Offset, Is.EqualTo(new TimeSpan(offsetHours, offsetMinutes, 0)));
            });
        }

        [TestCase("2006")]
        [TestCase("20060704")]
        [TestCase("20060104123045")]
        public void GetValueAsDateTimeOffset_WithoutOffset_UsesLocalOffsetAtThatDate(string value)
        {
            // Arrange
            var expectedDateTime = new CommonTS(value).GetValueAsDate().Value;

            // Act
            var date = new CommonTS(value).GetValueAsDateTimeOffset();

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(date?.DateTime, Is.EqualTo(expectedDateTime));
                Assert.That(date?.Offset, Is.EqualTo(TimeZoneInfo.Local.GetUtcOffset(expectedDateTime)));
            });
        }

        [Test]
        public void GetValueAsDateTimeOffset_OffsetOutsideDotNetRange_ThrowsDataTypeException()
        {
            // Arrange
            var ts = new CommonTS("20060704-2300");

            // Act / Assert
            Assert.That(() => ts.GetValueAsDateTimeOffset(), Throws.TypeOf<DataTypeException>());
        }

        [TestCase(null)]
        [TestCase("")]
        public void GetValueAsDateTimeOffset_NoValue_ReturnsNull(string value)
        {
            // Act / Assert
            Assert.That(new CommonTS(value).GetValueAsDateTimeOffset(), Is.Null);
        }

        [Test]
        [SetCulture("ar-SA")]
        public void GetValueAsDateTimeOffset_NegativeOffsetWithNoTime_IsParsedWithInvariantCulture()
        {
            // Act
            var ts = new CommonTS("20060704-0500");

            // Assert
            Assert.That(ts.GetValueAsDateTimeOffset()?.Offset, Is.EqualTo(TimeSpan.FromHours(-5)));
        }
        #endregion
    }
}