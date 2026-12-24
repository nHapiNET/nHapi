/* This Source Code Form is subject to the terms of the Mozilla Public
 * License, v. 2.0. If a copy of the MPL was not distributed with this
 * file, You can obtain one at https://mozilla.org/MPL/2.0/. */

namespace NHapi.Base.NUnit.Model.Primitive
{
    using System;
    using System.Globalization;
    using System.Threading;

    using global::NUnit.Framework;

    using NHapi.Base.Model;
    using NHapi.Base.Model.Primitive;
    using NHapi.Base.Parser;

    /// <summary>
    /// Tests for <see cref="TSComponentOne"/>.
    /// </summary>
    /// <remarks>
    /// Before issue #917 was fixed, reading a date part appended the machine's local offset to the
    /// value (even "+0000" on a UTC machine), so asserting on the exact value detects the defect in
    /// any timezone. The fixed code no longer reads the local timezone at all.
    /// </remarks>
    [TestFixture]
    public class TSComponentOneTests
    {
        #region Year
        [TestCase("2010")]
        [TestCase("201001")]
        [TestCase("20100101")]
        [TestCase("201001011230")]
        [TestCase("20100101123045")]
        [TestCase("20100101-0500")]
        [TestCase("20100101+0100")]
        [TestCase("201001011230-0500")]
        public void Year_DoesNotChangeValue(string value)
        {
            // Arrange
            var ts = CreateTs(value);

            // Act
            var year = ts.Year;

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(year, Is.EqualTo(2010));
                Assert.That(ts.Value, Is.EqualTo(value));
            });
        }
        #endregion

        #region Month
        [TestCase("20100101")]
        [TestCase("20100101-0500")]
        public void Month_DoesNotChangeValue(string value)
        {
            // Arrange
            var ts = CreateTs(value);

            // Act
            var month = ts.Month;

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(month, Is.EqualTo(1));
                Assert.That(ts.Value, Is.EqualTo(value));
            });
        }
        #endregion

        #region Day
        [TestCase("20100101")]
        [TestCase("20100101-0500")]
        public void Day_DoesNotChangeValue(string value)
        {
            // Arrange
            var ts = CreateTs(value);

            // Act
            var day = ts.Day;

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(day, Is.EqualTo(1));
                Assert.That(ts.Value, Is.EqualTo(value));
            });
        }
        #endregion

        #region GetAsDate
        [Test]
        public void GetAsDate_AfterReadingYear_ReturnsDate()
        {
            // Arrange
            var ts = CreateTs("20100101");
            _ = ts.Year;

            // Act
            var date = ts.GetAsDate();

            // Assert
            Assert.That(date, Is.EqualTo(new DateTime(2010, 1, 1)));
        }

        [TestCase("20100101", 2010, 1, 1, 0, 0, 0)]
        [TestCase("201001011230", 2010, 1, 1, 12, 30, 0)]
        [TestCase("20100101123045", 2010, 1, 1, 12, 30, 45)]
        public void GetAsDate_WithoutOffset_ReturnsClockValuesAsWritten(
            string value, int year, int month, int day, int hour, int minute, int second)
        {
            // Arrange
            var ts = CreateTs(value);

            // Act
            var date = ts.GetAsDate();

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(date, Is.EqualTo(new DateTime(year, month, day, hour, minute, second)));
                Assert.That(date.Kind, Is.EqualTo(DateTimeKind.Unspecified));
            });
        }

        [TestCase("20100101-0500", 2010, 1, 1, 0, 0, 0, -5, 0)]
        [TestCase("20100101+0100", 2010, 1, 1, 0, 0, 0, 1, 0)]
        [TestCase("201001011230-0500", 2010, 1, 1, 12, 30, 0, -5, 0)]
        [TestCase("201001011230+0530", 2010, 1, 1, 12, 30, 0, 5, 30)]
        [TestCase("20100101123045-0500", 2010, 1, 1, 12, 30, 45, -5, 0)]
        [TestCase("20100101123045+0100", 2010, 1, 1, 12, 30, 45, 1, 0)]
        [TestCase("20100101123045+0000", 2010, 1, 1, 12, 30, 45, 0, 0)]
        [TestCase("20100101123045-1130", 2010, 1, 1, 12, 30, 45, -11, -30)]
        [TestCase("20100701123045-0500", 2010, 7, 1, 12, 30, 45, -5, 0)]
        public void GetAsDate_WithOffset_ConvertsToLocalTime(
            string value, int year, int month, int day, int hour, int minute, int second, int offsetHours, int offsetMinutes)
        {
            // Arrange
            var ts = CreateTs(value);

            // the expected value is converted using the machine's zone, so this test holds in any timezone
            var expected = new DateTimeOffset(
                year, month, day, hour, minute, second, new TimeSpan(offsetHours, offsetMinutes, 0)).LocalDateTime;

            // the same instant in UTC, worked out by hand rather than by converting to local time
            var expectedUtc = new DateTime(year, month, day, hour, minute, second)
                - new TimeSpan(offsetHours, offsetMinutes, 0);

            // Act
            var date = ts.GetAsDate();

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(date, Is.EqualTo(expected));
                Assert.That(date.Kind, Is.EqualTo(DateTimeKind.Local));
                Assert.That(date.ToUniversalTime(), Is.EqualTo(expectedUtc));
            });
        }

        /// <summary>
        /// Earlier versions parsed seconds with an offset using the "zzz" format, which converts to local
        /// time. This pins the result to that original parse so the behaviour cannot change.
        /// </summary>
        [TestCase("20100101123045+0100")]
        [TestCase("20100101123045-0500")]
        [TestCase("20100101123045+0000")]
        [TestCase("20100701123045+0530")]
        public void GetAsDate_SecondsWithOffset_MatchesPreviousBehaviour(string value)
        {
            // Arrange
            var ts = CreateTs(value);
            var expected = DateTime.ParseExact(
                value, "yyyyMMddHHmmsszzz", CultureInfo.InvariantCulture, DateTimeStyles.NoCurrentDateDefault);

            // Act
            var date = ts.GetAsDate();

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(date, Is.EqualTo(expected));
                Assert.That(date.Kind, Is.EqualTo(expected.Kind));
            });
        }

        [Test]
        public void GetAsDate_FractionalSecondsWithOffset_ConvertsToLocalTime()
        {
            // Arrange
            var ts = CreateTs("20100101123045.1234-0500");
            var expected = new DateTimeOffset(
                new DateTime(2010, 1, 1, 12, 30, 45).AddTicks(1234000), TimeSpan.FromHours(-5)).LocalDateTime;

            // Act
            var date = ts.GetAsDate();

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(date, Is.EqualTo(expected));
                Assert.That(date.Kind, Is.EqualTo(DateTimeKind.Local));
            });
        }

        [TestCase(null)]
        [TestCase("")]
        public void GetAsDate_NullOrEmpty_ReturnsMinValue(string value)
        {
            // Arrange
            var ts = CreateTs(value);

            // Act
            var date = ts.GetAsDate();

            // Assert
            Assert.That(date, Is.EqualTo(DateTime.MinValue));
        }

        [TestCase("20100101-05")]
        [TestCase("20100101-05000")]
        [TestCase("20100101-2500")]
        [TestCase("20100101-0560")]
        [TestCase("20100101+-500")]
        public void GetAsDate_InvalidOffset_ThrowsHL7Exception(string value)
        {
            // Arrange
            var ts = CreateTs(value);

            // Act / Assert
            Assert.That(() => ts.GetAsDate(), Throws.TypeOf<HL7Exception>());
        }

        [TestCase("2010", 2010, 1, 1, 0)]
        [TestCase("201007", 2010, 7, 1, 0)]
        [TestCase("2010070112", 2010, 7, 1, 12)]
        public void GetAsDate_ReducedPrecision_DefaultsMissingPartsAndKeepsValue(
            string value, int year, int month, int day, int hour)
        {
            // Arrange
            var ts = CreateTs(value);

            // Act
            var date = ts.GetAsDate();

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(date, Is.EqualTo(new DateTime(year, month, day, hour, 0, 0)));
                Assert.That(date.Kind, Is.EqualTo(DateTimeKind.Unspecified));
                Assert.That(ts.Value, Is.EqualTo(value));
            });
        }

        /// <summary>
        /// Earlier versions parsed with <c>DateTime.ParseExact</c>, which accepted a colon in the offset and a
        /// decimal point with no digits. These values must keep their old result.
        /// </summary>
        [TestCase("20100101123045+01:00", "yyyyMMddHHmmsszzz")]
        [TestCase("20100701123045-05:30", "yyyyMMddHHmmsszzz")]
        [TestCase("20100101123045+1:00", "yyyyMMddHHmmsszzz")]
        [TestCase("20100101123045.", "yyyyMMddHHmmss.FFFF")]
        [TestCase("20100101123045.1234", "yyyyMMddHHmmss.FFFF")]
        public void GetAsDate_LegacyForms_MatchPreviousBehaviour(string value, string format)
        {
            // Arrange
            var ts = CreateTs(value);
            var expected = DateTime.ParseExact(
                value, format, CultureInfo.InvariantCulture, DateTimeStyles.NoCurrentDateDefault);

            // Act
            var date = ts.GetAsDate();

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(date, Is.EqualTo(expected));
                Assert.That(date.Kind, Is.EqualTo(expected.Kind));
                Assert.That(ts.Value, Is.EqualTo(value));
            });
        }

        [TestCase("20100101123045.12345")]
        [TestCase("2010010112304")]
        [TestCase("20101301")]
        [TestCase("not a date")]
        [TestCase("\"\"")]
        public void GetAsDate_InvalidValue_ThrowsHL7Exception(string value)
        {
            // Arrange
            var ts = CreateTs(value);

            // Act / Assert
            Assert.That(() => ts.GetAsDate(), Throws.TypeOf<HL7Exception>());
        }

        [Test]
        public void GetAsDate_InvalidValue_NamesTypeAndKeepsCauseButNotValue()
        {
            // Arrange
            var ts = CreateTs("20101301");

            // Act
            var exception = Assert.Throws<HL7Exception>(() => ts.GetAsDate());

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(exception.Message, Does.Contain(nameof(TSComponentOne)));
                Assert.That(exception.Message, Does.Not.Contain("20101301"));
                Assert.That(exception.InnerException, Is.TypeOf<DataTypeException>());
            });
        }

        /// <summary>
        /// HL7 dates and times are digits only, so values with spaces are rejected, as they were before.
        /// </summary>
        [TestCase("2010 101")]
        [TestCase("20100101120 ")]
        [TestCase("2010010112 0")]
        [TestCase("20100101 1230")]
        [TestCase("201001011230+ 500")]
        public void GetAsDate_ValueWithWhitespace_ThrowsHL7Exception(string value)
        {
            // Arrange
            var ts = CreateTs(value);

            // Act / Assert
            Assert.That(() => ts.GetAsDate(), Throws.TypeOf<HL7Exception>());
        }

        /// <summary>
        /// Every real time zone is within 12 hours behind UTC, so these local results are past
        /// <see cref="DateTime.MaxValue"/> on any machine. They must throw rather than be clamped.
        /// </summary>
        [TestCase("99991231235959-1400")]
        [TestCase("99991231235959-1300")]
        public void GetAsDate_LocalResultAfterMaxValue_ThrowsHL7Exception(string value)
        {
            // Arrange
            var ts = CreateTs(value);

            // Act / Assert
            Assert.That(() => ts.GetAsDate(), Throws.TypeOf<HL7Exception>());
        }

        /// <summary>
        /// Before the conversion was done by hand, these came back clamped to <see cref="DateTime.MaxValue"/>
        /// or <see cref="DateTime.MinValue"/>, or threw where the earlier code gave a value.
        /// </summary>
        [TestCase("99991231235959+0000", "+05:30")]
        [TestCase("99991231200000+0000", "+05:30")]
        [TestCase("00010101+0000", "-05:00")]
        [TestCase("00010101000000+0000", "-00:01")]
        public void GetAsDate_LocalResultOutsideRangeInZone_ThrowsHL7Exception(string value, string zoneOffset)
        {
            // Arrange
            var ts = CreateTs(value);

            // Act / Assert
            Assert.That(() => ts.GetAsDate(FixedZone(zoneOffset)), Throws.TypeOf<HL7Exception>());
        }

        [TestCase("99991231235959-0500", "-05:00", 23, 59, 59)]
        [TestCase("99991231123045-1200", "-05:00", 19, 30, 45)]
        [TestCase("99991231235959-0001", "-05:00", 19, 0, 59)]
        public void GetAsDate_TimeInUtcAfterMaxValueInZone_MatchesMaster(
            string value, string zoneOffset, int hour, int minute, int second)
        {
            // Arrange
            var ts = CreateTs(value);

            // Act
            var date = ts.GetAsDate(FixedZone(zoneOffset));

            // Assert
            Assert.That(date, Is.EqualTo(new DateTime(9999, 12, 31, hour, minute, second)));
        }

        /// <summary>
        /// 05:30 and 06:30 UTC on 7 November 2010 are both 01:30 in the test zone, first in daylight saving
        /// time and then in standard time. Each must use the offset at its own instant.
        /// </summary>
        [TestCase("20101107053000+0000", 2010, 11, 7, 1, 30)]
        [TestCase("20101107063000+0000", 2010, 11, 7, 1, 30)]
        [TestCase("20101107003000-0400", 2010, 11, 7, 0, 30)]
        [TestCase("20101107013000-0500", 2010, 11, 7, 1, 30)]
        [TestCase("20100314070000+0000", 2010, 3, 14, 3, 0)]
        public void GetAsDate_InstantAroundClockChangeInZone_UsesOffsetAtThatInstant(
            string value, int year, int month, int day, int hour, int minute)
        {
            // Arrange
            var ts = CreateTs(value);

            // Act
            var date = ts.GetAsDate(EasternZone);

            // Assert
            Assert.That(date, Is.EqualTo(new DateTime(year, month, day, hour, minute, 0)));
        }

        /// <summary>
        /// A local time that occurs twice must still convert back to the instant it came from. On a machine
        /// with daylight saving time this checks that the result keeps the flag that marks which of the two
        /// it is. On a machine in UTC it checks the plain conversion.
        /// </summary>
        [TestCase("20101107053000+0000")]
        [TestCase("20101107063000+0000")]
        [TestCase("20101031003000+0000")]
        [TestCase("20101031013000+0000")]
        [TestCase("20100404153000+0000")]
        [TestCase("20100404163000+0000")]
        public void GetAsDate_InstantAroundClockChange_ConvertsBackToSameInstant(string value)
        {
            // Arrange
            var ts = CreateTs(value);
            var instant = DateTime.ParseExact(
                value.Substring(0, 14), "yyyyMMddHHmmss", CultureInfo.InvariantCulture, DateTimeStyles.None);

            // Act
            var date = ts.GetAsDate();

            // Assert
            Assert.That(date.ToUniversalTime(), Is.EqualTo(instant));
        }

        [TestCase("20100101123045.1 ")]
        [TestCase("20100101123045.1e0")]
        [TestCase("201001011230450.5")]
        [TestCase("2010010112304500.5")]
        public void GetAsDate_InvalidFraction_ThrowsHL7Exception(string value)
        {
            // Arrange
            var ts = CreateTs(value);

            // Act / Assert
            Assert.That(() => ts.GetAsDate(), Throws.TypeOf<HL7Exception>());
        }

        [TestCase("ar-SA", "20100101-1000")]
        [TestCase("ar-SA", "20100101-1200")]
        [TestCase("ar-SA", "2010-1000")]
        [TestCase("he-IL", "20100101-1000")]
        [TestCase("fa-IR", "20100101-1200")]
        public void GetAsDate_NegativeOffsetInCultureWithBidiMark_ConvertsToLocalTime(string cultureName, string value)
        {
            // Arrange
            var ts = CreateTs(value);
            var expected = ts.GetAsDateTimeOffset().LocalDateTime;

            // Act
            var date = default(DateTime);
            RunInCulture(cultureName, () => date = ts.GetAsDate());

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(date, Is.EqualTo(expected));
                Assert.That(date.Kind, Is.EqualTo(DateTimeKind.Local));
            });
        }

        [TestCase("de-DE")]
        [TestCase("fr-FR")]
        public void GetAsDate_AfterSetDateSecondPrecisionInCommaDecimalCulture_KeepsFraction(string cultureName)
        {
            // Arrange
            var ts = CreateTs(null);

            // Act
            var date = default(DateTime);
            RunInCulture(cultureName, () =>
            {
                ts.SetDateSecondPrecision(2010, 1, 1, 12, 30, 45.5f);
                date = ts.GetAsDate();
            });

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(ts.Value, Is.EqualTo("20100101123045.5"));
                Assert.That(date, Is.EqualTo(new DateTime(2010, 1, 1, 12, 30, 45, 500)));
            });
        }

        [TestCase("th-TH")]
        [TestCase("fa-IR")]
        public void GetAsDate_AfterSetLongDateInNonGregorianCulture_RoundTrips(string cultureName)
        {
            // Arrange
            var ts = CreateTs(null);
            var expected = new DateTime(2010, 1, 1, 12, 30, 0);

            // Act
            var date = default(DateTime);
            RunInCulture(cultureName, () =>
            {
                ts.SetLongDate(expected);
                date = ts.GetAsDate();
            });

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(ts.Value, Is.EqualTo("201001011230"));
                Assert.That(date, Is.EqualTo(expected));
            });
        }

        /// <summary>
        /// The same values as <c>DateTypeTest26</c> in NHapi.NUnit, checking the kind as well.
        /// </summary>
        [TestCase("20230211140114.0000+0800", 2023, 2, 11, 14, 1, 14, 0, 8, 0)]
        [TestCase("20230211140114.1234+0800", 2023, 2, 11, 14, 1, 14, 1234000, 8, 0)]
        [TestCase("20230211140114.5-0530", 2023, 2, 11, 14, 1, 14, 5000000, -5, -30)]
        [TestCase("202302111401+0800", 2023, 2, 11, 14, 1, 0, 0, 8, 0)]
        [TestCase("2023021114+0800", 2023, 2, 11, 14, 0, 0, 0, 8, 0)]
        [TestCase("20230211+0800", 2023, 2, 11, 0, 0, 0, 0, 8, 0)]
        public void GetAsDate_DtmPrecisionsWithOffset_ReturnLocalKind(
            string value, int year, int month, int day, int hour, int minute, int second, long ticks, int offsetHours, int offsetMinutes)
        {
            // Arrange
            var ts = CreateTs(value);
            var expectedUtc = new DateTime(year, month, day, hour, minute, second).AddTicks(ticks)
                - new TimeSpan(offsetHours, offsetMinutes, 0);

            // Act
            var date = ts.GetAsDate();

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(date.Kind, Is.EqualTo(DateTimeKind.Local));
                Assert.That(date.ToUniversalTime(), Is.EqualTo(expectedUtc));
            });
        }

        [TestCase("2023021114", 2023, 2, 11, 14)]
        [TestCase("202302", 2023, 2, 1, 0)]
        [TestCase("2023", 2023, 1, 1, 0)]
        public void GetAsDate_DtmPrecisionsWithoutOffset_ReturnUnspecifiedKind(
            string value, int year, int month, int day, int hour)
        {
            // Arrange
            var ts = CreateTs(value);

            // Act
            var date = ts.GetAsDate();

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(date, Is.EqualTo(new DateTime(year, month, day, hour, 0, 0)));
                Assert.That(date.Kind, Is.EqualTo(DateTimeKind.Unspecified));
            });
        }
        #endregion

        #region GetAsDateTimeOffset
        [TestCase("20100101-0500", 2010, 1, 1, 0, 0, 0, -5, 0)]
        [TestCase("20100101+0100", 2010, 1, 1, 0, 0, 0, 1, 0)]
        [TestCase("201001011230-0500", 2010, 1, 1, 12, 30, 0, -5, 0)]
        [TestCase("20100101123045-0500", 2010, 1, 1, 12, 30, 45, -5, 0)]
        [TestCase("20100101123045+0530", 2010, 1, 1, 12, 30, 45, 5, 30)]
        [TestCase("20100101123045-0330", 2010, 1, 1, 12, 30, 45, -3, -30)]
        [TestCase("20100101123045+0000", 2010, 1, 1, 12, 30, 45, 0, 0)]
        [TestCase("20100101123045-0000", 2010, 1, 1, 12, 30, 45, 0, 0)]
        public void GetAsDateTimeOffset_WithOffset_PreservesOffset(
            string value, int year, int month, int day, int hour, int minute, int second, int offsetHours, int offsetMinutes)
        {
            // Arrange
            var ts = CreateTs(value);
            var expected = new DateTimeOffset(
                year, month, day, hour, minute, second, new TimeSpan(offsetHours, offsetMinutes, 0));
            var expectedUtc = new DateTime(year, month, day, hour, minute, second)
                - new TimeSpan(offsetHours, offsetMinutes, 0);

            // Act
            var date = ts.GetAsDateTimeOffset();

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(date.DateTime, Is.EqualTo(expected.DateTime));
                Assert.That(date.Offset, Is.EqualTo(expected.Offset));
                Assert.That(date.UtcDateTime, Is.EqualTo(expectedUtc));
            });
        }

        [TestCase("20100101", 2010, 1, 1, 0, 0, 0)]
        [TestCase("20100701", 2010, 7, 1, 0, 0, 0)]
        [TestCase("20100101123045", 2010, 1, 1, 12, 30, 45)]
        [TestCase("20100701123045", 2010, 7, 1, 12, 30, 45)]
        public void GetAsDateTimeOffset_WithoutOffset_UsesLocalOffsetAtThatDate(
            string value, int year, int month, int day, int hour, int minute, int second)
        {
            // Arrange
            var ts = CreateTs(value);
            var expectedDateTime = new DateTime(year, month, day, hour, minute, second);

            // worked out from the machine's conversion to UTC rather than by asking for the offset, so this
            // test holds in any timezone. GetAsDateTimeOffset_WithoutOffset_UsesZoneOffsetAtThatDate checks
            // known offsets.
            var expectedOffset = expectedDateTime - TimeZoneInfo.ConvertTimeToUtc(expectedDateTime, TimeZoneInfo.Local);

            // Act
            var date = ts.GetAsDateTimeOffset();

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(date.DateTime, Is.EqualTo(expectedDateTime));
                Assert.That(date.Offset, Is.EqualTo(expectedOffset));
                Assert.That(ts.Value, Is.EqualTo(value));
            });
        }

        [TestCase(null)]
        [TestCase("")]
        public void GetAsDateTimeOffset_NullOrEmpty_ReturnsMinValue(string value)
        {
            // Arrange
            var ts = CreateTs(value);

            // Act
            var date = ts.GetAsDateTimeOffset();

            // Assert
            Assert.That(date, Is.EqualTo(DateTimeOffset.MinValue));
        }

        /// <summary>
        /// Uses a zone with daylight saving time from the second Sunday in March to the first Sunday in
        /// November. 01:30 on 7 November 2010 occurs twice and is taken as standard time, as Java HAPI's
        /// GregorianCalendar does.
        /// </summary>
        [TestCase("20100101", -5)]
        [TestCase("20100701", -4)]
        [TestCase("20100101123045", -5)]
        [TestCase("20100701123045", -4)]
        [TestCase("20101107013000", -5)]
        public void GetAsDateTimeOffset_WithoutOffset_UsesZoneOffsetAtThatDate(string value, int offsetHours)
        {
            // Arrange
            var ts = CreateTs(value);

            // Act
            var date = ts.GetAsDateTimeOffset(EasternZone);

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(date.Offset, Is.EqualTo(TimeSpan.FromHours(offsetHours)));
                Assert.That(ts.Value, Is.EqualTo(value));
            });
        }

        [TestCase("20100101-2300")]
        [TestCase("20100101-0560")]
        public void GetAsDateTimeOffset_Invalid_ThrowsHL7Exception(string value)
        {
            // Arrange
            var ts = CreateTs(value);

            // Act / Assert
            Assert.That(() => ts.GetAsDateTimeOffset(), Throws.TypeOf<HL7Exception>());
        }

        [TestCase("20100101-2300")]
        [TestCase("20101301")]
        [TestCase("99991231235959-0500")]
        public void GetAsDateTimeOffset_Invalid_NamesTypeAndKeepsCauseButNotValue(string value)
        {
            // Arrange
            var ts = CreateTs(value);

            // Act
            var exception = Assert.Throws<HL7Exception>(() => ts.GetAsDateTimeOffset());

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(exception.Message, Does.Contain(nameof(TSComponentOne)));
                Assert.That(exception.Message, Does.Not.Contain(value));
                Assert.That(exception.InnerException, Is.TypeOf<DataTypeException>());
            });
        }

        [TestCase("2010+0530", 2010, 1, 1, 0, 5, 30)]
        [TestCase("201007-0400", 2010, 7, 1, 0, -4, 0)]
        [TestCase("2010070112+0100", 2010, 7, 1, 12, 1, 0)]
        [TestCase("20100701120000+01:00", 2010, 7, 1, 12, 1, 0)]
        public void GetAsDateTimeOffset_ReducedPrecisionAndLegacyOffsets_KeepOffset(
            string value, int year, int month, int day, int hour, int offsetHours, int offsetMinutes)
        {
            // Arrange
            var ts = CreateTs(value);
            var expected = new DateTimeOffset(year, month, day, hour, 0, 0, new TimeSpan(offsetHours, offsetMinutes, 0));

            // Act
            var date = ts.GetAsDateTimeOffset();

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(date.DateTime, Is.EqualTo(expected.DateTime));
                Assert.That(date.Offset, Is.EqualTo(expected.Offset));
            });
        }
        #endregion

        #region HasOffset
        [TestCase("2010", false)]
        [TestCase("20100101", false)]
        [TestCase("20100101123045", false)]
        [TestCase("20100101-0500", true)]
        [TestCase("2010070112+0100", true)]
        [TestCase("20100101123045-0000", true)]
        [TestCase("20100101123045+0000", true)]
        [TestCase("20100101123045+01:00", true)]
        [TestCase("20100101123045+1:00", true)]
        [TestCase("20100101123045.+0100", true)]
        [TestCase(null, false)]
        [TestCase("", false)]
        [TestCase("\"\"", false)]
        [TestCase("not a date", false)]
        [TestCase("20100101+1400", true)]
        [TestCase("20100101-1400", true)]
        [TestCase("20100101+1401", false)]
        [TestCase("20100101+1500", false)]
        [TestCase("20100101123045+2359", false)]
        [TestCase("20100101123045-2300", false)]
        [TestCase("-0500", false)]
        [TestCase("+01:00", false)]
        public void HasOffset_DoesNotChangeValue(string value, bool expected)
        {
            // Arrange
            var ts = CreateTs(value);

            // Act
            var hasOffset = ts.HasOffset;

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(hasOffset, Is.EqualTo(expected));
                Assert.That(ts.Value, Is.EqualTo(value));
            });
        }

        [Test]
        public void HasOffset_AfterReadingGMTOffset_StillReportsOffset()
        {
            // Arrange
            var ts = CreateTs("20100101123045-0000");
            _ = ts.GMTOffset;

            // Act / Assert
            Assert.That(ts.HasOffset, Is.True);
        }
        #endregion

        #region Value
        [Test]
        public void Value_SetToNull_ReturnsNull()
        {
            // Arrange
            var sut = new TSComponentOne(null) { Value = null };

            // Act / Assert
            Assert.That(sut.Value, Is.Null);
        }

        [Test]
        public void Value_SetToEmptyString_ReturnsEmptyString()
        {
            // Arrange
            var sut = new TSComponentOne(null) { Value = string.Empty };

            // Act / Assert
            Assert.That(sut.Value, Is.EqualTo(string.Empty));
        }

        [Test]
        public void Value_DateAndHourMinute_ParsesAllFields()
        {
            // Arrange
            var sut = new TSComponentOne(null) { Value = "200607041315" };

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
        public void Value_DateTimeWithSeconds_ParsesSecondAndFractSecond()
        {
            // Arrange
            var sut = new TSComponentOne(null) { Value = "20060704131530.5" };

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(sut.Second, Is.EqualTo(30));
                Assert.That(sut.FractSecond, Is.EqualTo(0.5f).Within(0.0001f));
            });
        }

        [Test]
        public void Value_WithPositiveGMTOffset_ParsesGMTOffset()
        {
            // Arrange
            var sut = new TSComponentOne(null) { Value = "200607041315+0500" };

            // Assert
            Assert.That(sut.GMTOffset, Is.EqualTo(500));
        }

        [Test]
        public void Value_SetAfterDetailInitialised_UpdatesDetail()
        {
            // Arrange -- access Year to trigger lazy Detail creation
            var sut = new TSComponentOne(null) { Value = "20060704" };
            _ = sut.Year;

            // Act -- update value after Detail already exists
            sut.Value = "20100101";

            // Assert
            Assert.That(sut.Year, Is.EqualTo(2010));
        }

        [TestCase("202402291230+0100", "202513")]
        [TestCase("202402291230+0100", "20250431")]
        [TestCase("202402291230+0100", "2025043013x0")]
        [TestCase("202402291230+0100", "20250430+2500")]
        [TestCase("202402291230+0100", "202504301")]
        [TestCase("202402291230+0100", "2025+050")]
        [TestCase("20240229", "202504302460")]
        [TestCase("2024+0100", "202504301300+0x00")]
        public void Value_InvalidValueAfterReadingParts_LeavesEarlierValueAndParts(string earlier, string invalid)
        {
            // Arrange -- reading a part makes the detail object, which then holds the value
            var ts = CreateTs(earlier);
            _ = ts.Year;

            // Act
            Assert.That(() => ts.Value = invalid, Throws.TypeOf<DataTypeException>());

            // Assert
            AssertSameParts(ts, CreateTs(earlier));
        }
        #endregion

        #region Offset
        [Test]
        public void Offset_ValidOffset_SetsGMTOffset()
        {
            // Arrange
            var sut = new TSComponentOne(null);

            // Act
            sut.Offset = 500;

            // Assert
            Assert.That(sut.GMTOffset, Is.EqualTo(500));
        }

        [TestCase("202402291230", 2500)]
        [TestCase("202402291230+0100", 60)]
        [TestCase("20240229", 2500)]
        public void Offset_InvalidOffset_LeavesEarlierValueAndParts(string earlier, int invalid)
        {
            // Arrange
            var ts = CreateTs(earlier);

            // Act
            Assert.That(() => ts.Offset = invalid, Throws.TypeOf<DataTypeException>());

            // Assert
            AssertSameParts(ts, CreateTs(earlier));
        }
        #endregion

        #region SetDatePrecision
        [Test]
        public void SetDatePrecision_ValidDate_SetsValue()
        {
            // Arrange
            var sut = new TSComponentOne(null);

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
            var sut = new TSComponentOne(null);

            // Act / Assert
            Assert.That(() => sut.SetDatePrecision(2006, 13, 1), Throws.TypeOf<DataTypeException>());
        }

        [TestCase("202402291230+0100", 31)]
        public void SetDatePrecision_InvalidDay_LeavesEarlierValueAndParts(string earlier, int day)
        {
            // Arrange
            var ts = CreateTs(earlier);

            // Act
            Assert.That(() => ts.SetDatePrecision(2025, 4, day), Throws.TypeOf<DataTypeException>());

            // Assert
            AssertSameParts(ts, CreateTs(earlier));
        }
        #endregion

        #region SetDateMinutePrecision
        [Test]
        public void SetDateMinutePrecision_ValidInput_SetsDateAndTime()
        {
            // Arrange
            var sut = new TSComponentOne(null);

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

        [TestCase("202402291230+0100", 31, 13, 45)]
        [TestCase("202402291230+0100", 30, 24, 0)]
        [TestCase("202402291230+0100", 30, 13, 60)]
        public void SetDateMinutePrecision_InvalidPart_LeavesEarlierValueAndParts(string earlier, int day, int hour, int minute)
        {
            // Arrange
            var ts = CreateTs(earlier);

            // Act
            Assert.That(() => ts.SetDateMinutePrecision(2025, 4, day, hour, minute), Throws.TypeOf<DataTypeException>());

            // Assert
            AssertSameParts(ts, CreateTs(earlier));
        }
        #endregion

        #region SetDateSecondPrecision
        [Test]
        public void SetDateSecondPrecision_ValidInput_SetsAllFields()
        {
            // Arrange
            var sut = new TSComponentOne(null);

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

        [TestCase("202402291230+0100", 31, 13, 45, 0F)]
        [TestCase("202402291230+0100", 30, 13, 60, 0F)]
        [TestCase("202402291230+0100", 30, 13, 45, 60F)]
        public void SetDateSecondPrecision_InvalidPart_LeavesEarlierValueAndParts(string earlier, int day, int hour, int minute, float second)
        {
            // Arrange
            var ts = CreateTs(earlier);

            // Act
            Assert.That(() => ts.SetDateSecondPrecision(2025, 4, day, hour, minute, second), Throws.TypeOf<DataTypeException>());

            // Assert
            AssertSameParts(ts, CreateTs(earlier));
        }
        #endregion

        #region SetShortDate
        [Test]
        public void SetShortDate_ValidDate_SetsValueInShortFormat()
        {
            // Arrange
            var sut = new TSComponentOne(null);
            var date = new DateTime(2006, 7, 4, 13, 15, 30);

            // Act
            sut.SetShortDate(date);

            // Assert
            Assert.That(sut.Value, Is.EqualTo("20060704"));
        }
        #endregion

        #region SetLongDate
        [Test]
        public void SetLongDate_ValidDate_SetsValueInLongFormat()
        {
            // Arrange
            var sut = new TSComponentOne(null);
            var date = new DateTime(2006, 7, 4, 13, 15, 0);

            // Act
            sut.SetLongDate(date);

            // Assert
            Assert.That(sut.Value, Is.EqualTo("200607041315"));
        }
        #endregion

        #region SetLongDateWithSecond
        [Test]
        public void SetLongDateWithSecond_ValidDate_SetsValueWithSecond()
        {
            // Arrange
            var sut = new TSComponentOne(null);
            var date = new DateTime(2006, 7, 4, 13, 15, 30);

            // Act
            sut.SetLongDateWithSecond(date);

            // Assert
            Assert.That(sut.Value, Is.EqualTo("20060704131530"));
        }
        #endregion

        #region SetLongDateWithFractionOfSecond
        [Test]
        public void SetLongDateWithFractionOfSecond_ValidDate_SetsValueWithFraction()
        {
            // Arrange
            var sut = new TSComponentOne(null);
            var date = new DateTime(2006, 7, 4, 13, 15, 30, 500);

            // Act
            sut.SetLongDateWithFractionOfSecond(date);

            // Assert
            Assert.That(sut.Value, Does.StartWith("20060704131530"));
        }
        #endregion

        #region Set
        [Test]
        public void Set_CustomFormat_SetsValueInThatFormat()
        {
            // Arrange
            var sut = new TSComponentOne(null);
            var date = new DateTime(2006, 7, 4);

            // Act
            sut.Set(date, "yyyyMMdd");

            // Assert
            Assert.That(sut.Value, Is.EqualTo("20060704"));
        }
        #endregion

        #region Obsolete
        [Test]
        public void ObsoleteSetDatePrecision_DelegatesToNonObsolete()
        {
            // Arrange
            var sut = new TSComponentOne(null);

            // Act
#pragma warning disable CS0618
            sut.setDatePrecision(2006, 7, 4);
#pragma warning restore CS0618

            // Assert
            Assert.That(sut.Day, Is.EqualTo(4));
        }

        [Test]
        public void ObsoleteSetDateMinutePrecision_DelegatesToNonObsolete()
        {
            // Arrange
            var sut = new TSComponentOne(null);

            // Act
#pragma warning disable CS0618
            sut.setDateMinutePrecision(2006, 7, 4, 13, 15);
#pragma warning restore CS0618

            // Assert
            Assert.That(sut.Minute, Is.EqualTo(15));
        }

        [Test]
        public void ObsoleteSetDateSecondPrecision_DelegatesToNonObsolete()
        {
            // Arrange
            var sut = new TSComponentOne(null);

            // Act
#pragma warning disable CS0618
            sut.setDateSecondPrecision(2006, 7, 4, 13, 15, 30f);
#pragma warning restore CS0618

            // Assert
            Assert.That(sut.Second, Is.EqualTo(30));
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

        private static TimeZoneInfo FixedZone(string offset)
        {
            var id = "Test " + offset;
            return TimeZoneInfo.CreateCustomTimeZone(
                id, TimeSpan.Parse(offset.TrimStart('+'), CultureInfo.InvariantCulture), id, id);
        }

        private static TSComponentOne CreateTs(string value)
        {
            var message = new GenericMessage.V25(new DefaultModelClassFactory());
            return new TSComponentOne(message) { Value = value };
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

        private static void AssertSameParts(TSComponentOne actual, TSComponentOne expected)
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