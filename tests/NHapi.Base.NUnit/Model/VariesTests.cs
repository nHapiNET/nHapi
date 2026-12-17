/*
  SPDX-FileCopyrightText: nHapi contributors
  SPDX-License-Identifier: MPL-2.0
*/

namespace NHapi.Base.NUnit.Model
{
    using global::NUnit.Framework;

    using NHapi.Base;
    using NHapi.Base.Model;
    using NHapi.Base.Parser;
    using NHapi.Base.Util;
    using NHapi.Model.V24.Segment;
    using NHapi.Model.V26.Segment;

    [TestFixture]
    public class VariesTests
    {
        private DefaultModelClassFactory factory;

        [SetUp]
        public void SetUp()
        {
            factory = new DefaultModelClassFactory();
        }

        #region Constructor_Message
        [Test]
        public void Constructor_WithMessage_DataIsGenericPrimitive()
        {
            // Arrange
            var msg = new NHapi.Model.V26.Message.ADT_A01();

            // Act
            var sut = new Varies(msg);

            // Assert
            Assert.That(sut.Data, Is.InstanceOf<GenericPrimitive>());
        }

        [Test]
        public void Constructor_WithMessage_TypeNameIsGenericPrimitiveTypeName()
        {
            // Arrange
            var msg = new NHapi.Model.V26.Message.ADT_A01();

            // Act
            var sut = new Varies(msg);

            // Assert
            Assert.That(sut.TypeName, Is.EqualTo(new GenericPrimitive(msg).TypeName));
        }

        #endregion

