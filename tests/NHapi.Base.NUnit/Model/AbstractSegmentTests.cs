namespace NHapi.Base.NUnit.Model
{
    using System;

    using global::NUnit.Framework;

    using NHapi.Base.Model;
    using NHapi.Base.Parser;
    using NHapi.Model.V22.Message;

    using V24Segment = NHapi.Model.V24.Segment;

    [TestFixture]
    public class AbstractSegmentTests
    {
        private NHapi.Model.V26.Segment.PID pid;
        private V24Segment.MSH msh;

        [SetUp]
        public void SetUp()
        {
            var factory = new DefaultModelClassFactory();
            pid = new NHapi.Model.V26.Message.ADT_A01().PID;
            msh = new V24Segment.MSH(new GenericMessage.V25(factory), factory);
        }

        [Test]
        public void TestEnsureEnoughFields()
        {
            // Arrange
            var n = msh.NumFields();

            // Act
            msh.GetField(n + 3, 0);

            Assert.Multiple(() =>
            {
                // Assert
                Assert.That(msh.GetField(n + 1, 0).GetType(), Is.EqualTo(typeof(Varies)));
                Assert.That(msh.GetField(n + 2, 0).GetType(), Is.EqualTo(typeof(Varies)));
                Assert.That(msh.GetField(n + 3, 0).GetType(), Is.EqualTo(typeof(Varies)));
            });
        }

        [Test]
        public void TestUnexpectedFieldReps()
        {
            // Act
            msh.GetField(1, 0);
            msh.GetField(1, 1);

            // Assert
            Assert.That(msh.GetField(1).Length, Is.EqualTo(2));
        }

        [Test]
        [Ignore("This is the behaviour of Hapi when using the Parse method on AbstractSegment which nhapi doesn't have.")]
        public void TestParseEmpty()
        {
            // Arrange
            var input = "MSH|^~\\&|LABGL1||DMCRES||19951002185200||ADT^A01|LABGL1199510021852632|P|2.2\r"
                        + "PID|||T12345||TEST^PATIENT^P||19601002|M||||||||||123456\r"
                        + "PV1|||NER|||||||GSU||||||||E||||||||||||||||||||||||||19951002174900|19951006\r";

            var expected = "MSH|^~\\&|LABGL1||DMCRES||19951002185200||ADT^A01|LABGL1199510021852632|P|2.2\r"
                           + "PV1|||NER|||||||GSU||||||||E||||||||||||||||||||||||||19951002174900|19951006\r";

            var parser = new PipeParser();

            var a01 = new ADT_A01();
            parser.Parse(a01, input);

            Assert.That(parser.Encode(a01), Is.EqualTo(input));

            // Act
            parser.Parse(a01.PID, "PID", EncodingCharacters.FromMessage(a01));

            // Assert
            Assert.That(parser.Encode(a01), Is.EqualTo(expected));
        }

        [Test]
        [Ignore("This is the behaviour of Hapi when using the Parse method on AbstractSegment which nhapi doesn't have.")]
        public void TestParseNull()
        {
            // Arrange
            var input = "MSH|^~\\&|LABGL1||DMCRES||19951002185200||ADT^A01|LABGL1199510021852632|P|2.2\r"
                        + "PID|||T12345||TEST^PATIENT^P||19601002|M||||||||||123456\r"
                        + "PV1|||NER|||||||GSU||||||||E||||||||||||||||||||||||||19951002174900|19951006\r";

            var parser = new PipeParser();
            var a01 = new ADT_A01();

            parser.Parse(a01, input);

            // Act / Assert
            Assert.That(
                () => parser.Parse(a01.PID, null, EncodingCharacters.FromMessage(a01)),
                Throws.ArgumentNullException);
        }

        #region GetField
        [Test]
        public void GetField_FieldNumberZero_ThrowsHL7ExceptionWithFieldCount()
        {
            // Arrange
            var expected = OutOfRangeMessage("field", 0);

            // Act / Assert
            Assert.That(
                () => pid.GetField(0),
                Throws.TypeOf<HL7Exception>().With.Message.EqualTo(expected));
        }

        [Test]
        public void GetField_WithRep_FieldNumberZero_ThrowsHL7ExceptionWithFieldCount()
        {
            // Arrange
            var expected = OutOfRangeMessage("field", 0);

            // Act / Assert
            Assert.That(
                () => pid.GetField(0, 0),
                Throws.TypeOf<HL7Exception>().With.Message.EqualTo(expected));
        }
        #endregion

        #region GetStructureName
        [Test]
        public void GetStructureName_ReturnsMsh()
        {
            // Act & Assert
            Assert.That(msh.GetStructureName(), Is.EqualTo("MSH"));
        }

        [Test]
        public void GetStructureName_PID_ReturnsPid()
        {
            // Act & Assert
            Assert.That(pid.GetStructureName(), Is.EqualTo("PID"));
        }
        #endregion

        #region GetFieldDescription
        [Test]
        public void GetFieldDescription_ValidField_ReturnsDescription()
        {
            // Act
            var desc = pid.GetFieldDescription(3);

            // Assert
            Assert.That(desc, Is.EqualTo("Patient Identifier List"));
        }
        #endregion

        #region GetTotalFieldRepetitionsUsed
        [Test]
        public void GetTotalFieldRepetitionsUsed_NoAccess_ReturnsZero()
        {
            // Act & Assert
            Assert.That(pid.GetTotalFieldRepetitionsUsed(3), Is.EqualTo(0));
        }

        [Test]
        public void GetTotalFieldRepetitionsUsed_AfterAccess_ReturnsCount()
        {
            // Arrange
            pid.GetField(3, 0);
            pid.GetField(3, 1);

            // Act & Assert
            Assert.That(pid.GetTotalFieldRepetitionsUsed(3), Is.EqualTo(2));
        }
        #endregion

        #region IsRequired
        [Test]
        public void IsRequired_RequiredField_ReturnsTrue()
        {
            // Act & Assert
            Assert.That(pid.IsRequired(3), Is.True);
        }

        [Test]
        public void IsRequired_OptionalField_ReturnsFalse()
        {
            // Act & Assert
            Assert.That(pid.IsRequired(1), Is.False);
        }

        [Test]
        public void IsRequired_OutOfRange_ThrowsHL7Exception()
        {
            // Arrange
            var expected = OutOfRangeMessage("optionality of field", 9999);

            // Act / Assert
            Assert.That(
                () => pid.IsRequired(9999),
                Throws.TypeOf<HL7Exception>().With.Message.EqualTo(expected));
        }
        #endregion

        #region GetLength
        [Test]
        public void GetLength_ValidField_ReturnsLength()
        {
            // Act & Assert
            // PID-1 is SI with length 4
            Assert.That(pid.GetLength(1), Is.EqualTo(4));
        }

        [Test]
        public void GetLength_OutOfRange_ThrowsHL7Exception()
        {
            // Arrange
            var expected = OutOfRangeMessage("max length of field", 9999);

            // Act / Assert
            Assert.That(
                () => pid.GetLength(9999),
                Throws.TypeOf<HL7Exception>().With.Message.EqualTo(expected));
        }
        #endregion

        #region GetMaxCardinality
        [Test]
        public void GetMaxCardinality_SingleRepField_ReturnsOne()
        {
            // Act & Assert
            // PID-1 maxReps=1
            Assert.That(pid.GetMaxCardinality(1), Is.EqualTo(1));
        }

        [Test]
        public void GetMaxCardinality_UnlimitedRepField_ReturnsIntMaxValue()
        {
            // Act & Assert
            // PID-3 maxReps=0 in definition → stored as int.MaxValue (unlimited)
            Assert.That(pid.GetMaxCardinality(3), Is.EqualTo(int.MaxValue));
        }

        [Test]
        public void GetMaxCardinality_OutOfRange_ThrowsHL7Exception()
        {
            // Arrange
            var expected = OutOfRangeMessage("cardinality of field", 9999);

            // Act / Assert
            Assert.That(
                () => pid.GetMaxCardinality(9999),
                Throws.TypeOf<HL7Exception>().With.Message.EqualTo(expected));
        }
        #endregion

        #region RemoveRepetition
        [Test]
        public void RemoveRepetition_ByIndex_ReducesCount()
        {
            // Arrange
            pid.GetField(3, 0);
            pid.GetField(3, 1);

            // Act
            pid.RemoveRepetition(3, 0);

            // Assert
            Assert.That(pid.GetTotalFieldRepetitionsUsed(3), Is.EqualTo(1));
        }

        [Test]
        public void RemoveRepetition_ByIndex_EmptyField_ThrowsHL7Exception()
        {
            // Act & Assert
            Assert.That(() => pid.RemoveRepetition(3, 0), Throws.TypeOf<HL7Exception>());
        }

        [Test]
        public void RemoveRepetition_ByIndex_OutOfRange_ThrowsHL7Exception()
        {
            // Arrange
            pid.GetField(3, 0);

            // Act & Assert
            Assert.That(() => pid.RemoveRepetition(3, 5), Throws.TypeOf<HL7Exception>());
        }

        [TestCase(0)]
        [TestCase(9999)]
        public void RemoveRepetition_ByIndex_FieldNumberOutOfRange_ThrowsHL7ExceptionWithFieldCount(int fieldNum)
        {
            // Arrange
            var expected = OutOfRangeMessage("field", fieldNum);

            // Act / Assert
            Assert.That(
                () => pid.RemoveRepetition(fieldNum, 0),
                Throws.TypeOf<HL7Exception>().With.Message.EqualTo(expected));
        }

        [Test]
        public void RemoveRepetition_ByItem_ReducesCount()
        {
            // Arrange
            var rep = pid.GetField(3, 0);
            pid.GetField(3, 1);

            // Act
            pid.RemoveRepetition(3, rep);

            // Assert
            Assert.That(pid.GetTotalFieldRepetitionsUsed(3), Is.EqualTo(1));
        }

        [Test]
        public void RemoveRepetition_ByItem_EmptyField_ThrowsHL7Exception()
        {
            // Arrange
            var someType = pid.GetField(1, 0);

            // Act & Assert
            Assert.That(() => pid.RemoveRepetition(3, someType), Throws.TypeOf<HL7Exception>());
        }

        [Test]
        public void RemoveRepetition_ByItem_ItemNotContained_ThrowsHL7Exception()
        {
            // Arrange
            pid.GetField(3, 0);
            var foreignType = pid.GetField(1, 0);

            // Act & Assert
            Assert.That(() => pid.RemoveRepetition(3, foreignType), Throws.TypeOf<HL7Exception>());
        }

        [TestCase(0)]
        [TestCase(9999)]
        public void RemoveRepetition_ByItem_FieldNumberOutOfRange_ThrowsHL7ExceptionWithFieldCount(int fieldNum)
        {
            // Arrange
            var item = pid.GetField(1, 0);
            var expected = OutOfRangeMessage("field", fieldNum);

            // Act / Assert
            Assert.That(
                () => pid.RemoveRepetition(fieldNum, item),
                Throws.TypeOf<HL7Exception>().With.Message.EqualTo(expected));
        }
        #endregion

        #region FindField
        [Test]
        public void FindField_ExistingField_ReturnsZeroBasedIndex()
        {
            // Act & Assert
            // PID-3 description "Patient Identifier List" → stripped → "PatientIdentifierList"
            Assert.That(pid.FindField("PatientIdentifierList"), Is.EqualTo(2));
        }

        [Test]
        public void FindField_NotFound_ReturnsNegativeOne()
        {
            // Act & Assert
            Assert.That(pid.FindField("DoesNotExist"), Is.EqualTo(-1));
        }
        #endregion

#pragma warning disable SA1201
        private string OutOfRangeMessage(string what, int number) =>
            $"Can't retrieve {what} {number} from segment {pid.GetType().FullName} - there are only {pid.NumFields()} fields.";
#pragma warning restore SA1201
    }
}