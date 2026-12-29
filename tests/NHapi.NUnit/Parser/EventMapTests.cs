/*
  SPDX-FileCopyrightText: nHapi contributors
  SPDX-License-Identifier: MPL-2.0
*/

namespace NHapi.NUnit.Parser
{
    using global::NUnit.Framework;

    using NHapi.Base.Parser;

    /// <summary>
    /// Tests that a message without MSH-9.3 gets the structure that the standard gives its event.
    /// </summary>
    [TestFixture]
    public class EventMapTests
    {
        [TestCase("2.3", "MFK", "M06 M08 M09 M10 M11", "MFK_M01")]
        [TestCase("2.3", "ORR", "O02", "ORR_O02")]
        [TestCase("2.3", "ORU", "W01", "ORU_R01")]
        [TestCase("2.3", "RRE", "O02", "RRE_O01")]
        [TestCase("2.3.1", "MFK", "M02 M03 M07 M08 M09 M10 M11", "MFK_M01")]
        [TestCase("2.3.1", "MFR", "M02 M03 M04 M05 M06", "MFR_M01")]
        [TestCase("2.3.1", "QRY", "R04", "QRY_R02")]
        [TestCase("2.3.1", "ROR", "ROR R0R", "ROR_R0R")]
        [TestCase("2.3.1", "RPA", "I09 I10 I11", "RPA_I08")]
        [TestCase("2.3.1", "RRI", "I13 I14 I15", "RRI_I12")]
        [TestCase("2.3.1", "SRR", "S02 S03 S04 S05 S06 S07 S08 S09 S10 S11", "SRR_S01")]
        [TestCase("2.4", "MFK", "M02 M03 M04 M05 M06 M07 M08 M09 M10 M11", "MFK_M01")]
        [TestCase("2.4", "MFR", "M02 M03 M04 M05 M06", "MFR_M01")]
        [TestCase("2.4", "RDY", "Z80", "RSP_K15")]
        [TestCase("2.4", "RDY", "Z98", "RDY_K15")]
        [TestCase("2.4", "RPA", "I09 I10 I11", "RPA_I08")]
        [TestCase("2.4", "RRI", "I13 I14 I15", "RRI_I12")]
        [TestCase("2.4", "RSP", "Z84", "RSP_K13")]
        [TestCase("2.4", "RTB", "Z76 Z78 Z92 Z94 Z96", "RTB_K13")]
        [TestCase("2.4", "SRR", "S02 S03 S04 S05 S06 S07 S08 S09 S10 S11", "SRR_S01")]
        [TestCase("2.5", "MFK", "M02 M03 M04 M05 M06 M07 M08 M09 M10 M11 M12 M13 M14 M15", "MFK_M01")]
        [TestCase("2.5", "MFR", "M02 M03 M08 M09 M10 M11 M12 M13 M14", "MFR_M01")]
        [TestCase("2.5", "RPA", "I09 I10 I11", "RPA_I08")]
        [TestCase("2.5", "RRI", "I13 I14 I15", "RRI_I12")]
        [TestCase("2.5", "RTB", "Z92", "RTB_K13")]
        [TestCase("2.5", "SRR", "S02 S03 S04 S05 S06 S07 S08 S09 S10 S11", "SRR_S01")]
        [TestCase("2.5.1", "DSR", "Q03", "DSR_Q03")]
        [TestCase("2.5.1", "EDR", "R07", "EDR_R07")]
        [TestCase("2.5.1", "EQQ", "Q04", "EQQ_Q04")]
        [TestCase("2.5.1", "ERP", "R09", "ERP_R09")]
        [TestCase("2.5.1", "MFK", "M02 M03 M04 M05 M06 M07 M08 M09 M10 M11 M12 M13 M14 M15", "MFK_M01")]
        [TestCase("2.5.1", "MFR", "M02 M03 M08 M09 M10 M11 M12 M13 M14", "MFR_M01")]
        [TestCase("2.5.1", "QRY", "Q01", "QRY_Q01")]
        [TestCase("2.5.1", "QRY", "Q02", "QRY_Q02")]
        [TestCase("2.5.1", "RPA", "I09 I10 I11", "RPA_I08")]
        [TestCase("2.5.1", "RQQ", "Q09", "RQQ_Q09")]
        [TestCase("2.5.1", "RRI", "I13 I14 I15", "RRI_I12")]
        [TestCase("2.5.1", "SPQ", "Q08", "SPQ_Q08")]
        [TestCase("2.5.1", "SRR", "S02 S03 S04 S05 S06 S07 S08 S09 S10 S11", "SRR_S01")]
        [TestCase("2.5.1", "TBR", "R08", "TBR_R08")]
        [TestCase("2.5.1", "UDM", "Q05", "UDM_Q05")]
        [TestCase("2.5.1", "VQQ", "Q07", "VQQ_Q07")]
        [TestCase("2.6", "MFK", "M02 M03 M04 M05 M06 M07 M08 M09 M10 M11 M12 M13 M14 M15 M16 M17", "MFK_M01")]
        [TestCase("2.6", "MFQ", "M02 M03 M04 M05 M06 M07 M08 M09 M10 M11 M12 M13 M14 M15 M16 M17", "MFQ_M01")]
        [TestCase("2.6", "MFR", "M02 M03 M08 M09 M10 M11 M12 M13 M14 M15 M16 M17", "MFR_M01")]
        [TestCase("2.6", "REF", "I13 I14 I15", "REF_I12")]
        [TestCase("2.6", "RPA", "I09 I10 I11", "RPA_I08")]
        [TestCase("2.6", "RRI", "I13 I14 I15", "RRI_I12")]
        [TestCase("2.6", "SRR", "S02 S03 S04 S05 S06 S07 S08 S09 S10 S11", "SRR_S01")]
        [TestCase("2.7", "MFK", "M02 M03 M04 M05 M06 M07 M08 M09 M10 M11 M12 M13 M14 M15 M16 M17", "MFK_M01")]
        [TestCase("2.7", "RPA", "I09 I10 I11", "RPA_I08")]
        [TestCase("2.7", "RRI", "I13 I14 I15", "RRI_I12")]
        [TestCase("2.7", "SRR", "S02 S03 S04 S05 S06 S07 S08 S09 S10 S11", "SRR_S01")]
        [TestCase("2.7.1", "CCR", "I17 I18", "CCR_I16")]
        [TestCase("2.7.1", "CRM", "C02 C03 C04 C05 C06 C07 C08", "CRM_C01")]
        [TestCase("2.7.1", "CSU", "C10 C11 C12", "CSU_C09")]
        [TestCase("2.7.1", "MFK", "M02 M03 M04 M05 M06 M07 M08 M09 M10 M11 M12 M13 M14 M15 M16 M17", "MFK_M01")]
        [TestCase("2.7.1", "PEX", "P08", "PEX_P07")]
        [TestCase("2.7.1", "QBP", "Q22 Q23 Q24 Q25 Q32", "QBP_Q21")]
        [TestCase("2.7.1", "QBP", "Q31 Z81 Z85 Z87 Z89", "QBP_Q11")]
        [TestCase("2.7.1", "QBP", "Z75 Z77 Z91 Z93 Z95 Z99", "QBP_Q13")]
        [TestCase("2.7.1", "QBP", "Z79 Z97", "QBP_Q15")]
        [TestCase("2.7.1", "QRY", "PC9 PCE PCK", "QRY_PC4")]
        [TestCase("2.7.1", "QSB", "Z83", "QSB_Q16")]
        [TestCase("2.7.1", "RDE", "O25", "RDE_O11")]
        [TestCase("2.7.1", "RDY", "Z98", "RDY_K15")]
        [TestCase("2.7.1", "RPA", "I09 I10 I11", "RPA_I08")]
        [TestCase("2.7.1", "RRE", "O26", "RRE_O12")]
        [TestCase("2.7.1", "RRI", "I13 I14 I15", "RRI_I12")]
        [TestCase("2.7.1", "RSP", "K24", "RSP_K23")]
        [TestCase("2.7.1", "RSP", "Z84", "RSP_K11")]
        [TestCase("2.7.1", "RTB", "Z76 Z78 Z92 Z94 Z96", "RTB_K13")]
        [TestCase("2.7.1", "SRR", "S02 S03 S04 S05 S06 S07 S08 S09 S10 S11", "SRR_S01")]
        [TestCase("2.8", "DBU", "O42", "DBC_O42")]
        [TestCase("2.8", "MFK", "M02 M03 M04 M05 M06 M07 M08 M09 M10 M11 M12 M13 M14 M15 M16 M17", "MFK_M01")]
        [TestCase("2.8", "QBP", "Z75 Z77 Z91 Z93 Z95", "QBP_Q13")]
        [TestCase("2.8", "QBP", "Z79 Z97", "QBP_Q15")]
        [TestCase("2.8", "QBP", "Z81 Z85", "QBP_Q11")]
        [TestCase("2.8", "RPA", "I09 I10 I11", "RPA_I08")]
        [TestCase("2.8", "RRI", "I13 I14 I15", "RRI_I12")]
        [TestCase("2.8", "SRR", "S02 S03 S04 S05 S06 S07 S08 S09 S10 S11", "SRR_S01")]
        [TestCase("2.8.1", "DBU", "O42", "DBC_O42")]
        [TestCase("2.8.1", "MFK", "M02 M03 M04 M05 M06 M07 M08 M09 M10 M11 M12 M13 M14 M15 M16 M17", "MFK_M01")]
        [TestCase("2.8.1", "QBP", "Z75 Z77 Z91 Z93 Z95", "QBP_Q13")]
        [TestCase("2.8.1", "QBP", "Z79 Z97", "QBP_Q15")]
        [TestCase("2.8.1", "QBP", "Z81 Z85", "QBP_Q11")]
        [TestCase("2.8.1", "RPA", "I09 I10 I11", "RPA_I08")]
        [TestCase("2.8.1", "RRI", "I13 I14 I15", "RRI_I12")]
        [TestCase("2.8.1", "SRR", "S02 S03 S04 S05 S06 S07 S08 S09 S10 S11", "SRR_S01")]
        public void Parse_NoMessageStructure_ReturnsTypedMessage(
            string version,
            string messageType,
            string events,
            string expectedStructure)
        {
            // Arrange
            var expectedType = $"NHapi.Model.V{version.Replace(".", string.Empty)}.Message.{expectedStructure}";
            var parser = new PipeParser();

            Assert.Multiple(() =>
            {
                foreach (var eventCode in events.Split(' '))
                {
                    var input = $"MSH|^~\\&|||||||{messageType}^{eventCode}|1|P|{version}\r";

                    // Act
                    var message = parser.Parse(input);

                    // Assert
                    Assert.That(message.GetType().FullName, Is.EqualTo(expectedType), $"{messageType}^{eventCode}");
                }
            });
        }
    }
}