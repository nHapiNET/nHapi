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
        public void GetAsDate_InvalidValue_IncludesValueAndCause()
        {
            // Arrange
            var ts = CreateTs("20101301");

            // Act
            var exception = Assert.Throws<HL7Exception>(() => ts.GetAsDate());

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(exception.Message, Does.Contain("20101301"));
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
        public void GetAsDateTimeOffset_Invalid_IncludesValueAndCause(string value)
        {
            // Arrange
            var ts = CreateTs(value);

            // Act
            var exception = Assert.Throws<HL7Exception>(() => ts.GetAsDateTimeOffset());

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(exception.Message, Does.Contain(value));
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
#pragma warning restore SA1201
    }
}