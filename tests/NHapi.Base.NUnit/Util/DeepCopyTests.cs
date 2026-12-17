/*
  SPDX-FileCopyrightText: nHapi contributors
  SPDX-License-Identifier: MPL-2.0
*/

namespace NHapi.Base.NUnit.Util
{
    using global::NUnit.Framework;

    using NHapi.Base.Model;
    using NHapi.Base.Parser;
    using NHapi.Base.Util;
    using NHapi.Model.V24.Message;

    [TestFixture]
    public class DeepCopyTests
    {
        private const string AdtMessage =
            "MSH|^~\\&|SendingApp|SendingFac|ReceivingApp|ReceivingFac|20060704||ADT^A01|MSG0001|P|2.4\r"
          + "EVN|A01|20060704\r"
          + "PID|1||12345^^^MRN||SMITH^JOHN||19800101|M\r"
          + "PV1|1|I|WARD\r";

        #region Copy_IType
        [Test]
        public void Copy_PrimitiveType_CopiesValue()
        {
            // Arrange
            var msg1 = new ADT_A01();
            var fromPid = (ISegment)msg1.GetStructure("PID");
            Terser.GetPrimitive(fromPid.GetField(5, 0), 1, 1).Value = "SMITH";

            var msg2 = new ADT_A01();
            var toPid = (ISegment)msg2.GetStructure("PID");

            // Act
            DeepCopy.Copy(fromPid.GetField(5, 0), toPid.GetField(5, 0));

            // Assert
            Assert.That(Terser.GetPrimitive(toPid.GetField(5, 0), 1, 1).Value, Is.EqualTo("SMITH"));
        }

        [Test]
        public void Copy_CompositeType_CopiesAllComponents()
        {
            // Arrange
            var parser = new PipeParser();
            var msg1 = (ADT_A01)parser.Parse(AdtMessage);
            var msg2 = new ADT_A01();

            var from = msg1.PID.GetPatientName(0); // XPN composite with family and given name
            var to = msg2.PID.GetPatientName(0);

            // Act
            DeepCopy.Copy(from, to);

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(to.FamilyName.Surname.Value, Is.EqualTo("SMITH"));
                Assert.That(to.GivenName.Value, Is.EqualTo("JOHN"));
            });
        }

        [Test]
        public void Copy_NullSourceValue_DoesNotThrow()
        {
            // Arrange -- source field has no value set (null)
            var msg1 = new ADT_A01();
            var msg2 = new ADT_A01();
            var fromPid = (ISegment)msg1.GetStructure("PID");
            var toPid = (ISegment)msg2.GetStructure("PID");

            // Act / Assert
            Assert.That(() => DeepCopy.Copy(fromPid.GetField(5, 0), toPid.GetField(5, 0)), Throws.Nothing);
        }

        [Test]
        public void ObsoleteCopy_IType_DelegatesToCopy()
        {
            // Arrange
            var msg1 = new ADT_A01();
            var fromPid = (ISegment)msg1.GetStructure("PID");
            Terser.GetPrimitive(fromPid.GetField(5, 0), 1, 1).Value = "JONES";

            var msg2 = new ADT_A01();
            var toPid = (ISegment)msg2.GetStructure("PID");

            // Act
#pragma warning disable CS0618
            DeepCopy.copy(fromPid.GetField(5, 0), toPid.GetField(5, 0));
#pragma warning restore CS0618

            // Assert
            Assert.That(Terser.GetPrimitive(toPid.GetField(5, 0), 1, 1).Value, Is.EqualTo("JONES"));
        }
        #endregion

        #region Copy_ISegment
        [Test]
        public void Copy_Segment_CopiesAllFields()
        {
            // Arrange
            var parser = new PipeParser();
            var msg1 = (ADT_A01)parser.Parse(AdtMessage);
            var msg2 = new ADT_A01();

            // Act
            DeepCopy.Copy(msg1.PID, msg2.PID);

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(msg2.PID.GetPatientName(0).FamilyName.Surname.Value, Is.EqualTo("SMITH"));
                Assert.That(msg2.PID.GetPatientIdentifierList(0).ID.Value, Is.EqualTo("12345"));
                Assert.That(msg2.PID.AdministrativeSex.Value, Is.EqualTo("M"));
            });
        }

        [Test]
        public void Copy_Segment_EmptySource_DoesNotThrow()
        {
            // Arrange -- both messages created without parsing; source has no populated fields
            var msg1 = new ADT_A01();
            var msg2 = new ADT_A01();

            // Act / Assert -- copying an empty segment should not throw
            Assert.That(() => DeepCopy.Copy(msg1.PID, msg2.PID), Throws.Nothing);
        }

        [Test]
        public void ObsoleteCopy_ISegment_DelegatesToCopy()
        {
            // Arrange
            var parser = new PipeParser();
            var msg1 = (ADT_A01)parser.Parse(AdtMessage);
            var msg2 = new ADT_A01();

            // Act
#pragma warning disable CS0618
            DeepCopy.copy(msg1.PID, msg2.PID);
#pragma warning restore CS0618

            // Assert
            Assert.That(msg2.PID.GetPatientName(0).FamilyName.Surname.Value, Is.EqualTo("SMITH"));
        }
        #endregion
    }
}
