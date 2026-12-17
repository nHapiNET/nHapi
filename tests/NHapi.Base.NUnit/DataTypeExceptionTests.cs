/*
  SPDX-FileCopyrightText: nHapi contributors
  SPDX-License-Identifier: MPL-2.0
*/

namespace NHapi.Base.NUnit
{
    using System;

    using global::NUnit.Framework;

    [TestFixture]
    public class DataTypeExceptionTests
    {
        #region Constructor
        [Test]
        public void MessageConstructor_StoresMessage()
        {
            // Arrange / Act
            var sut = new DataTypeException("invalid date");

            // Assert
            Assert.That(sut.Message, Does.StartWith("invalid date"));
        }

        [Test]
        public void MessageAndCauseConstructor_StoresMessageAndInnerException()
        {
            // Arrange
            var inner = new Exception("root cause");

            // Act
            var sut = new DataTypeException("outer", inner);

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(sut.Message, Does.StartWith("outer"));
                Assert.That(sut.InnerException, Is.SameAs(inner));
            });
        }

        [Test]
        public void ErrorCodeConstructor_StoresErrorCode()
        {
            // Arrange / Act
            var sut = new DataTypeException("bad type", ErrorCode.DATA_TYPE_ERROR);

            // Assert
            Assert.That(sut.ErrorCode, Is.EqualTo(ErrorCode.DATA_TYPE_ERROR));
        }

        [Test]
        public void ErrorCodeAndCauseConstructor_StoresAllThree()
        {
            // Arrange
            var inner = new Exception("cause");

            // Act
            var sut = new DataTypeException("bad type", ErrorCode.DATA_TYPE_ERROR, inner);

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(sut.ErrorCode, Is.EqualTo(ErrorCode.DATA_TYPE_ERROR));
                Assert.That(sut.InnerException, Is.SameAs(inner));
            });
        }

        [Test]
        public void ObsoleteIntErrorCodeConstructor_MapsToErrorCodeEnum()
        {
            // Arrange / Act
#pragma warning disable CS0618
            var sut = new DataTypeException("bad type", 102);
#pragma warning restore CS0618

            // Assert
            Assert.That(sut.ErrorCode, Is.EqualTo(ErrorCode.DATA_TYPE_ERROR));
        }

        [Test]
        public void ObsoleteIntErrorCodeAndCauseConstructor_MapsToErrorCodeEnum()
        {
            // Arrange
            var inner = new Exception("cause");

            // Act
#pragma warning disable CS0618
            var sut = new DataTypeException("bad type", 102, inner);
#pragma warning restore CS0618

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(sut.ErrorCode, Is.EqualTo(ErrorCode.DATA_TYPE_ERROR));
                Assert.That(sut.InnerException, Is.SameAs(inner));
            });
        }

        [Test]
        public void IsAssignableFrom_HL7Exception()
        {
            // Arrange / Act
            var sut = new DataTypeException("bad type");

            // Assert
            Assert.That(sut, Is.InstanceOf<HL7Exception>());
        }
        #endregion
    }
}
