/* This Source Code Form is subject to the terms of the Mozilla Public
 * License, v. 2.0. If a copy of the MPL was not distributed with this
 * file, You can obtain one at https://mozilla.org/MPL/2.0/. */

namespace NHapi.Base.NUnit.Model.Primitive
{
    using System;
    using System.Globalization;
    using System.Threading;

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

        [TestCase("2010 101")]
        [TestCase("201001 1")]
        [TestCase(" 0100101")]
        [TestCase("20100101120 ")]
        [TestCase("2010010112 0")]
        [TestCase("201001011230 5")]
        [TestCase("201001011230+ 500")]
        public void Value_WithWhitespace_ThrowsDataTypeException(string value)
        {
            // Act / Assert
            Assert.That(() => new CommonTS(value), Throws.TypeOf<DataTypeException>());
        }

        [Test]
        public void Value_SetToNull_ReturnsNull()
        {
            // Arrange
            var sut = new CommonTS { Value = null };

            // Act / Assert
            Assert.That(sut.Value, Is.Null);
        }

        [Test]
        public void Value_SetToNull_YearIsZero()
        {
            // Arrange
            var sut = new CommonTS { Value = null };

            // Act / Assert
            Assert.That(sut.Year, Is.EqualTo(0));
        }

        [Test]
        public void Value_SetToEmptyString_ValueGetterReturnsEmptyString()
        {
            // Arrange
            var sut = new CommonTS { Value = string.Empty };

            // Act / Assert -- setter stores empty string in dt and tm; getter returns dt.Value which is string.Empty
            Assert.That(sut.Value, Is.EqualTo(string.Empty));
        }

        [Test]
        public void Value_SetToQuotedEmpty_ReturnsQuotedEmpty()
        {
            // Arrange
            var sut = new CommonTS { Value = "\"\"" };

            // Act / Assert
            Assert.That(sut.Value, Is.EqualTo("\"\""));
        }

