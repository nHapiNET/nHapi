/*
  SPDX-FileCopyrightText: nHapi contributors
  SPDX-License-Identifier: MPL-2.0
*/

namespace NHapi.Base.NUnit
{
    using System;

    using global::NUnit.Framework;

    using NHapi.Base.Model;
    using NHapi.Base.Parser;
    using NHapi.Model.V24.Segment;

    [TestFixture]
    public class HL7ExceptionTests
    {
        #region Constructor
        [Test]
        public void MessageConstructor_StoresMessage()
        {
            // Arrange / Act
            var sut = new HL7Exception("parse failed");

            // Assert
            Assert.That(sut.Message, Does.StartWith("parse failed"));
        }

        [Test]
        public void MessageConstructor_DefaultsErrorCodeToApplicationInternalError()
        {
            // Arrange / Act
            var sut = new HL7Exception("parse failed");

            // Assert
            Assert.That(sut.ErrorCode, Is.EqualTo(ErrorCode.APPLICATION_INTERNAL_ERROR));
        }

        [Test]
        public void MessageAndCauseConstructor_StoresMessageAndInnerException()
        {
            // Arrange
            var inner = new Exception("root cause");

            // Act
            var sut = new HL7Exception("outer", inner);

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
            var sut = new HL7Exception("bad version", ErrorCode.UNSUPPORTED_VERSION_ID);

            // Assert
            Assert.That(sut.ErrorCode, Is.EqualTo(ErrorCode.UNSUPPORTED_VERSION_ID));
        }

