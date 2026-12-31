/*
  SPDX-FileCopyrightText: nHapi contributors
  SPDX-License-Identifier: MPL-2.0
*/

namespace NHapi.Base.NUnit.Model.Primitive
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;

    using global::NUnit.Framework;

    using NHapi.Base.Model.Primitive;

    /// <summary>
    /// Tests for <see cref="CommonDT"/>.
    /// </summary>
    [TestFixture]
    public class CommonDTTests
    {
        [TestCase("2025", 2025, 0, 0)]
        [TestCase("202511", 2025, 11, 0)]
        [TestCase("20251130", 2025, 11, 30)]
        [TestCase("", 0, 0, 0)]
        [TestCase("\"\"", 0, 0, 0)]
        [TestCase(null, 0, 0, 0)]
        public void Value_SetAfterFullDate_ClearsEarlierParts(string value, int year, int month, int day)
        {
            // Arrange
            var dt = new CommonDT("20240229");

            // Act
            dt.Value = value;

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(dt.Value, Is.EqualTo(value));
                Assert.That(dt.Year, Is.EqualTo(year));
                Assert.That(dt.Month, Is.EqualTo(month));
                Assert.That(dt.Day, Is.EqualTo(day));
            });
        }

        [Test]
        public void GetValueAsDate_YearAfterFullDate_ReturnsFirstDayOfYear()
        {
            // Arrange
            var dt = new CommonDT("20240229") { Value = "2025" };

            // Act / Assert
            Assert.That(dt.GetValueAsDate(), Is.EqualTo(new DateTime(2025, 1, 1)));
        }

        [TestCase("20x5")]
        [TestCase("202513")]
        [TestCase("20250431")]
        [TestCase("2025043")]
        public void Value_InvalidValue_LeavesEarlierValueAndParts(string invalid)
        {
            // Arrange
            var dt = new CommonDT("20240229");

            // Act
            Assert.That(() => dt.Value = invalid, Throws.TypeOf<DataTypeException>());

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(dt.Value, Is.EqualTo("20240229"));
                Assert.That(dt.Year, Is.EqualTo(2024));
                Assert.That(dt.Month, Is.EqualTo(2));
                Assert.That(dt.Day, Is.EqualTo(29));
            });
        }

        [TestCaseSource(nameof(InvalidDates))]
        public void InvalidDate_ThrowsItsOwnExceptionUnwrapped(Action act, string expectedMessage)
        {
            // Act
            var exception = Assert.Throws<DataTypeException>(() => act());

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(exception.Message, Does.StartWith(expectedMessage));
                Assert.That(exception.InnerException, Is.Null);
            });
        }

#pragma warning disable SA1201
        private static IEnumerable<TestCaseData> InvalidDates()
        {
            const string invalidLength = "The length of the DT datatype value does not conform";
            const string invalidYear = "The input year value must be four digits long";

            yield return Case(nameof(CommonDT.Value), () => new CommonDT().Value = "2025043", invalidLength);
            yield return Case(nameof(CommonDT.YearPrecision), () => new CommonDT().YearPrecision = 999, invalidYear);
            yield return Case(
                nameof(CommonDT.SetYearMonthPrecision),
                () => new CommonDT().SetYearMonthPrecision(999, 1),
                invalidYear);
            yield return Case(
                nameof(CommonDT.SetYearMonthDayPrecision),
                () => new CommonDT().SetYearMonthDayPrecision(999, 1, 1),
                invalidYear);
            yield return Case(nameof(CommonDT.ToHl7DTFormat), FormatYear999, invalidYear);
        }

        private static TestCaseData Case(string member, Action act, string expectedMessage)
        {
            return new TestCaseData(act, expectedMessage).SetArgDisplayNames(member);
        }

        private static void FormatYear999()
        {
            var calendar = new GregorianCalendar();
            SupportClass.CalendarManager.manager.SetDateTime(calendar, new DateTime(999, 1, 1));
            CommonDT.ToHl7DTFormat(calendar);
        }
#pragma warning restore SA1201
    }
}