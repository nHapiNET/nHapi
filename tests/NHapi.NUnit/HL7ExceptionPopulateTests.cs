/*
  SPDX-FileCopyrightText: nHapi contributors
  SPDX-License-Identifier: MPL-2.0
*/

namespace NHapi.NUnit
{
    using System;

    using global::NUnit.Framework;

    using NHapi.Base;
    using NHapi.Base.Model;
    using NHapi.Base.Parser;

    [TestFixture]
    public class HL7ExceptionPopulateTests
    {
        #region Populate
        [TestCase("2.1")]
        [TestCase("2.2")]
        [TestCase("2.3")]
        [TestCase("2.3.1")]
        [TestCase("2.4")]
        [TestCase("2.5")]
        [TestCase("2.5.1")]
        [TestCase("2.6")]
        [TestCase("2.7")]
        [TestCase("2.7.1")]
        [TestCase("2.8")]
        [TestCase("2.8.1")]
        public void Populate_ErrSegmentOfEachVersion_EncodesNumericErrorCode(string version)
        {
            // Arrange
            var sut = new HL7Exception("Bad date", ErrorCode.DATA_TYPE_ERROR)
            {
                SegmentName = "PID",
                SegmentRepetition = 1,
                FieldPosition = 7,
            };
            var factory = new DefaultModelClassFactory();
            var message = (IMessage)Activator.CreateInstance(factory.GetMessageClass("ACK", version, true), factory);
            var err = (ISegment)Activator.CreateInstance(factory.GetSegmentClass("ERR", version), message, factory);

            // Act
            sut.Populate(err);

            // Assert
            Assert.That(
                PipeParser.Encode(err, new EncodingCharacters('|', "^~\\&")),
                Is.EqualTo("ERR|PID^1^7^102&Data type error&HL70357&&Bad date: Segment: PID (rep 1) Field #7"));
        }
        #endregion
    }
}