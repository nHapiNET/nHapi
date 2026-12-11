/* This Source Code Form is subject to the terms of the Mozilla Public
 * License, v. 2.0. If a copy of the MPL was not distributed with this
 * file, You can obtain one at https://mozilla.org/MPL/2.0/. */

namespace NHapi.Base.NUnit.Model.Primitive
{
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
    }
}