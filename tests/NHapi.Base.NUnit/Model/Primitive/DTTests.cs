/*
  SPDX-FileCopyrightText: nHapi contributors
  SPDX-License-Identifier: MPL-2.0
*/

namespace NHapi.Base.NUnit.Model.Primitive
{
    using global::NUnit.Framework;

    using NHapi.Base.Model;
    using NHapi.Base.Model.Primitive;

    [TestFixture]
    public class DTTests
    {
        #region Value
        [Test]
        public void Value_SetToNull_ReturnsNull()
        {
            // Arrange
            var sut = new ConcreteDT(null) { Value = null };

            // Act / Assert
            Assert.That(sut.Value, Is.Null);
        }

        [Test]
        public void Value_SetToEmptyString_ReturnsEmptyString()
        {
            // Arrange
            var sut = new ConcreteDT(null) { Value = string.Empty };

            // Act / Assert
            Assert.That(sut.Value, Is.EqualTo(string.Empty));
        }

        [Test]
        public void Value_YearOnly_ParsesYear()
        {
            // Arrange
            var sut = new ConcreteDT(null) { Value = "2006" };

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
            var sut = new ConcreteDT(null) { Value = "200607" };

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
            var sut = new ConcreteDT(null) { Value = "20060704" };

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(sut.Year, Is.EqualTo(2006));
                Assert.That(sut.Month, Is.EqualTo(7));
                Assert.That(sut.Day, Is.EqualTo(4));
            });
        }

        [Test]
        public void Value_SetAfterDetailInitialised_UpdatesDetail()
        {
            // Arrange -- access Year to trigger lazy Detail creation
            var sut = new ConcreteDT(null) { Value = "20060704" };
            _ = sut.Year;

            // Act -- update value after Detail already exists
            sut.Value = "20100101";

            // Assert
            Assert.That(sut.Year, Is.EqualTo(2010));
        }

        [TestCase("2010", 0)]
        [TestCase("201003", 3)]
        public void Value_SetToShorterValueAfterDetailInitialised_ClearsEarlierParts(string value, int expectedMonth)
        {
            // Arrange -- access Year to trigger lazy Detail creation
            var sut = new ConcreteDT(null) { Value = "20060704" };
            _ = sut.Year;

            // Act
            sut.Value = value;

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(sut.Year, Is.EqualTo(2010));
                Assert.That(sut.Month, Is.EqualTo(expectedMonth));
                Assert.That(sut.Day, Is.EqualTo(0));
            });
        }
        #endregion

        #region YearPrecision
        [Test]
        public void YearPrecision_ValidYear_SetsYear()
        {
            // Arrange
            var sut = new ConcreteDT(null);

            // Act
            sut.YearPrecision = 2006;

            // Assert
            Assert.That(sut.Year, Is.EqualTo(2006));
        }
        #endregion

        #region SetYearMonthPrecision
        [Test]
        public void SetYearMonthPrecision_ValidInput_SetsYearAndMonth()
        {
            // Arrange
            var sut = new ConcreteDT(null);

            // Act
            sut.SetYearMonthPrecision(2006, 7);

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(sut.Year, Is.EqualTo(2006));
                Assert.That(sut.Month, Is.EqualTo(7));
            });
        }

        [Test]
        public void SetYearMonthPrecision_InvalidMonth_ThrowsDataTypeException()
        {
            // Arrange
            var sut = new ConcreteDT(null);

            // Act / Assert
            Assert.That(() => sut.SetYearMonthPrecision(2006, 13), Throws.TypeOf<DataTypeException>());
        }
        #endregion

        #region SetYearMonthDayPrecision
        [Test]
        public void SetYearMonthDayPrecision_ValidInput_SetsAllFields()
        {
            // Arrange
            var sut = new ConcreteDT(null);

            // Act
            sut.SetYearMonthDayPrecision(2006, 7, 4);

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(sut.Year, Is.EqualTo(2006));
                Assert.That(sut.Month, Is.EqualTo(7));
                Assert.That(sut.Day, Is.EqualTo(4));
            });
        }

        [Test]
        public void SetYearMonthDayPrecision_InvalidDay_ThrowsDataTypeException()
        {
            // Arrange
            var sut = new ConcreteDT(null);

            // Act / Assert
            Assert.That(() => sut.SetYearMonthDayPrecision(2006, 7, 32), Throws.TypeOf<DataTypeException>());
        }
        #endregion

        #region Obsolete
        [Test]
        public void ObsoleteSetYearMonthPrecision_DelegatesToNonObsolete()
        {
            // Arrange
            var sut = new ConcreteDT(null);

            // Act
#pragma warning disable CS0618
            sut.setYearMonthPrecision(2006, 7);
#pragma warning restore CS0618

            // Assert
            Assert.That(sut.Month, Is.EqualTo(7));
        }

        [Test]
        public void ObsoleteSetYearMonthDayPrecision_DelegatesToNonObsolete()
        {
            // Arrange
            var sut = new ConcreteDT(null);

            // Act
#pragma warning disable CS0618
            sut.setYearMonthDayPrecision(2006, 7, 4);
#pragma warning restore CS0618

            // Assert
            Assert.That(sut.Day, Is.EqualTo(4));
        }
        #endregion

#pragma warning disable SA1201
        private sealed class ConcreteDT : DT
        {
            public ConcreteDT(IMessage message)
                : base(message)
            {
            }

            public override string TypeName => "DT";
        }
#pragma warning restore SA1201
    }
}
