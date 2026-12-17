/*
  SPDX-FileCopyrightText: nHapi contributors
  SPDX-License-Identifier: MPL-2.0
*/

namespace NHapi.Base.NUnit.Validation
{
    using System;

    using global::NUnit.Framework;

    using NHapi.Base.Validation;

    [TestFixture]
    public class ValidationExceptionTests
    {
        #region Constructor
        [Test]
        public void DefaultConstructor_CreatesInstance()
        {
            // Arrange / Act
            var sut = new ValidationException();

            // Assert
            Assert.That(sut, Is.Not.Null);
        }

        [Test]
        public void MessageConstructor_StoresMessage()
        {
            // Arrange / Act
            var sut = new ValidationException("something went wrong");

            // Assert
            Assert.That(sut.Message, Is.EqualTo("something went wrong"));
        }

        [Test]
        public void MessageAndCauseConstructor_StoresMessageAndInnerException()
        {
            // Arrange
            var inner = new Exception("root cause");

            // Act
            var sut = new ValidationException("outer message", inner);

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(sut.Message, Is.EqualTo("outer message"));
                Assert.That(sut.InnerException, Is.SameAs(inner));
            });
        }
        #endregion
    }
}
