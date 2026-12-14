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
#pragma warning restore SA1201
    }
}