/* This Source Code Form is subject to the terms of the Mozilla Public
 * License, v. 2.0. If a copy of the MPL was not distributed with this
 * file, You can obtain one at https://mozilla.org/MPL/2.0/. */

namespace NHapi.Base.NUnit.Model.Primitive
{
    using global::NUnit.Framework;

    using NHapi.Base.Model;
    using NHapi.Base.Model.Primitive;
    using NHapi.Base.Parser;

    /// <summary>
    /// Tests for <see cref="TM"/>.
    /// </summary>
    [TestFixture]
    public class TMTests
    {
        #region Value
        [TestCase("1230", "12x0")]
        [TestCase("1230+0100", "13x0")]
        [TestCase("123045.5-0500", "1300+0x00")]
        public void Value_InvalidValueAfterReadingParts_LeavesEarlierValueAndParts(string earlier, string invalid)
        {
            // Arrange
            var tm = CreateTm(earlier);
            var hour = tm.Hour;
            var minute = tm.Minute;
            var second = tm.Second;
            var fractSecond = tm.FractSecond;
            var gmtOffset = tm.GMTOffset;

            // Act
            Assert.That(() => tm.Value = invalid, Throws.InstanceOf<DataTypeException>());

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(tm.Value, Is.EqualTo(earlier));
                Assert.That(tm.Hour, Is.EqualTo(hour));
                Assert.That(tm.Minute, Is.EqualTo(minute));
                Assert.That(tm.Second, Is.EqualTo(second));
                Assert.That(tm.FractSecond, Is.EqualTo(fractSecond));
                Assert.That(tm.GMTOffset, Is.EqualTo(gmtOffset));
            });
        }

        [Test]
        public void Value_SetToNull_ReturnsNull()
        {
            // Arrange
            var sut = new ConcreteTM(null) { Value = null };

            // Act / Assert
            Assert.That(sut.Value, Is.Null);
        }

        [Test]
        public void Value_ValidHourOnly_ParsesHour()
        {
            // Arrange
            var sut = new ConcreteTM(null) { Value = "13" };

            // Assert
            Assert.That(sut.Hour, Is.EqualTo(13));
        }

        [Test]
        public void Value_ValidHourMinute_ParsesHourAndMinute()
        {
            // Arrange
            var sut = new ConcreteTM(null) { Value = "1345" };

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(sut.Hour, Is.EqualTo(13));
                Assert.That(sut.Minute, Is.EqualTo(45));
            });
        }

        [Test]
        public void Value_ValidHourMinuteSecond_ParsesAll()
        {
            // Arrange
            var sut = new ConcreteTM(null) { Value = "134530" };

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(sut.Hour, Is.EqualTo(13));
                Assert.That(sut.Minute, Is.EqualTo(45));
                Assert.That(sut.Second, Is.EqualTo(30));
            });
        }

        [Test]
        public void Value_WithFractionalSecond_ParsesFractSecond()
        {
            // Arrange
            var sut = new ConcreteTM(null) { Value = "134530.5" };

            // Assert
            Assert.That(sut.FractSecond, Is.EqualTo(0.5f).Within(0.0001f));
        }

        [Test]
        public void Value_WithPositiveGMTOffset_ParsesGMTOffset()
        {
            // Arrange
            var sut = new ConcreteTM(null) { Value = "134530+0500" };

            // Assert
            Assert.That(sut.GMTOffset, Is.EqualTo(500));
        }

        [Test]
        public void Value_SetAfterDetailInitialised_UpdatesDetail()
        {
            // Arrange -- access Hour to trigger lazy Detail creation
            var sut = new ConcreteTM(null) { Value = "1345" };
            _ = sut.Hour;

            // Act -- update value after Detail already exists
            sut.Value = "0800";

            // Assert
            Assert.That(sut.Hour, Is.EqualTo(8));
        }
        #endregion

        #region GMTOffset
        [TestCase("13")]
        [TestCase("1230")]
        public void GMTOffset_ValueWithoutOffset_IsNotSetValue(string value)
        {
            // A deliberate change from earlier versions and Java HAPI, which returned 0 here, so a
            // time without an offset could not be told apart from +0000.

            // Act / Assert
            Assert.That(CreateTm(value).GMTOffset, Is.EqualTo(CommonTM.GMTOffsetNotSetValue));
        }

        [TestCase("1230+0000", 0)]
        [TestCase("1230-0500", -500)]
        public void GMTOffset_ValueWithOffset_ReturnsOffset(string value, int offset)
        {
            // Act / Assert
            Assert.That(CreateTm(value).GMTOffset, Is.EqualTo(offset));
        }
        #endregion

        #region HourPrecision
        [Test]
        public void HourPrecision_ValidHour_SetsHour()
        {
            // Arrange
            var sut = new ConcreteTM(null);

            // Act
            sut.HourPrecision = 13;

            // Assert
            Assert.That(sut.Hour, Is.EqualTo(13));
        }

        [Test]
        public void HourPrecision_InvalidHour_ThrowsDataTypeException()
        {
            // Arrange
            var sut = new ConcreteTM(null);

            // Act / Assert
            Assert.That(() => sut.HourPrecision = 24, Throws.TypeOf<DataTypeException>());
        }
        #endregion

        #region Offset
        [Test]
        public void Offset_ValidOffset_SetsGMTOffset()
        {
            // Arrange
            var sut = new ConcreteTM(null) { Value = "13" };

            // Act
            sut.Offset = 500;

            // Assert
            Assert.That(sut.GMTOffset, Is.EqualTo(500));
        }
        #endregion

        #region SetHourMinutePrecision
        [Test]
        public void SetHourMinutePrecision_ValidInput_SetsHourAndMinute()
        {
            // Arrange
            var sut = new ConcreteTM(null);

            // Act
            sut.SetHourMinutePrecision(13, 45);

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(sut.Hour, Is.EqualTo(13));
                Assert.That(sut.Minute, Is.EqualTo(45));
            });
        }

        [Test]
        public void SetHourMinutePrecision_InvalidMinute_ThrowsDataTypeException()
        {
            // Arrange
            var sut = new ConcreteTM(null);

            // Act / Assert
            Assert.That(() => sut.SetHourMinutePrecision(13, 60), Throws.TypeOf<DataTypeException>());
        }
        #endregion

        #region SetHourMinSecondPrecision
        [Test]
        public void SetHourMinSecondPrecision_ValidInput_SetsAllFields()
        {
            // Arrange
            var sut = new ConcreteTM(null);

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
            var sut = new ConcreteTM(null);

            // Act / Assert
            Assert.That(() => sut.SetHourMinSecondPrecision(13, 45, 60f), Throws.TypeOf<DataTypeException>());
        }
        #endregion

        #region Obsolete
        [Test]
        public void ObsoleteSetHourMinutePrecision_DelegatesToNonObsolete()
        {
            // Arrange
            var sut = new ConcreteTM(null);

            // Act
#pragma warning disable CS0618
            sut.setHourMinutePrecision(13, 45);
#pragma warning restore CS0618

            // Assert
            Assert.That(sut.Minute, Is.EqualTo(45));
        }

        [Test]
        public void ObsoleteSetHourMinSecondPrecision_DelegatesToNonObsolete()
        {
            // Arrange
            var sut = new ConcreteTM(null);

            // Act
#pragma warning disable CS0618
            sut.setHourMinSecondPrecision(13, 45, 30f);
#pragma warning restore CS0618

            // Assert
            Assert.That(sut.Second, Is.EqualTo(30));
        }
        #endregion

#pragma warning disable SA1201
        private static TestTM CreateTm(string value)
        {
            return new TestTM(new GenericMessage.V25(new DefaultModelClassFactory())) { Value = value };
        }

        private sealed class TestTM : TM
        {
            public TestTM(IMessage message)
                : base(message)
            {
            }
        }

        private sealed class ConcreteTM : TM
        {
            public ConcreteTM(IMessage message)
                : base(message)
            {
            }

            public override string TypeName => "TM";
        }
#pragma warning restore SA1201
    }
}