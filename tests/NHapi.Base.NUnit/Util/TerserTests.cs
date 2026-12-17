/*
  SPDX-FileCopyrightText: nHapi contributors
  SPDX-License-Identifier: MPL-2.0
*/

namespace NHapi.Base.NUnit.Util
{
    using global::NUnit.Framework;

    using NHapi.Base;
    using NHapi.Base.Model;
    using NHapi.Base.Parser;
    using NHapi.Base.Util;
    using NHapi.Model.V26.Message;

    [TestFixture]
    public class TerserTests
    {
        private ADT_A01 message;
        private Terser sut;

        [SetUp]
        public void SetUp()
        {
            message = new ADT_A01();
            message.MSH.SendingApplication.NamespaceID.Value = "TestApp";
            sut = new Terser(message);
        }

        #region Finder
        [Test]
        public void Finder_ReturnsSegmentFinder()
        {
            // Act & Assert
            Assert.That(sut.Finder, Is.Not.Null.And.InstanceOf<SegmentFinder>());
        }

        #endregion

        #region Get_InstanceMethod
        [Test]
        public void Get_SimpleSegmentField_ReturnsValue()
        {
            // Act
            var result = sut.Get("MSH-3-1");

            // Assert
            Assert.That(result, Is.EqualTo("TestApp"));
        }

        [Test]
        public void Get_AbsolutePath_ReturnsValue()
        {
            // Act
            var result = sut.Get("/MSH-3-1");

            // Assert
            Assert.That(result, Is.EqualTo("TestApp"));
        }

        [Test]
        public void Get_WithRepetition_ReturnsValue()
        {
            // Arrange
            message.MSH.SendingApplication.NamespaceID.Value = "rep0";

            // Act
            var result = sut.Get("MSH-3(0)-1");

            // Assert
            Assert.That(result, Is.EqualTo("rep0"));
        }

        #endregion

        #region Set_InstanceMethod
        [Test]
        public void Set_SimpleSegmentField_SetsValue()
        {
            // Act
            sut.Set("MSH-3-1", "Updated");

            // Assert
            Assert.That(sut.Get("MSH-3-1"), Is.EqualTo("Updated"));
        }

        #endregion

        #region GetSegment
        [Test]
        public void GetSegment_ByName_ReturnsSegment()
        {
            // Act
            var segment = sut.GetSegment("MSH");

            // Assert
            Assert.That(segment, Is.Not.Null);
            Assert.That(segment.GetStructureName(), Is.EqualTo("MSH"));
        }

        [Test]
        public void GetSegment_AbsolutePath_ReturnsSegment()
        {
            // Act
            var segment = sut.GetSegment("/MSH");

            // Assert
            Assert.That(segment, Is.Not.Null);
        }

        #endregion

