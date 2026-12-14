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
#pragma warning restore SA1201
    }
}