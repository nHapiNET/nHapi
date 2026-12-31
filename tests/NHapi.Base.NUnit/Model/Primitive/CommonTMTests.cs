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
    /// Tests for <see cref="CommonTM"/>.
    /// </summary>
    [TestFixture]
    public class CommonTMTests
    {
        #region Value
        [TestCase(" 1")]
        [TestCase("1 ")]
        [TestCase("12 0")]
        [TestCase("1230 5")]
        [TestCase("123045+ 500")]
        [TestCase("123045+0 00")]
        [TestCase("123045+05 0")]
        public void Value_WithWhitespace_ThrowsDataTypeException(string value)
        {
            // Act / Assert
            Assert.That(() => new CommonTM(value), Throws.TypeOf<DataTypeException>());
        }

        [Test]
        public void Value_ShorterValueAfterLongerOne_ClearsEarlierParts()
        {
            // Arrange
            var tm = new CommonTM("123045.5+0100");

            // Act
            tm.Value = "13";

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(tm.Hour, Is.EqualTo(13));
                Assert.That(tm.Minute, Is.EqualTo(0));
                Assert.That(tm.Second, Is.EqualTo(0));
                Assert.That(tm.FractSecond, Is.EqualTo(0));
                Assert.That(tm.GetValueAsTimeSpan(), Is.EqualTo(TimeSpan.FromHours(13)));
                Assert.That(tm.GetGMTOffsetAsTimeSpan(), Is.Null);
            });
        }

        [TestCase("123045.1 ")]
        [TestCase("123045.1e0")]
        [TestCase("123045.5E-1")]
        [TestCase("1230450.5")]
        [TestCase("12304500.5")]
        [TestCase("123045.-1")]
        [TestCase(" 123045.1")]
        public void Value_InvalidFraction_ThrowsDataTypeException(string value)
        {
            // Act / Assert
            Assert.That(() => new CommonTM(value), Throws.TypeOf<DataTypeException>());
        }

        [TestCase("123045.1", 0.1f)]
        [TestCase("123045.1234", 0.1234f)]
        [TestCase("123045.0001+0100", 0.0001f)]
        public void Value_ValidFraction_IsParsed(string value, float fraction)
        {
            // Act
            var tm = new CommonTM(value);

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(tm.FractSecond, Is.EqualTo(fraction));
                Assert.That(tm.Value, Is.EqualTo(value));
            });
        }

        [TestCase("1230", "12x0")]
        [TestCase("1230+0100", "13x0")]
        [TestCase("1230+0100", "1300+0x00")]
        [TestCase("123045.5-0500", "1300+2500")]
        [TestCase("123045.5-0500", "123045.1e0")]
        public void Value_InvalidValue_LeavesEarlierValueAndParts(string earlier, string invalid)
        {
            // Arrange
            var tm = new CommonTM(earlier);
            var expected = new CommonTM(earlier);

            // Act
            Assert.That(() => tm.Value = invalid, Throws.TypeOf<DataTypeException>());

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(tm.Value, Is.EqualTo(earlier));
                Assert.That(tm.Hour, Is.EqualTo(expected.Hour));
                Assert.That(tm.Minute, Is.EqualTo(expected.Minute));
                Assert.That(tm.Second, Is.EqualTo(expected.Second));
                Assert.That(tm.FractSecond, Is.EqualTo(expected.FractSecond));
                Assert.That(tm.GMTOffset, Is.EqualTo(expected.GMTOffset));
                Assert.That(tm.GetGMTOffsetAsTimeSpan(), Is.EqualTo(expected.GetGMTOffsetAsTimeSpan()));
            });
        }

        [Test]
        public void Value_SetToNull_ReturnsNull()
        {
            // Arrange
            var sut = new CommonTM { Value = null };

            // Act / Assert
            Assert.That(sut.Value, Is.Null);
        }

        [Test]
        public void Value_SetToEmptyString_ReturnsNull()
        {
            // Arrange
            var sut = new CommonTM { Value = string.Empty };

            // Act / Assert -- getter returns null when stored value is empty (getter skips empty values)
            Assert.That(sut.Value, Is.Null);
        }

        [Test]
        public void Value_SetToQuotedEmptyString_ReturnsQuotedEmpty()
        {
            // Arrange
            var sut = new CommonTM { Value = "\"\"" };

            // Act / Assert
            Assert.That(sut.Value, Is.EqualTo("\"\""));
        }

        [Test]
        public void Value_ValidHourOnly_ParsesHour()
        {
            // Arrange
            var sut = new CommonTM { Value = "13" };

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(sut.Hour, Is.EqualTo(13));
                Assert.That(sut.Value, Is.EqualTo("13"));
            });
        }

        [Test]
        public void Value_ValidHourMinute_ParsesHourAndMinute()
        {
            // Arrange
            var sut = new CommonTM { Value = "1345" };

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(sut.Hour, Is.EqualTo(13));
                Assert.That(sut.Minute, Is.EqualTo(45));
                Assert.That(sut.Value, Is.EqualTo("1345"));
            });
        }

        [Test]
        public void Value_ValidHourMinuteSecond_ParsesAll()
        {
            // Arrange
            var sut = new CommonTM { Value = "134530" };

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(sut.Hour, Is.EqualTo(13));
                Assert.That(sut.Minute, Is.EqualTo(45));
                Assert.That(sut.Second, Is.EqualTo(30));
                Assert.That(sut.Value, Is.EqualTo("134530"));
            });
        }

        [Test]
        public void Value_ValidWithFractionalSeconds_ParsesFractSecond()
        {
            // Arrange
            var sut = new CommonTM { Value = "134530.5" };

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(sut.Second, Is.EqualTo(30));
                Assert.That(sut.FractSecond, Is.EqualTo(0.5f).Within(0.0001f));
            });
        }

        [Test]
        public void Value_WithPositiveGMTOffset_ParsesOffset()
        {
            // Arrange
            var sut = new CommonTM { Value = "134530+0500" };

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(sut.Hour, Is.EqualTo(13));
                Assert.That(sut.GMTOffset, Is.EqualTo(500));
                Assert.That(sut.Value, Does.Contain("+0500"));
            });
        }

        [Test]
        public void Value_WithNegativeGMTOffset_ParsesNegativeOffset()
        {
            // Arrange
            var sut = new CommonTM { Value = "134530-0500" };

            // Assert
            Assert.That(sut.GMTOffset, Is.EqualTo(-500));
        }

        [Test]
        public void Value_InvalidLength_ThrowsDataTypeException()
        {
            // Arrange
            var sut = new CommonTM();

            // Act / Assert
            Assert.That(() => sut.Value = "1", Throws.TypeOf<DataTypeException>());
        }

        [Test]
        public void Value_InvalidHour_ThrowsDataTypeException()
        {
            // Arrange
            var sut = new CommonTM();

            // Act / Assert
            Assert.That(() => sut.Value = "24", Throws.TypeOf<DataTypeException>());
        }

        [Test]
        public void Value_InvalidMinute_ThrowsDataTypeException()
        {
            // Arrange
            var sut = new CommonTM();

            // Act / Assert
            Assert.That(() => sut.Value = "1360", Throws.TypeOf<DataTypeException>());
        }

        [Test]
        public void Value_InvalidSecond_ThrowsDataTypeException()
        {
            // Arrange
            var sut = new CommonTM();

            // Act / Assert
            Assert.That(() => sut.Value = "136060", Throws.TypeOf<DataTypeException>());
        }

        [Test]
        public void Value_InvalidOffsetLength_ThrowsDataTypeException()
        {
            // Arrange
            var sut = new CommonTM();

            // Act / Assert -- offset should be 5 chars (sign + 4 digits), "+05" is invalid
            Assert.That(() => sut.Value = "13+05", Throws.TypeOf<DataTypeException>());
        }

        [Test]
        public void Value_InvalidOffsetHour_ThrowsDataTypeException()
        {
            // Arrange
            var sut = new CommonTM();

            // Act / Assert -- offset hour 25 is invalid
            Assert.That(() => sut.Value = "134530+2500", Throws.TypeOf<DataTypeException>());
        }

        [Test]
        public void Value_InvalidOffsetMinute_ThrowsDataTypeException()
        {
            // Arrange
            var sut = new CommonTM();

            // Act / Assert -- offset minute 60 is invalid
            Assert.That(() => sut.Value = "134530+0060", Throws.TypeOf<DataTypeException>());
        }

        [Test]
        public void DefaultConstructor_InitialisesPartsToZeroAndGMTOffsetToNotSetValue()
        {
            // Arrange / Act
            var sut = new CommonTM();

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(sut.Hour, Is.EqualTo(0));
                Assert.That(sut.Minute, Is.EqualTo(0));
                Assert.That(sut.Second, Is.EqualTo(0));
                Assert.That(sut.FractSecond, Is.EqualTo(0f));
                Assert.That(sut.GMTOffset, Is.EqualTo(CommonTM.GMTOffsetNotSetValue));
                Assert.That(sut.Value, Is.Null);
            });
        }
        #endregion

        #region GMTOffset
        [TestCase("13")]
        [TestCase("1230")]
        [TestCase("123045.5")]
        public void GMTOffset_ValueWithoutOffset_IsNotSetValue(string value)
        {
            // A deliberate change from earlier versions and Java HAPI, which returned 0 here, so a
            // time without an offset could not be told apart from +0000.

            // Act / Assert
            Assert.That(new CommonTM(value).GMTOffset, Is.EqualTo(CommonTM.GMTOffsetNotSetValue));
        }
        #endregion

        #region Offset
        [TestCase("ar-SA", -1000, -10)]
        [TestCase("ar-SA", -1200, -12)]
        [TestCase("he-IL", -1000, -10)]
        [TestCase("he-IL", -1200, -12)]
        [TestCase("fa-IR", -1000, -10)]
        [TestCase("fa-IR", -1200, -12)]
        public void Offset_NegativeOffsetInCultureWithBidiMark_IsAccepted(
            string cultureName, int offset, int offsetHours)
        {
            // Arrange
            var tm = new CommonTM();

            // Act
            RunInCulture(cultureName, () => tm.Offset = offset);

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(tm.GMTOffset, Is.EqualTo(offset));
                Assert.That(tm.GetGMTOffsetAsTimeSpan(), Is.EqualTo(TimeSpan.FromHours(offsetHours)));
            });
        }

        [TestCase(500)]
        [TestCase(-300)]
        [TestCase(0)]
        public void Offset_ValidOffset_SetsGMTOffset(int offset)
        {
            // Arrange
            var sut = new CommonTM { Value = "13" };

            // Act
            sut.Offset = offset;

            // Assert
            Assert.That(sut.GMTOffset, Is.EqualTo(offset));
        }

        [Test]
        public void Offset_InvalidHourInOffset_ThrowsDataTypeException()
        {
            // Arrange
            var sut = new CommonTM();

            // Act / Assert -- 2500 means hour=25 which is invalid
            Assert.That(() => sut.Offset = 2500, Throws.TypeOf<DataTypeException>());
        }

        [Test]
        public void Offset_InvalidMinuteInOffset_ThrowsDataTypeException()
        {
            // Arrange
            var sut = new CommonTM();

            // Act / Assert -- 0060 means minute=60 which is invalid
            Assert.That(() => sut.Offset = 60, Throws.TypeOf<DataTypeException>());
        }

        [TestCase("1230", 2500)]
        [TestCase("1230", 60)]
        [TestCase("1230", 10000)]
        [TestCase("1230+0100", -2500)]
        [TestCase(null, 2500)]
        public void Offset_InvalidOffset_LeavesEarlierValueAndParts(string earlier, int invalid)
        {
            // Arrange
            var tm = new CommonTM(earlier);

            // Act
            Assert.That(() => tm.Offset = invalid, Throws.TypeOf<DataTypeException>());

            // Assert
            AssertSameParts(tm, new CommonTM(earlier));
        }
        #endregion

        #region SetHourMinSecondPrecision
        [TestCase("de-DE")]
        [TestCase("fr-FR")]
        [TestCase("en-GB")]
        public void SetHourMinSecondPrecision_InAnyCulture_WritesDecimalPoint(string cultureName)
        {
            // Arrange
            var tm = new CommonTM();

            // Act
            RunInCulture(cultureName, () => tm.SetHourMinSecondPrecision(12, 30, 45.25f));

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(tm.Value, Is.EqualTo("123045.25"));
                Assert.That(tm.GetValueAsTimeSpan(), Is.EqualTo(new TimeSpan(0, 12, 30, 45, 250)));
            });
        }

        [Test]
        public void SetHourMinSecondPrecision_ValidInput_SetsAllFields()
        {
            // Arrange
            var sut = new CommonTM();

            // Act
            sut.SetHourMinSecondPrecision(13, 45, 30.5f);

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(sut.Hour, Is.EqualTo(13));
                Assert.That(sut.Minute, Is.EqualTo(45));
                Assert.That(sut.Second, Is.EqualTo(30));
                Assert.That(sut.FractSecond, Is.EqualTo(0.5f).Within(0.0001f));
            });
        }

        [Test]
        public void SetHourMinSecondPrecision_InvalidSecond_ThrowsDataTypeException()
        {
            // Arrange
            var sut = new CommonTM();

            // Act / Assert -- 60 seconds is invalid
            Assert.That(() => sut.SetHourMinSecondPrecision(13, 45, 60f), Throws.TypeOf<DataTypeException>());
        }

        [TestCase("123045.5+0100", 24, 0, 0F)]
        [TestCase("123045.5+0100", 13, 60, 0F)]
        [TestCase("123045.5+0100", 13, 45, 60F)]
        [TestCase("1230", 13, 45, -1F)]
        public void SetHourMinSecondPrecision_InvalidPart_LeavesEarlierValueAndParts(string earlier, int hour, int minute, float second)
        {
            // Arrange
            var tm = new CommonTM(earlier);

            // Act
            Assert.That(() => tm.SetHourMinSecondPrecision(hour, minute, second), Throws.TypeOf<DataTypeException>());

            // Assert
            AssertSameParts(tm, new CommonTM(earlier));
        }

        [Test]
        public void SetHourMinSecondPrecision_InvalidHour_StackTraceStartsWhereValidationFailed()
        {
            // Arrange
            var sut = new CommonTM();

            // Act
            var exception = Assert.Throws<DataTypeException>(() => sut.SetHourMinSecondPrecision(24, 0, 0F));

            // Assert
            Assert.That(exception.StackTrace, Does.Contain("ValidateHour"));
        }
        #endregion

        #region GetGMTOffsetAsTimeSpan
        [TestCase(null)]
        [TestCase("")]
        [TestCase("\"\"")]
        public void GetGMTOffsetAsTimeSpan_NoValue_ReturnsNull(string value)
        {
            // Act / Assert
            Assert.That(new CommonTM(value).GetGMTOffsetAsTimeSpan(), Is.Null);
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("\"\"")]
        public void GetGMTOffsetAsTimeSpan_AfterClearingValueWithOffset_ReturnsNull(string value)
        {
            // Arrange
            var tm = new CommonTM("1230+0100");

            // Act
            tm.Value = value;

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(tm.GetGMTOffsetAsTimeSpan(), Is.Null);
                Assert.That(tm.GMTOffset, Is.EqualTo(CommonTM.GMTOffsetNotSetValue));
            });
        }

        [Test]
        public void GetGMTOffsetAsTimeSpan_OffsetSetWithoutTime_ReturnsOffset()
        {
            // Arrange
            var tm = new CommonTM { Offset = -530 };

            // Act / Assert
            Assert.That(tm.GetGMTOffsetAsTimeSpan(), Is.EqualTo(new TimeSpan(-5, -30, 0)));
        }
        #endregion

        #region HourPrecision
        [TestCase(0)]
        [TestCase(12)]
        [TestCase(23)]
        public void HourPrecision_ValidHour_SetsValue(int hour)
        {
            // Arrange
            var sut = new CommonTM();

            // Act
            sut.HourPrecision = hour;

            // Assert
            Assert.That(sut.Hour, Is.EqualTo(hour));
        }

        [TestCase(-1)]
        [TestCase(24)]
        public void HourPrecision_InvalidHour_ThrowsDataTypeException(int hour)
        {
            // Arrange
            var sut = new CommonTM();

            // Act / Assert
            Assert.That(() => sut.HourPrecision = hour, Throws.TypeOf<DataTypeException>());
        }

        [TestCase("123045.5+0100", 24)]
        public void HourPrecision_InvalidHour_LeavesEarlierValueAndParts(string earlier, int invalid)
        {
            // Arrange
            var tm = new CommonTM(earlier);

            // Act
            Assert.That(() => tm.HourPrecision = invalid, Throws.TypeOf<DataTypeException>());

            // Assert
            AssertSameParts(tm, new CommonTM(earlier));
        }

        [Test]
        public void HourPrecision_InvalidHour_StackTraceStartsWhereValidationFailed()
        {
            // Arrange
            var sut = new CommonTM();

            // Act
            var exception = Assert.Throws<DataTypeException>(() => sut.HourPrecision = 24);

            // Assert
            Assert.That(exception.StackTrace, Does.Contain("ValidateHour"));
        }
        #endregion

        #region SetHourMinutePrecision
        [Test]
        public void SetHourMinutePrecision_ValidInput_SetsHourAndMinute()
        {
            // Arrange
            var sut = new CommonTM();

            // Act
            sut.SetHourMinutePrecision(13, 45);

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(sut.Hour, Is.EqualTo(13));
                Assert.That(sut.Minute, Is.EqualTo(45));
                Assert.That(sut.Value, Is.EqualTo("1345"));
            });
        }

        [TestCase(-1)]
        [TestCase(60)]
        public void SetHourMinutePrecision_InvalidMinute_ThrowsDataTypeException(int min)
        {
            // Arrange
            var sut = new CommonTM();

            // Act / Assert
            Assert.That(() => sut.SetHourMinutePrecision(13, min), Throws.TypeOf<DataTypeException>());
        }

        [TestCase("123045.5+0100", 24, 0)]
        [TestCase("123045.5+0100", 13, 60)]
        [TestCase("1230", 13, -1)]
        public void SetHourMinutePrecision_InvalidPart_LeavesEarlierValueAndParts(string earlier, int hour, int minute)
        {
            // Arrange
            var tm = new CommonTM(earlier);

            // Act
            Assert.That(() => tm.SetHourMinutePrecision(hour, minute), Throws.TypeOf<DataTypeException>());

            // Assert
            AssertSameParts(tm, new CommonTM(earlier));
        }

        [Test]
        public void SetHourMinutePrecision_InvalidHour_StackTraceStartsWhereValidationFailed()
        {
            // Arrange
            var sut = new CommonTM();

            // Act
            var exception = Assert.Throws<DataTypeException>(() => sut.SetHourMinutePrecision(24, 0));

            // Assert
            Assert.That(exception.StackTrace, Does.Contain("ValidateHour"));
        }
        #endregion

#pragma warning disable SA1201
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

        private static void AssertSameParts(CommonTM actual, CommonTM expected)
        {
            Assert.Multiple(() =>
            {
                Assert.That(actual.Value, Is.EqualTo(expected.Value));
                Assert.That(actual.Hour, Is.EqualTo(expected.Hour));
                Assert.That(actual.Minute, Is.EqualTo(expected.Minute));
                Assert.That(actual.Second, Is.EqualTo(expected.Second));
                Assert.That(actual.FractSecond, Is.EqualTo(expected.FractSecond));
                Assert.That(actual.GMTOffset, Is.EqualTo(expected.GMTOffset));
                Assert.That(actual.GetGMTOffsetAsTimeSpan(), Is.EqualTo(expected.GetGMTOffsetAsTimeSpan()));
            });
        }
#pragma warning restore SA1201
    }
}