        #region GetIndices
        [Test]
        public void GetIndices_FullSpec_ReturnsAllIndices()
        {
            // Act
            var indices = Terser.GetIndices("MSH-9-2-1");

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(indices[0], Is.EqualTo(9));   // field
                Assert.That(indices[1], Is.EqualTo(0));   // rep (default)
                Assert.That(indices[2], Is.EqualTo(2));   // component
                Assert.That(indices[3], Is.EqualTo(1));   // subcomponent
            });
        }

        [Test]
        public void GetIndices_WithRepetition_ReturnsRepIndex()
        {
            // Act
            var indices = Terser.GetIndices("MSH-9(2)-1-1");

            // Assert
            Assert.That(indices[1], Is.EqualTo(2));
        }

        [Test]
        public void GetIndices_NoFieldSpec_ThrowsHL7Exception()
        {
            // Act & Assert
            Assert.That(
                () => Terser.GetIndices("MSH"),
                Throws.TypeOf<HL7Exception>());
        }

        [Test]
        public void GetIndices_InvalidInteger_ThrowsHL7Exception()
        {
            // Act & Assert
            Assert.That(
                () => Terser.GetIndices("MSH-abc"),
                Throws.TypeOf<HL7Exception>());
        }

        #endregion

        #region NumComponents
        [Test]
        public void NumComponents_PrimitiveType_Returns1()
        {
            // Arrange
            // MSH-3 NamespaceID is a simple IS (primitive)
            var field = message.MSH.SendingApplication.NamespaceID;

            // Act & Assert
            Assert.That(Terser.NumComponents(field), Is.EqualTo(1));
        }

        [Test]
        public void NumComponents_CompositeType_ReturnsComponentCount()
        {
            // Arrange
            // MSH-9 MessageType is composite (MSG: MessageCode, TriggerEvent, MessageStructure)
            var field = message.MSH.MessageType;

            // Act & Assert
            Assert.That(Terser.NumComponents(field), Is.GreaterThanOrEqualTo(3));
        }

        [Test]
        public void NumComponents_VariesType_UnwrapsAndCounts()
        {
            // Arrange
            var n = message.MSH.NumFields() + 1;
            var varies = (Varies)message.MSH.GetField(n, 0);

            // Act & Assert
            Assert.That(Terser.NumComponents(varies), Is.EqualTo(1));
        }

        #endregion

        #region NumSubComponents
        [Test]
        public void NumSubComponents_PrimitiveFieldComponent1_Returns1()
        {
            // Arrange
            var field = message.MSH.SendingApplication.NamespaceID;

            // Act & Assert
            Assert.That(Terser.NumSubComponents(field, 1), Is.EqualTo(1));
        }

        [Test]
        public void NumSubComponents_CompositeComponent_ReturnsSubComponentCount()
        {
            // Arrange
            // MSH-9 (composite) component 1 is a primitive, sub-count is 1
            var field = message.MSH.MessageType;

            // Act & Assert
            Assert.That(Terser.NumSubComponents(field, 1), Is.GreaterThanOrEqualTo(1));
        }

        #endregion

        #region GetPrimitive_StaticTypeOverload
        [Test]
        public void GetPrimitive_PrimitiveType_ReturnsItself()
        {
            // Arrange
            var field = message.MSH.SendingApplication.NamespaceID;
            field.Value = "xyz";

            // Act
            var primitive = Terser.GetPrimitive(field, 1, 1);

            // Assert
            Assert.That(primitive.Value, Is.EqualTo("xyz"));
        }

        [Test]
        public void GetPrimitive_CompositeType_ReturnsComponent()
        {
            // Arrange
            message.MSH.MessageType.MessageCode.Value = "ADT";

            // Act
            var primitive = Terser.GetPrimitive(message.MSH.MessageType, 1, 1);

            // Assert
            Assert.That(primitive.Value, Is.EqualTo("ADT"));
        }

        [Test]
        public void GetPrimitive_TypeIsNull_ThrowsArgumentNullException()
        {
            // Act & Assert
            Assert.That(
                () => Terser.GetPrimitive(null, 1, 1),
                Throws.ArgumentNullException);
        }

        [Test]
        public void GetPrimitive_ComponentLessThan1_ThrowsArgumentOutOfRangeException()
        {
            // Act & Assert
            Assert.That(
                () => Terser.GetPrimitive(message.MSH.MessageType, 0, 1),
                Throws.TypeOf<System.ArgumentOutOfRangeException>());
        }

        [Test]
        public void GetPrimitive_SubComponentLessThan1_ThrowsArgumentOutOfRangeException()
        {
            // Act & Assert
            Assert.That(
                () => Terser.GetPrimitive(message.MSH.MessageType, 1, 0),
                Throws.TypeOf<System.ArgumentOutOfRangeException>());
        }

        #endregion

        #region Get_StaticSegmentOverload
        [Test]
        public void Get_StaticSegmentField_ReturnsValue()
        {
            // Arrange
            message.MSH.SendingApplication.NamespaceID.Value = "static";

            // Act
            var result = Terser.Get(message.MSH, 3, 0, 1, 1);

            // Assert
            Assert.That(result, Is.EqualTo("static"));
        }

        [Test]
        public void Get_SegmentIsNull_ThrowsArgumentNullException()
        {
            // Act & Assert
            Assert.That(
                () => Terser.Get(null, 3, 0, 1, 1),
                Throws.ArgumentNullException);
        }

        [Test]
        public void Get_RepIsNegative_ThrowsArgumentOutOfRangeException()
        {
            // Act & Assert
            Assert.That(
                () => Terser.Get(message.MSH, 3, -1, 1, 1),
                Throws.TypeOf<System.ArgumentOutOfRangeException>());
        }

        [Test]
        public void Get_ComponentLessThan1_ThrowsArgumentOutOfRangeException()
        {
            // Act & Assert
            Assert.That(
                () => Terser.Get(message.MSH, 3, 0, 0, 1),
                Throws.TypeOf<System.ArgumentOutOfRangeException>());
        }

        [Test]
        public void Get_SubComponentLessThan1_ThrowsArgumentOutOfRangeException()
        {
            // Act & Assert
            Assert.That(
                () => Terser.Get(message.MSH, 3, 0, 1, 0),
                Throws.TypeOf<System.ArgumentOutOfRangeException>());
        }

        #endregion

        #region Set_StaticSegmentOverload
        [Test]
        public void Set_StaticSegmentField_SetsValue()
        {
            // Act
            Terser.Set(message.MSH, 3, 0, 1, 1, "SetValue");

            // Assert
            Assert.That(message.MSH.SendingApplication.NamespaceID.Value, Is.EqualTo("SetValue"));
        }

        #endregion

        #region Obsolete
        [Test]
        public void ObsoleteGetPrimitive_DelegatesToGetPrimitive()
        {
            // Arrange
            message.MSH.MessageType.MessageCode.Value = "OBX";

            // Act
#pragma warning disable CS0618
            var primitive = Terser.getPrimitive(message.MSH.MessageType, 1, 1);
#pragma warning restore CS0618

            // Assert
            Assert.That(primitive.Value, Is.EqualTo("OBX"));
        }

        [Test]
        public void ObsoleteGetIndices_DelegatesToGetIndices()
        {
            // Act
#pragma warning disable CS0618
            var indices = Terser.getIndices("MSH-9-2-1");
#pragma warning restore CS0618

            // Assert
            Assert.That(indices[0], Is.EqualTo(9));
        }

        [Test]
        public void ObsoleteNumComponents_DelegatesToNumComponents()
        {
            // Act
#pragma warning disable CS0618
            var count = Terser.numComponents(message.MSH.MessageType);
#pragma warning restore CS0618

            // Assert
            Assert.That(count, Is.GreaterThanOrEqualTo(3));
        }

        [Test]
        public void ObsoleteNumSubComponents_DelegatesToNumSubComponents()
        {
            // Act
#pragma warning disable CS0618
            var count = Terser.numSubComponents(message.MSH.SendingApplication.NamespaceID, 1);
#pragma warning restore CS0618

            // Assert
            Assert.That(count, Is.EqualTo(1));
        }

        [Test]
        public void ObsoleteGetSegment_DelegatesToGetSegment()
        {
            // Act
#pragma warning disable CS0618
            var segment = sut.getSegment("MSH");
#pragma warning restore CS0618

            // Assert
            Assert.That(segment, Is.Not.Null);
        }

        #endregion
    }
}
