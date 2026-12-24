/*
  SPDX-FileCopyrightText: nHapi contributors
  SPDX-License-Identifier: MPL-2.0
*/

namespace NHapi.NUnit
{
    using System;
    using System.Collections.Generic;
    using System.Linq;

    using global::NUnit.Framework;

    using NHapi.Base.Model;
    using NHapi.Base.Parser;
    using NHapi.Model.V281.Message;
    using NHapi.Model.V281.Segment;

    /// <summary>
    /// Tests that each property of RF1 in v2.8.1 uses the field number from the standard (see 11.8.1).
    /// </summary>
    [TestFixture]
    public class Rf1V281Tests
    {
        private static readonly Func<RF1, IPrimitive>[] Fields =
        {
            rf1 => rf1.ReferralStatus.Identifier,
            rf1 => rf1.ReferralPriority.Identifier,
            rf1 => rf1.ReferralType.Identifier,
            rf1 => rf1.GetReferralDisposition(0).Identifier,
            rf1 => rf1.ReferralCategory.Identifier,
            rf1 => rf1.OriginatingReferralIdentifier.EntityIdentifier,
            rf1 => rf1.EffectiveDate,
            rf1 => rf1.ExpirationDate,
            rf1 => rf1.ProcessDate,
            rf1 => rf1.GetReferralReason(0).Identifier,
            rf1 => rf1.GetExternalReferralIdentifier(0).EntityIdentifier,
            rf1 => rf1.ReferralDocumentationCompletionStatus.Identifier,
            rf1 => rf1.PlannedTreatmentStopDate,
            rf1 => rf1.ReferralReasonText,
            rf1 => rf1.NumberOfAuthorizedTreatmentsUnits.Quantity,
            rf1 => rf1.NumberOfUsedTreatmentsUnits.Quantity,
            rf1 => rf1.NumberOfScheduleTreatmentsUnits.Quantity,
            rf1 => rf1.RemainingBenefitAmount.Quantity,
            rf1 => rf1.AuthorizedProvider.OrganizationName,
            rf1 => rf1.AuthorizedHealthProfessional.PersonIdentifier,
            rf1 => rf1.SourceText,
            rf1 => rf1.SourceDate,
            rf1 => rf1.SourcePhone.TelephoneNumber,
            rf1 => rf1.Comment,
            rf1 => rf1.ActionCode,
        };

        // The values are valid for every type here, and each one is different.
        private static readonly string[] Values = Enumerable.Range(1, Fields.Length).Select(n => $"{2000 + n}").ToArray();

        private static IEnumerable<TestCaseData> FieldNumbers => Enumerable.Range(1, Fields.Length).Select(n => new TestCaseData(n));

        [TestCaseSource(nameof(FieldNumbers))]
        public void Property_ReadsFieldFromPipeMessage(int number)
        {
            // Arrange
            var text = "MSH|^~\\&|||||||REF^I12^REF_I12|1|P|2.8.1\rRF1|" + string.Join("|", Values);

            // Act
            var message = (REF_I12)new PipeParser().Parse(text);

            // Assert
            Assert.That(Fields[number - 1](message.RF1).Value, Is.EqualTo(Values[number - 1]));
        }

        [TestCaseSource(nameof(FieldNumbers))]
        public void Property_WritesFieldToPipeMessage(int number)
        {
            // Arrange
            var message = CreateMessage();

            // Act
            Fields[number - 1](message.RF1).Value = Values[number - 1];

            // Assert
            var segment = new PipeParser().Encode(message).Split('\r').Single(line => line.StartsWith("RF1", StringComparison.Ordinal));
            Assert.That(segment, Is.EqualTo("RF1" + new string('|', number) + Values[number - 1]));
        }

        [TestCaseSource(nameof(FieldNumbers))]
        public void Property_WritesAndReadsFieldInXml(int number)
        {
            // Arrange
            var parser = new DefaultXMLParser();
            var message = CreateMessage();

            // Act
            Fields[number - 1](message.RF1).Value = Values[number - 1];
            var xml = parser.Encode(message);
            var parsed = (REF_I12)parser.Parse(xml);

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(xml, Does.Contain($"<RF1.{number}>"));
                Assert.That(Fields[number - 1](parsed.RF1).Value, Is.EqualTo(Values[number - 1]));
            });
        }

        private static REF_I12 CreateMessage()
        {
            return (REF_I12)new PipeParser().Parse("MSH|^~\\&|||||||REF^I12^REF_I12|1|P|2.8.1");
        }
    }
}