        #region Constructor_Message_Description
        [Test]
        public void Constructor_WithDescription_SetsDescription()
        {
            // Arrange
            var msg = new NHapi.Model.V26.Message.ADT_A01();

            // Act
            var sut = new Varies(msg, "Observation Value");

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(sut.Description, Is.EqualTo("Observation Value"));
                Assert.That(sut.Data, Is.InstanceOf<GenericPrimitive>());
            });
        }

        #endregion

        #region Data
        [Test]
        public void Data_Setter_WhenExistingDataHasNoValue_ReplacesWithoutCopying()
        {
            // Arrange
            var msg = new NHapi.Model.V26.Message.ADT_A01();
            var sut = new Varies(msg);
            var newData = new GenericPrimitive(msg);

            // Act
            sut.Data = newData;

            // Assert
            Assert.That(sut.Data, Is.SameAs(newData));
        }

        [Test]
        public void Data_Setter_WhenExistingPrimitiveHasValue_CopiesValueToNewType()
        {
            // Arrange
            var msg = new NHapi.Model.V26.Message.ADT_A01();
            var sut = new Varies(msg);

            // Set a value on the initial GenericPrimitive
            ((IPrimitive)sut.Data).Value = "copied";

            // Act
            // Replace with a new GenericPrimitive
            var newData = new GenericPrimitive(msg);
            sut.Data = newData;

            // Assert
            Assert.That(((IPrimitive)sut.Data).Value, Is.EqualTo("copied"));
        }

        [Test]
        public void TypeName_AfterSettingCompositeData_ReturnsCompositeTypeName()
        {
            // Arrange
            var msg = new NHapi.Model.V26.Message.ADT_A01();
            var sut = new Varies(msg);
            var composite = new GenericComposite(msg);

            // Act
            sut.Data = composite;

            // Assert
            Assert.That(sut.TypeName, Is.Not.EqualTo("*"));
        }

        #endregion

        #region FixOBX5
        [Test]
        public void FixOBX5_ValidObx2Type_SetsOBX5DataType()
        {
            // Arrange
            var msg = new NHapi.Model.V26.Message.ORU_R01();
            var obx = msg.GetPATIENT_RESULT().GetORDER_OBSERVATION().GetOBSERVATION().OBX;

            obx.GetObservationValue(0); // ensure rep exists
            ((IPrimitive)obx.GetField(2, 0)).Value = "ST";

            // Act
            Varies.FixOBX5(obx, factory, new ParserOptions());

            // Assert
            Assert.That(obx.GetObservationValue(0).Data.TypeName, Is.EqualTo("ST"));
        }

        [Test]
        public void FixOBX5_DefaultObx2Type_UsedWhenObx2IsNull()
        {
            // Arrange
            var msg = new NHapi.Model.V26.Message.ORU_R01();
            var obx = msg.GetPATIENT_RESULT().GetORDER_OBSERVATION().GetOBSERVATION().OBX;

            obx.GetObservationValue(0); // ensure rep exists
            // OBX-2 left blank

            var options = new ParserOptions { DefaultObx2Type = "ST" };

            // Act
            Varies.FixOBX5(obx, factory, options);

            // Assert
            Assert.That(obx.GetObservationValue(0).Data.TypeName, Is.EqualTo("ST"));
        }

        [Test]
        public void FixOBX5_MissingObx2WithValuedObx5_ThrowsHL7Exception()
        {
            // Arrange
            var msg = new NHapi.Model.V26.Message.ORU_R01();
            var obx = msg.GetPATIENT_RESULT().GetORDER_OBSERVATION().GetOBSERVATION().OBX;

            // Set a value in OBX-5 but leave OBX-2 empty
            var rep = obx.GetObservationValue(0);
            ((IPrimitive)rep.Data).Value = "some value";

            // Act / Assert
            Assert.That(
                () => Varies.FixOBX5(obx, factory, new ParserOptions()),
                Throws.TypeOf<HL7Exception>());
        }

        [Test]
        public void FixOBX5_InvalidObx2Type_WithFallback_UsesFallbackType()
        {
            // Arrange
            var msg = new NHapi.Model.V26.Message.ORU_R01();
            var obx = msg.GetPATIENT_RESULT().GetORDER_OBSERVATION().GetOBSERVATION().OBX;

            obx.GetObservationValue(0);
            ((IPrimitive)obx.GetField(2, 0)).Value = "INVALID_TYPE_XYZ";

            var options = new ParserOptions { InvalidObx2Type = "ST" };

            // Act
            Varies.FixOBX5(obx, factory, options);

            // Assert
            Assert.That(obx.GetObservationValue(0).Data.TypeName, Is.EqualTo("ST"));
        }

        [Test]
        public void FixOBX5_InvalidObx2Type_WithoutFallback_ThrowsHL7Exception()
        {
            // Arrange
            var msg = new NHapi.Model.V26.Message.ORU_R01();
            var obx = msg.GetPATIENT_RESULT().GetORDER_OBSERVATION().GetOBSERVATION().OBX;

            obx.GetObservationValue(0);
            ((IPrimitive)obx.GetField(2, 0)).Value = "INVALID_TYPE_XYZ";

            // Act / Assert
            Assert.That(
                () => Varies.FixOBX5(obx, factory, new ParserOptions()),
                Throws.TypeOf<HL7Exception>());
        }

        [Test]
        public void FixOBX5_Dtm_ForPre26Version_ConvertedToDt()
        {
            // Arrange: V24 doesn't support DTM, should map to DT
            var msg = new NHapi.Model.V24.Message.ORU_R01();
            var obx = msg.GetPATIENT_RESULT(0).GetORDER_OBSERVATION(0).GetOBSERVATION(0).OBX;

            obx.GetObservationValue(0);
            ((IPrimitive)obx.GetField(2, 0)).Value = "DTM";

            // Act
            Varies.FixOBX5(obx, factory, new ParserOptions());

            // Assert: should have been mapped to DT
            Assert.That(obx.GetObservationValue(0).Data.TypeName, Is.EqualTo("DT"));
        }

        #endregion

        #region Obsolete
        [Test]
        public void ObsoleteFixOBX5_DelegatesToFixOBX5()
        {
            // Arrange
            var msg = new NHapi.Model.V26.Message.ORU_R01();
            var obx = msg.GetPATIENT_RESULT().GetORDER_OBSERVATION().GetOBSERVATION().OBX;

            obx.GetObservationValue(0);
            ((IPrimitive)obx.GetField(2, 0)).Value = "ST";

#pragma warning disable CS0618
            Varies.fixOBX5(obx, factory, new ParserOptions());
#pragma warning restore CS0618

            Assert.That(obx.GetObservationValue(0).Data.TypeName, Is.EqualTo("ST"));
        }

        #endregion
    }
}