        [Test]
        public void ErrorCodeAndCauseConstructor_StoresAllThree()
        {
            // Arrange
            var inner = new Exception("cause");

            // Act
            var sut = new HL7Exception("bad type", ErrorCode.UNSUPPORTED_MESSAGE_TYPE, inner);

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(sut.ErrorCode, Is.EqualTo(ErrorCode.UNSUPPORTED_MESSAGE_TYPE));
                Assert.That(sut.InnerException, Is.SameAs(inner));
            });
        }

        [Test]
        public void ObsoleteIntErrorCodeConstructor_MapsToErrorCodeEnum()
        {
            // Arrange / Act
#pragma warning disable CS0618
            var sut = new HL7Exception("bad segment", 100);
#pragma warning restore CS0618

            // Assert
            Assert.That(sut.ErrorCode, Is.EqualTo(ErrorCode.SEGMENT_SEQUENCE_ERROR));
        }

        [Test]
        public void ObsoleteIntErrorCodeAndCauseConstructor_MapsToErrorCodeEnum()
        {
            // Arrange
            var inner = new Exception("cause");

            // Act
#pragma warning disable CS0618
            var sut = new HL7Exception("bad field", 102, inner);
#pragma warning restore CS0618

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(sut.ErrorCode, Is.EqualTo(ErrorCode.DATA_TYPE_ERROR));
                Assert.That(sut.InnerException, Is.SameAs(inner));
            });
        }
        #endregion

        #region SegmentName
        [Test]
        public void SegmentName_DefaultsToNull()
        {
            // Arrange
            var sut = new HL7Exception("error");

            // Act / Assert
            Assert.That(sut.SegmentName, Is.Null);
        }

        [Test]
        public void SegmentName_CanBeSet()
        {
            // Arrange
            var sut = new HL7Exception("error");

            // Act
            sut.SegmentName = "PID";

            // Assert
            Assert.That(sut.SegmentName, Is.EqualTo("PID"));
        }
        #endregion

        #region SegmentRepetition
        [Test]
        public void SegmentRepetition_DefaultsToMinusOne()
        {
            // Arrange
            var sut = new HL7Exception("error");

            // Act / Assert
            Assert.That(sut.SegmentRepetition, Is.EqualTo(-1));
        }

        [Test]
        public void SegmentRepetition_CanBeSet()
        {
            // Arrange
            var sut = new HL7Exception("error");

            // Act
            sut.SegmentRepetition = 2;

            // Assert
            Assert.That(sut.SegmentRepetition, Is.EqualTo(2));
        }
        #endregion

        #region FieldPosition
        [Test]
        public void FieldPosition_DefaultsToMinusOne()
        {
            // Arrange
            var sut = new HL7Exception("error");

            // Act / Assert
            Assert.That(sut.FieldPosition, Is.EqualTo(-1));
        }

        [Test]
        public void FieldPosition_CanBeSet()
        {
            // Arrange
            var sut = new HL7Exception("error");

            // Act
            sut.FieldPosition = 5;

            // Assert
            Assert.That(sut.FieldPosition, Is.EqualTo(5));
        }
        #endregion

        #region Populate
        [Test]
        public void Populate_NonErrSegment_ThrowsHL7Exception()
        {
            // Arrange
            var sut = new HL7Exception("invalid");
            var parser = new PipeParser();
            var msg = parser.Parse(
                "MSH|^~\\&|A|B|C|D|20060704||ADT^A01|1|P|2.4\r"
              + "EVN|\rPID|\rPV1|\r");
            var msh = (ISegment)msg.GetStructure("MSH");

            // Act / Assert
            Assert.That(() => sut.Populate(msh), Throws.TypeOf<HL7Exception>());
        }

        [TestCase(ErrorCode.MESSAGE_ACCEPTED, "0")]
        [TestCase(ErrorCode.SEGMENT_SEQUENCE_ERROR, "100")]
        [TestCase(ErrorCode.REQUIRED_FIELD_MISSING, "101")]
        [TestCase(ErrorCode.DATA_TYPE_ERROR, "102")]
        [TestCase(ErrorCode.TABLE_VALUE_NOT_FOUND, "103")]
        [TestCase(ErrorCode.UNSUPPORTED_MESSAGE_TYPE, "200")]
        [TestCase(ErrorCode.UNSUPPORTED_EVENT_CODE, "201")]
        [TestCase(ErrorCode.UNSUPPORTED_PROCESSING_ID, "202")]
        [TestCase(ErrorCode.UNSUPPORTED_VERSION_ID, "203")]
        [TestCase(ErrorCode.UNKNOWN_KEY_IDENTIFIER, "204")]
        [TestCase(ErrorCode.DUPLICATE_KEY_IDENTIFIER, "205")]
        [TestCase(ErrorCode.APPLICATION_RECORD_LOCKED, "206")]
        [TestCase(ErrorCode.APPLICATION_INTERNAL_ERROR, "207")]
        public void Populate_ErrSegment_WritesNumericErrorCode(ErrorCode errorCode, string expected)
        {
            // Arrange
            var sut = new HL7Exception("bad value", errorCode);
            var err = new ERR(new NHapi.Model.V24.Message.ADT_A01(), new DefaultModelClassFactory());

            // Act
            sut.Populate(err);

            // Assert
            Assert.That(NHapi.Base.Util.Terser.Get(err, 1, 0, 4, 1), Is.EqualTo(expected));
        }

        [Test]
        public void Populate_ErrSegmentWithExistingError_AppendsRepetition()
        {
            // Arrange
            var err = new ERR(new NHapi.Model.V24.Message.ADT_A01(), new DefaultModelClassFactory());
            new HL7Exception("first", ErrorCode.REQUIRED_FIELD_MISSING).Populate(err);
            var sut = new HL7Exception("second", ErrorCode.DATA_TYPE_ERROR);

            // Act
            sut.Populate(err);

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(NHapi.Base.Util.Terser.Get(err, 1, 0, 4, 1), Is.EqualTo("101"));
                Assert.That(NHapi.Base.Util.Terser.Get(err, 1, 1, 4, 1), Is.EqualTo("102"));
            });
        }

        [Test]
        public void Populate_ErrSegment_WithSegmentName_WritesNameToField()
        {
            // Arrange
            var sut = new HL7Exception("bad segment") { SegmentName = "PID" };
            var err = new ERR(new NHapi.Model.V24.Message.ADT_A01(), new DefaultModelClassFactory());

            // Act
            sut.Populate(err);

            // Assert -- ERR.1.1 receives the segment name
            var segName = NHapi.Base.Util.Terser.Get(err, 1, 0, 1, 1);
            Assert.That(segName, Is.EqualTo("PID"));
        }

        [Test]
        public void Populate_ErrSegment_WithRepetitionAndField_WritesBothToFields()
        {
            // Arrange
            var sut = new HL7Exception("bad field")
            {
                SegmentRepetition = 2,
                FieldPosition = 5,
            };
            var err = new ERR(new NHapi.Model.V24.Message.ADT_A01(), new DefaultModelClassFactory());

            // Act
            sut.Populate(err);

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(NHapi.Base.Util.Terser.Get(err, 1, 0, 2, 1), Is.EqualTo("2"));
                Assert.That(NHapi.Base.Util.Terser.Get(err, 1, 0, 3, 1), Is.EqualTo("5"));
            });
        }

        [Test]
        public void ObsoletePopulate_DelegatesToPopulate()
        {
            // Arrange
            var sut = new HL7Exception("error");
            var err = new ERR(new NHapi.Model.V24.Message.ADT_A01(), new DefaultModelClassFactory());

            // Act / Assert
#pragma warning disable CS0618
            Assert.That(() => sut.populate(err), Throws.Nothing);
#pragma warning restore CS0618
        }
        #endregion

        #region Message
        [Test]
        public void Message_NoLocationSet_ReturnsBaseMessage()
        {
            // Arrange
            var sut = new HL7Exception("parse failed");

            // Act / Assert
            Assert.That(sut.Message, Is.EqualTo("parse failed"));
        }

        [Test]
        public void Message_WithSegmentName_AppendsSegmentInfo()
        {
            // Arrange
            var sut = new HL7Exception("invalid value") { SegmentName = "OBX" };

            // Act / Assert
            Assert.That(sut.Message, Does.Contain("OBX"));
        }

        [Test]
        public void Message_WithSegmentRepetition_AppendsRepetitionInfo()
        {
            // Arrange
            var sut = new HL7Exception("invalid value") { SegmentRepetition = 3 };

            // Act / Assert
            Assert.That(sut.Message, Does.Contain("3"));
        }

        [Test]
        public void Message_WithFieldPosition_AppendsFieldInfo()
        {
            // Arrange
            var sut = new HL7Exception("invalid value") { FieldPosition = 7 };

            // Act / Assert
            Assert.That(sut.Message, Does.Contain("7"));
        }

        [Test]
        public void Message_WithAllLocationFieldsSet_AppendsAll()
        {
            // Arrange
            var sut = new HL7Exception("invalid value")
            {
                SegmentName = "PID",
                SegmentRepetition = 1,
                FieldPosition = 5,
            };

            // Act
            var msg = sut.Message;

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(msg, Does.Contain("invalid value"));
                Assert.That(msg, Does.Contain("PID"));
                Assert.That(msg, Does.Contain("1"));
                Assert.That(msg, Does.Contain("5"));
            });
        }
        #endregion
    }
}
