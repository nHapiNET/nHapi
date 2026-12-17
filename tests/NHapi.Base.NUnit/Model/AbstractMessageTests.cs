/*
  SPDX-FileCopyrightText: nHapi contributors
  SPDX-License-Identifier: MPL-2.0
*/

namespace NHapi.Base.NUnit.Model
{
    using global::NUnit.Framework;

    using NHapi.Base.Model;
    using NHapi.Base.Parser;
    using NHapi.Base.Validation.Implementation;

    [TestFixture]
    public class AbstractMessageTests
    {
        #region Message
        [Test]
        public void Message_ReturnsItself()
        {
            // Arrange
            var msg = new NHapi.Model.V26.Message.ADT_A01();

            // Act / Assert
            Assert.That(msg.Message, Is.SameAs(msg));
        }

        #endregion

        #region Version
        [TestCase(typeof(NHapi.Model.V22.Message.ADT_A01), "2.2")]
        [TestCase(typeof(NHapi.Model.V24.Message.ADT_A01), "2.4")]
        [TestCase(typeof(NHapi.Model.V26.Message.ADT_A01), "2.6")]
        public void Version_ConcreteVersionedMessage_ReturnsVersionFromPackageName(System.Type messageType, string expectedVersion)
        {
            // Arrange
            var msg = (IMessage)System.Activator.CreateInstance(messageType);

            // Act / Assert
            Assert.That(msg.Version, Is.EqualTo(expectedVersion));
        }

        [Test]
        public void Version_GenericMessage_ReturnsFallbackVersion()
        {
            // Arrange: GenericMessage nested classes don't match the version regex
            var factory = new DefaultModelClassFactory();
            var msg = new GenericMessage.V24(factory);

            // Act / Assert
            Assert.That(msg.Version, Is.EqualTo("2.4"));
        }

        #endregion

        #region ValidationContext
        [Test]
        public void ValidationContext_SetAndGet_ReturnsSameInstance()
        {
            // Arrange
            var msg = new NHapi.Model.V26.Message.ADT_A01();
            var ctx = new DefaultValidation();

            // Act
            msg.ValidationContext = ctx;

            // Assert
            Assert.That(msg.ValidationContext, Is.SameAs(ctx));
        }

        [Test]
        public void ValidationContext_SetToNull_ReturnsNull()
        {
            // Arrange
            var msg = new NHapi.Model.V26.Message.ADT_A01();
            msg.ValidationContext = new DefaultValidation();

            // Act
            msg.ValidationContext = null;

            // Assert
            Assert.That(msg.ValidationContext, Is.Null);
        }

        #endregion
    }
}