        [Test]
        public void Value_YearOnly_ParsesYear()
        {
            // Arrange
            var sut = new CommonTS { Value = "2006" };

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(sut.Year, Is.EqualTo(2006));
                Assert.That(sut.Month, Is.EqualTo(0));
                Assert.That(sut.Day, Is.EqualTo(0));
            });
        }

        [Test]
        public void Value_YearMonth_ParsesYearAndMonth()
        {
            // Arrange
            var sut = new CommonTS { Value = "200607" };

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(sut.Year, Is.EqualTo(2006));
                Assert.That(sut.Month, Is.EqualTo(7));
            });
        }

        [Test]
        public void Value_YearMonthDay_ParsesDate()
        {
            // Arrange
            var sut = new CommonTS { Value = "20060704" };

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(sut.Year, Is.EqualTo(2006));
                Assert.That(sut.Month, Is.EqualTo(7));
                Assert.That(sut.Day, Is.EqualTo(4));
            });
        }

        [Test]
        public void Value_DateAndHourMinute_ParsesAll()
        {
            // Arrange
            var sut = new CommonTS { Value = "200607041315" };

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(sut.Year, Is.EqualTo(2006));
                Assert.That(sut.Month, Is.EqualTo(7));
                Assert.That(sut.Day, Is.EqualTo(4));
                Assert.That(sut.Hour, Is.EqualTo(13));
                Assert.That(sut.Minute, Is.EqualTo(15));
            });
        }

        [Test]
        public void Value_DateTimeAndSeconds_ParsesFractSecond()
        {
            // Arrange
            var sut = new CommonTS { Value = "20060704131530" };

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(sut.Second, Is.EqualTo(30));
                Assert.That(sut.FractSecond, Is.EqualTo(0f));
            });
        }

        [Test]
        public void Value_DateTimeWithPositiveOffset_ParsesGMTOffset()
        {
            // Arrange
            var sut = new CommonTS { Value = "200607041315+0500" };

            // Assert
            Assert.That(sut.GMTOffset, Is.EqualTo(500));
        }

        [Test]
        public void Value_DateTimeWithNegativeOffset_ParsesNegativeGMTOffset()
        {
            // Arrange
            var sut = new CommonTS { Value = "200607041315-0500" };

            // Assert
            Assert.That(sut.GMTOffset, Is.EqualTo(-500));
        }

        [Test]
        public void Value_DateWithOffsetOnly_ParsesOffset()
        {
            // Arrange -- date + offset only, no time component
            var sut = new CommonTS { Value = "20060704+0500" };

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(sut.Year, Is.EqualTo(2006));
                Assert.That(sut.GMTOffset, Is.EqualTo(500));
            });
        }

        [Test]
        public void Value_TooShort_ThrowsDataTypeException()
        {
            // Arrange
            var sut = new CommonTS();

            // Act / Assert -- must be at least 4 chars
            Assert.That(() => sut.Value = "200", Throws.TypeOf<DataTypeException>());
        }

        [Test]
        public void Value_TooLong_ThrowsDataTypeException()
        {
            // Arrange
            var sut = new CommonTS();

            // Act / Assert -- must not exceed 24 chars
            Assert.That(() => sut.Value = "200607041315000000000000000", Throws.TypeOf<DataTypeException>());
        }

        [Test]
        public void Value_TimeComponentTooShort_ThrowsDataTypeException()
        {
            // Arrange -- 9 chars triggers time parse with only 1 time char, which is too short
            var sut = new CommonTS();

            // Act / Assert -- YYYYMMDD + 1 time char = 9 total, time component < 2 chars
            Assert.That(() => sut.Value = "200607041", Throws.TypeOf<DataTypeException>());
        }

        [Test]
        public void Value_InvalidOffsetLength_ThrowsDataTypeException()
        {
            // Arrange -- date + malformed offset (only 4 chars incl sign, needs 5)
            var sut = new CommonTS();

            // Act / Assert
            Assert.That(() => sut.Value = "2006+050", Throws.TypeOf<DataTypeException>());
        }

        [TestCase("202402291230+0100", "202513")]
        [TestCase("202402291230+0100", "20250431")]
        [TestCase("202402291230+0100", "2025043013x0")]
        [TestCase("202402291230+0100", "20250430+2500")]
        [TestCase("202402291230+0100", "202504301")]
        [TestCase("202402291230+0100", "2025+050")]
        [TestCase("20240229", "202504302460")]
        [TestCase("2024+0100", "202504301300+0x00")]
        public void Value_InvalidValue_LeavesEarlierValueAndParts(string earlier, string invalid)
        {
            // Arrange
            var ts = new CommonTS(earlier);

            // Act
            Assert.That(() => ts.Value = invalid, Throws.TypeOf<DataTypeException>());

            // Assert
            AssertSameParts(ts, new CommonTS(earlier));
        }

        [TestCase("2025")]
        [TestCase("202504")]
        [TestCase("20250430")]
        [TestCase("2025043013")]
        [TestCase("20250430-0500")]
        [TestCase("")]
        [TestCase("\"\"")]
        [TestCase(null)]
        public void Value_ShorterValueAfterLongerOne_ClearsEarlierParts(string value)
        {
            // Arrange
            var ts = new CommonTS("20240229123045.5+0100");

            // Act
            ts.Value = value;

            // Assert
            AssertSameParts(ts, new CommonTS(value));
        }
        #endregion

        #region SetDateSecondPrecision
        [TestCase("de-DE")]
        [TestCase("fr-FR")]
        [TestCase("en-GB")]
        public void SetDateSecondPrecision_InAnyCulture_WritesDecimalPoint(string cultureName)
        {
            // Arrange
            var ts = new CommonTS();

            // Act
            RunInCulture(cultureName, () => ts.SetDateSecondPrecision(2010, 1, 1, 12, 30, 45.5f));

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(ts.Value, Is.EqualTo("20100101123045.5"));
                Assert.That(ts.GetValueAsDate(), Is.EqualTo(new DateTime(2010, 1, 1, 12, 30, 45, 500)));
            });
        }

        [Test]
        public void SetDateSecondPrecision_ValidInput_SetsAllFields()
        {
            // Arrange
            var sut = new CommonTS();

            // Act
            sut.SetDateSecondPrecision(2006, 7, 4, 13, 15, 30.5f);

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(sut.Year, Is.EqualTo(2006));
                Assert.That(sut.Hour, Is.EqualTo(13));
                Assert.That(sut.Second, Is.EqualTo(30));
                Assert.That(sut.FractSecond, Is.EqualTo(0.5f).Within(0.0001f));
            });
        }

        [Test]
        public void SetDateSecondPrecision_InvalidSecond_ThrowsDataTypeException()
        {
            // Arrange
            var sut = new CommonTS();

            // Act / Assert
            Assert.That(() => sut.SetDateSecondPrecision(2006, 7, 4, 13, 15, 60f), Throws.TypeOf<DataTypeException>());
        }

        [TestCase("202402291230+0100", 31, 13, 45, 0F)]
        [TestCase("202402291230+0100", 30, 13, 60, 0F)]
        [TestCase("202402291230+0100", 30, 13, 45, 60F)]
        public void SetDateSecondPrecision_InvalidPart_LeavesEarlierValueAndParts(string earlier, int day, int hour, int minute, float second)
        {
            // Arrange
            var ts = new CommonTS(earlier);

            // Act
            Assert.That(() => ts.SetDateSecondPrecision(2025, 4, day, hour, minute, second), Throws.TypeOf<DataTypeException>());

            // Assert
            AssertSameParts(ts, new CommonTS(earlier));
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

            // the same instant in UTC, worked out by hand rather than by converting to local time
            var expectedUtc = new DateTime(year, month, day, hour, minute, 0)
                - new TimeSpan(offsetHours, offsetMinutes, 0);

            // Act
            var date = new CommonTS(value).GetValueAsDate();

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(date, Is.EqualTo(expected));
                Assert.That(date?.Kind, Is.EqualTo(DateTimeKind.Local));
                Assert.That(date?.ToUniversalTime(), Is.EqualTo(expectedUtc));
            });
        }

        [TestCase("20100101120000+0000", 2010, 1, 1, 7, 0)]
        [TestCase("20100701120000+0000", 2010, 7, 1, 8, 0)]
        [TestCase("20101107053000+0000", 2010, 11, 7, 1, 30)]
        [TestCase("20101107063000+0000", 2010, 11, 7, 1, 30)]
        [TestCase("20100314070000+0000", 2010, 3, 14, 3, 0)]
        public void GetValueAsDate_WithOffset_ConvertsUsingZoneOffsetAtThatInstant(
            string value, int year, int month, int day, int hour, int minute)
        {
            // Act
            var date = new CommonTS(value).GetValueAsDate(EasternZone);

            // Assert
            Assert.That(date, Is.EqualTo(new DateTime(year, month, day, hour, minute, 0)));
        }

        /// <summary>
        /// When the time in UTC is past <see cref="DateTime.MaxValue"/>, the offset of the zone at the date
        /// and time as written is used, as <c>DateTime.ParseExact</c> with <c>zzz</c> did in earlier versions.
        /// </summary>
        [TestCase("99991231235959-0500", 23, 59, 59)]
        [TestCase("99991231123045-1200", 19, 30, 45)]
        [TestCase("99991231235959-0001", 19, 0, 59)]
        [TestCase("99991231190000-0500", 19, 0, 0)]
        public void GetValueAsDate_TimeInUtcAfterMaxValue_UsesZoneOffsetAsWritten(
            string value, int hour, int minute, int second)
        {
            // Act
            var date = new CommonTS(value).GetValueAsDate(MinusFiveZone);

            // Assert
            Assert.That(date, Is.EqualTo(new DateTime(9999, 12, 31, hour, minute, second)));
        }

        [TestCase("99991231235959+0000", "+05:30")]
        [TestCase("99991231200000+0000", "+05:30")]
        [TestCase("99991231235959-1400", "-05:00")]
        [TestCase("00010101+0000", "-05:00")]
        [TestCase("00010101000000+0500", "-05:00")]
        [TestCase("00010101123045+1400", "+00:00")]
        public void GetValueAsDate_LocalResultOutsideDateTimeRange_ThrowsDataTypeException(string value, string zoneOffset)
        {
            // Arrange
            var zone = FixedZone(TimeSpan.Parse(zoneOffset.TrimStart('+'), CultureInfo.InvariantCulture));

            // Act / Assert
            Assert.That(() => new CommonTS(value).GetValueAsDate(zone), Throws.TypeOf<DataTypeException>());
        }

        [TestCase("99991231120000+0000", "+05:30", 17, 30)]
        [TestCase("00010101120000+0000", "-05:00", 7, 0)]
        public void GetValueAsDate_LocalResultNearDateTimeRange_ReturnsValue(
            string value, string zoneOffset, int hour, int minute)
        {
            // Arrange
            var zone = FixedZone(TimeSpan.Parse(zoneOffset.TrimStart('+'), CultureInfo.InvariantCulture));
            var date = value.StartsWith("9999", StringComparison.Ordinal)
                ? new DateTime(9999, 12, 31, hour, minute, 0)
                : new DateTime(1, 1, 1, hour, minute, 0);

            // Act / Assert
            Assert.That(new CommonTS(value).GetValueAsDate(zone), Is.EqualTo(date));
        }

        [TestCase("20100101+1401")]
        [TestCase("20100101123045-1500")]
        [TestCase("20100101123045+2300")]
        public void GetValueAsDate_OffsetOverFourteenHours_ThrowsDataTypeException(string value)
        {
            // Act / Assert
            Assert.That(() => new CommonTS(value).GetValueAsDate(), Throws.TypeOf<DataTypeException>());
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

        [TestCase("2006", 2006, 1, 1, 0, 0, 0)]
        [TestCase("20060704", 2006, 7, 4, 0, 0, 0)]
        [TestCase("20060104123045", 2006, 1, 4, 12, 30, 45)]
        public void GetValueAsDateTimeOffset_WithoutOffset_UsesLocalOffsetAtThatDate(
            string value, int year, int month, int day, int hour, int minute, int second)
        {
            // Arrange
            var expectedDateTime = new DateTime(year, month, day, hour, minute, second);

            // worked out from the conversion to UTC rather than by asking for the offset
            var expectedOffset = expectedDateTime - TimeZoneInfo.ConvertTimeToUtc(expectedDateTime, TimeZoneInfo.Local);

            // Act
            var date = new CommonTS(value).GetValueAsDateTimeOffset();

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(date?.DateTime, Is.EqualTo(expectedDateTime));
                Assert.That(date?.Offset, Is.EqualTo(expectedOffset));
            });
        }

        /// <summary>
        /// Uses a zone with daylight saving time from the second Sunday in March to the first Sunday in
        /// November, so the expected offsets are known and differ by date. A time that occurs twice when
        /// clocks go back is taken as standard time, as Java HAPI's GregorianCalendar does, and a time
        /// skipped when clocks go forward gets the standard offset.
        /// </summary>
        [TestCase("2010", -5)]
        [TestCase("20100101", -5)]
        [TestCase("20100701", -4)]
        [TestCase("20100701123045", -4)]
        [TestCase("20101107003000", -4)]
        [TestCase("20101107013000", -5)]
        [TestCase("20101107023000", -5)]
        [TestCase("20100314023000", -5)]
        [TestCase("20100314033000", -4)]
        public void GetValueAsDateTimeOffset_WithoutOffset_UsesZoneOffsetAtThatDate(string value, int offsetHours)
        {
            // Act
            var date = new CommonTS(value).GetValueAsDateTimeOffset(EasternZone);

            // Assert
            Assert.That(date?.Offset, Is.EqualTo(TimeSpan.FromHours(offsetHours)));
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

        /// <summary>
        /// In these cultures the negative sign carries a bidi mark, so -1000 used to become six characters
        /// and fail the length check.
        /// </summary>
        [TestCase("ar-SA", "20100101-1000", -10)]
        [TestCase("ar-SA", "20100101-1200", -12)]
        [TestCase("ar-SA", "2010-1000", -10)]
        [TestCase("ar-SA", "201001011230-1000", -10)]
        [TestCase("he-IL", "20100101-1000", -10)]
        [TestCase("he-IL", "20100101-1200", -12)]
        [TestCase("fa-IR", "20100101-1000", -10)]
        [TestCase("fa-IR", "20100101-1200", -12)]
        public void GetValueAsDateTimeOffset_NegativeOffsetInCultureWithBidiMark_IsParsed(
            string cultureName, string value, int offsetHours)
        {
            // Act
            DateTimeOffset? date = null;
            RunInCulture(cultureName, () => date = new CommonTS(value).GetValueAsDateTimeOffset());

            // Assert
            Assert.That(date?.Offset, Is.EqualTo(TimeSpan.FromHours(offsetHours)));
        }
        #endregion

        #region Offset
        [Test]
        public void Offset_SetOnFreshInstance_StoresOffset()
        {
            // Arrange
            var sut = new CommonTS();

            // Act
            sut.Offset = 100;

            // Assert
            Assert.That(sut.GMTOffset, Is.EqualTo(100));
        }

        [TestCase("202402291230", 2500)]
        [TestCase("202402291230+0100", 60)]
        [TestCase("20240229", 2500)]
        public void Offset_InvalidOffset_LeavesEarlierValueAndParts(string earlier, int invalid)
        {
            // Arrange
            var ts = new CommonTS(earlier);

            // Act
            Assert.That(() => ts.Offset = invalid, Throws.TypeOf<DataTypeException>());

            // Assert
            AssertSameParts(ts, new CommonTS(earlier));
        }

        [Test]
        public void Offset_InvalidOffsetAfterSetDatePrecision_LeavesGMTOffset()
        {
            // Arrange -- SetDatePrecision removes the time object, so the setter has to make one
            var ts = new CommonTS();
            ts.SetDatePrecision(2024, 2, 29);
            var expected = ts.GMTOffset;

            // Act
            Assert.That(() => ts.Offset = 2500, Throws.TypeOf<DataTypeException>());

            // Assert
            Assert.That(ts.GMTOffset, Is.EqualTo(expected));
        }
        #endregion

        #region Stack traces
        [Test]
        public void Value_InvalidMonth_StackTraceStartsWhereValidationFailed()
        {
            // Arrange
            var ts = new CommonTS();

            // Act
            var exception = Assert.Throws<DataTypeException>(() => ts.Value = "20061304");

            // Assert
            Assert.That(exception.StackTrace, Does.Contain(nameof(CommonDT)));
        }

        [Test]
        public void Offset_InvalidOffset_StackTraceStartsWhereValidationFailed()
        {
            // Arrange
            var ts = new CommonTS("200607041230");

            // Act
            var exception = Assert.Throws<DataTypeException>(() => ts.Offset = 2500);

            // Assert
            Assert.That(exception.StackTrace, Does.Contain(nameof(CommonTM)));
        }

        [Test]
        public void SetDatePrecision_InvalidMonth_StackTraceStartsWhereValidationFailed()
        {
            // Arrange
            var ts = new CommonTS();

            // Act
            var exception = Assert.Throws<DataTypeException>(() => ts.SetDatePrecision(2006, 13, 4));

            // Assert
            Assert.That(exception.StackTrace, Does.Contain(nameof(CommonDT)));
        }

        [Test]
        public void SetDateMinutePrecision_InvalidMinute_StackTraceStartsWhereValidationFailed()
        {
            // Arrange
            var ts = new CommonTS();

            // Act
            var exception = Assert.Throws<DataTypeException>(() => ts.SetDateMinutePrecision(2006, 7, 4, 12, 60));

            // Assert
            Assert.That(exception.StackTrace, Does.Contain(nameof(CommonTM)));
        }

        [Test]
        public void SetDateSecondPrecision_InvalidSecond_StackTraceStartsWhereValidationFailed()
        {
            // Arrange
            var ts = new CommonTS();

            // Act
            var exception = Assert.Throws<DataTypeException>(
                () => ts.SetDateSecondPrecision(2006, 7, 4, 12, 30, 60));

            // Assert
            Assert.That(exception.StackTrace, Does.Contain(nameof(CommonTM)));
        }
        #endregion

        #region SetDatePrecision
        [Test]
        public void SetDatePrecision_ValidDate_SetsValue()
        {
            // Arrange
            var sut = new CommonTS();

            // Act
            sut.SetDatePrecision(2006, 7, 4);

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(sut.Year, Is.EqualTo(2006));
                Assert.That(sut.Month, Is.EqualTo(7));
                Assert.That(sut.Day, Is.EqualTo(4));
            });
        }

        [Test]
        public void SetDatePrecision_InvalidMonth_ThrowsDataTypeException()
        {
            // Arrange
            var sut = new CommonTS();

            // Act / Assert
            Assert.That(() => sut.SetDatePrecision(2006, 13, 1), Throws.TypeOf<DataTypeException>());
        }

        [TestCase("202402291230+0100", 31)]
        public void SetDatePrecision_InvalidDay_LeavesEarlierValueAndParts(string earlier, int day)
        {
            // Arrange
            var ts = new CommonTS(earlier);

            // Act
            Assert.That(() => ts.SetDatePrecision(2025, 4, day), Throws.TypeOf<DataTypeException>());

            // Assert
            AssertSameParts(ts, new CommonTS(earlier));
        }
        #endregion

        #region SetDateMinutePrecision
        [Test]
        public void SetDateMinutePrecision_ValidInput_SetsDateAndTime()
        {
            // Arrange
            var sut = new CommonTS();

            // Act
            sut.SetDateMinutePrecision(2006, 7, 4, 13, 15);

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(sut.Year, Is.EqualTo(2006));
                Assert.That(sut.Hour, Is.EqualTo(13));
                Assert.That(sut.Minute, Is.EqualTo(15));
            });
        }

        [Test]
        public void SetDateMinutePrecision_InvalidMinute_ThrowsDataTypeException()
        {
            // Arrange
            var sut = new CommonTS();

            // Act / Assert
            Assert.That(() => sut.SetDateMinutePrecision(2006, 7, 4, 13, 60), Throws.TypeOf<DataTypeException>());
        }

        [TestCase("202402291230+0100", 31, 13, 45)]
        [TestCase("202402291230+0100", 30, 24, 0)]
        [TestCase("202402291230+0100", 30, 13, 60)]
        public void SetDateMinutePrecision_InvalidPart_LeavesEarlierValueAndParts(string earlier, int day, int hour, int minute)
        {
            // Arrange
            var ts = new CommonTS(earlier);

            // Act
            Assert.That(() => ts.SetDateMinutePrecision(2025, 4, day, hour, minute), Throws.TypeOf<DataTypeException>());

            // Assert
            AssertSameParts(ts, new CommonTS(earlier));
        }
        #endregion

