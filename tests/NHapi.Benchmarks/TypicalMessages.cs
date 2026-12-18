/*
  SPDX-FileCopyrightText: nHapi contributors
  SPDX-License-Identifier: MPL-2.0
*/

namespace NHapi.Benchmarks;

/// <summary>
/// Typical v2.5.1 messages of realistic size, with made-up patient data, for parse and encode benchmarks.
/// </summary>
public static class TypicalMessages
{
    /// <summary>
    /// An ADT^A01 admission with 14 segments: patient, next of kin, visit, observations, allergies, diagnosis and insurance.
    /// </summary>
    public static string AdtA01 { get; } =
        "MSH|^~\\&|PAS|HOSP|EPR|HOSP|20240115083000||ADT^A01^ADT_A01|MSG00002|P|2.5.1|||AL|NE||8859/1|EN\r"
        + "EVN|A01|20240115083000|||USR123^Brown^Alice|20240115082500\r"
        + "PID|1||123456^^^HOSP^MR~987654^^^NHS^NH||Smith^John^A^^Mr^^L||19700101|M|||1 High Street^Flat 2^Leeds^West Yorkshire^LS1 1AA^GBR^H||0113 123 4567^PRN^PH~07700 900123^PRN^CP|0113 765 4321^WPN^PH|EN^English^ISO6391|M^Married^HL70002|C^Christian^HL70006|ACC123^^^HOSP^AN|||A^White British^HL70189\r"
        + "PD1|||Leeds Medical Practice^^G12345|G1234567^Patel^Raj^^^Dr\r"
        + "NK1|1|Smith^Jane^^^Mrs|SPO^Spouse^HL70063|1 High Street^Flat 2^Leeds^West Yorkshire^LS1 1AA^GBR|0113 123 4567^PRN^PH||NOK^Next of kin^HL70131\r"
        + "NK1|2|Smith^Peter|CHD^Child^HL70063|5 Low Lane^^York^^YO1 7HH^GBR|01904 555 666^PRN^PH\r"
        + "PV1|1|I|WARD1^BED2^ROOM3^HOSP||||1234^Jones^Mary^^^Dr|5678^Khan^Omar^^^Dr||MED||||1|||1234^Jones^Mary^^^Dr|IP|IP123^^^HOSP^VN|||||||||||||||||||||||||20240115082500\r"
        + "PV2|||CHEST^Chest pain^L||||||20240118|3\r"
        + "OBX|1|NM|HT^Height^L||178|cm^^UCUM|||||F\r"
        + "OBX|2|NM|WT^Weight^L||82.5|kg^^UCUM|||||F\r"
        + "AL1|1|DA|PEN^Penicillin^L|SV|Rash\r"
        + "AL1|2|FA|NUT^Peanut^L|MO|Swelling\r"
        + "DG1|1||R07.4^Chest pain, unspecified^I10|||A\r"
        + "IN1|1|NHS^National Health Service^L|NHS001|NHS England\r";

    /// <summary>
    /// An ORU^R01 full blood count with 21 segments, 15 of them OBX, one with an escaped ampersand.
    /// </summary>
    public static string OruR01 { get; } =
        "MSH|^~\\&|LAB|HOSP|EPR|HOSP|20240115103000||ORU^R01^ORU_R01|MSG00001|P|2.5.1|||AL|NE\r"
        + "PID|1||123456^^^HOSP^MR~987654^^^NHS^NH||Smith^John^A^^Mr||19700101|M|||1 High Street^^Leeds^^LS1 1AA^GBR||0113 123 4567|||||ACC123\r"
        + "PV1|1|I|WARD1^BED2^ROOM3||||1234^Jones^Mary^^^Dr|||MED||||||||IP123\r"
        + "ORC|RE|ORD123|FIL456||CM\r"
        + "OBR|1|ORD123|FIL456|FBC^Full blood count^LN|||20240115090000|||||||20240115091000||1234^Jones^Mary|||||||20240115100000||HM|F\r"
        + "OBX|1|NM|WBC^WBC count^LN||4.5|10*9/L^^UCUM|4.0-11.0|N|||F|||20240115100000\r"
        + "OBX|2|NM|RBC^RBC count^LN||5.5|10*9/L^^UCUM|4.0-11.0|N|||F|||20240115100000\r"
        + "OBX|3|NM|HGB^HGB count^LN||6.5|10*9/L^^UCUM|4.0-11.0|N|||F|||20240115100000\r"
        + "OBX|4|NM|HCT^HCT count^LN||7.5|10*9/L^^UCUM|4.0-11.0|N|||F|||20240115100000\r"
        + "OBX|5|NM|MCV^MCV count^LN||8.5|10*9/L^^UCUM|4.0-11.0|N|||F|||20240115100000\r"
        + "OBX|6|NM|MCH^MCH count^LN||9.5|10*9/L^^UCUM|4.0-11.0|N|||F|||20240115100000\r"
        + "OBX|7|NM|MCHC^MCHC count^LN||10.5|10*9/L^^UCUM|4.0-11.0|N|||F|||20240115100000\r"
        + "OBX|8|NM|PLT^PLT count^LN||11.5|10*9/L^^UCUM|4.0-11.0|N|||F|||20240115100000\r"
        + "OBX|9|NM|NEUT^NEUT count^LN||12.5|10*9/L^^UCUM|4.0-11.0|N|||F|||20240115100000\r"
        + "OBX|10|NM|LYMPH^LYMPH count^LN||13.5|10*9/L^^UCUM|4.0-11.0|N|||F|||20240115100000\r"
        + "OBX|11|NM|MONO^MONO count^LN||14.5|10*9/L^^UCUM|4.0-11.0|N|||F|||20240115100000\r"
        + "OBX|12|NM|EOS^EOS count^LN||15.5|10*9/L^^UCUM|4.0-11.0|N|||F|||20240115100000\r"
        + "OBX|13|NM|BASO^BASO count^LN||16.5|10*9/L^^UCUM|4.0-11.0|N|||F|||20240115100000\r"
        + "OBX|14|ST|COMMENT^Comment^L||Sample slightly haemolysed \\T\\ re-run advised||||||F\r"
        + "OBX|15|CE|INTERP^Interpretation^L||N^Normal^HL70078||||||F\r"
        + "NTE|1|L|Reviewed by duty biochemist\r";
}
