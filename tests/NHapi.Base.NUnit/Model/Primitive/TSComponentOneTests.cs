/* This Source Code Form is subject to the terms of the Mozilla Public
 * License, v. 2.0. If a copy of the MPL was not distributed with this
 * file, You can obtain one at https://mozilla.org/MPL/2.0/. */

namespace NHapi.Base.NUnit.Model.Primitive
{
    using System;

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
        #endregion

#pragma warning disable SA1201
        private static TSComponentOne CreateTs(string value)
        {
            var message = new GenericMessage.V25(new DefaultModelClassFactory());
            return new TSComponentOne(message) { Value = value };
        }
#pragma warning restore SA1201
    }
}