#pragma warning disable SA1201
        private static TimeZoneInfo EasternZone { get; } = TimeZoneInfo.CreateCustomTimeZone(
            "Test Eastern",
            TimeSpan.FromHours(-5),
            "Test Eastern",
            "Test Eastern Standard",
            "Test Eastern Daylight",
            new[]
            {
                TimeZoneInfo.AdjustmentRule.CreateAdjustmentRule(
                    new DateTime(2000, 1, 1),
                    new DateTime(2020, 12, 31),
                    TimeSpan.FromHours(1),
                    TimeZoneInfo.TransitionTime.CreateFloatingDateRule(new DateTime(1, 1, 1, 2, 0, 0), 3, 2, DayOfWeek.Sunday),
                    TimeZoneInfo.TransitionTime.CreateFloatingDateRule(new DateTime(1, 1, 1, 2, 0, 0), 11, 1, DayOfWeek.Sunday)),
            });

        private static TimeZoneInfo MinusFiveZone { get; } = FixedZone(TimeSpan.FromHours(-5));

        private static TimeZoneInfo FixedZone(TimeSpan offset)
        {
            var id = "Test " + offset.ToString();
            return TimeZoneInfo.CreateCustomTimeZone(id, offset, id, id);
        }

        private static void RunInCulture(string cultureName, Action action)
        {
            var original = Thread.CurrentThread.CurrentCulture;
            Thread.CurrentThread.CurrentCulture = new CultureInfo(cultureName);
            try
            {
                action();
            }
            finally
            {
                Thread.CurrentThread.CurrentCulture = original;
            }
        }

        private static void AssertSameParts(CommonTS actual, CommonTS expected)
        {
            Assert.Multiple(() =>
            {
                Assert.That(actual.Value, Is.EqualTo(expected.Value));
                Assert.That(actual.Year, Is.EqualTo(expected.Year));
                Assert.That(actual.Month, Is.EqualTo(expected.Month));
                Assert.That(actual.Day, Is.EqualTo(expected.Day));
                Assert.That(actual.Hour, Is.EqualTo(expected.Hour));
                Assert.That(actual.Minute, Is.EqualTo(expected.Minute));
                Assert.That(actual.Second, Is.EqualTo(expected.Second));
                Assert.That(actual.FractSecond, Is.EqualTo(expected.FractSecond));
                Assert.That(actual.GMTOffset, Is.EqualTo(expected.GMTOffset));
            });
        }
#pragma warning restore SA1201
    }
}