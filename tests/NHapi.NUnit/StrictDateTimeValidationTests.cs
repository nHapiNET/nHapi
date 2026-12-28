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

    using NHapi.Base;
    using NHapi.Base.Model;
    using NHapi.Base.Parser;
    using NHapi.Base.Util;
    using NHapi.Base.Validation.Implementation;

    [TestFixture]
    public class StrictDateTimeValidationTests
    {
        // Later versions also have an OBX in the patient group, so the path names the observation group.
        private const string Obx5Path = "/.OBSERVATION/OBX-5-1";

        private static readonly string[] AllVersions =
        {
            "2.1", "2.2", "2.3", "2.3.1", "2.4", "2.5", "2.5.1", "2.6", "2.7", "2.7.1", "2.8", "2.8.1",
        };

        private static readonly string[] ValidTimes =
        {
            "13", "00", "23", "0000", "0800", "2359", "093544", "093544.2", "093544.23", "093544.231", "093544.2312",
            "13+0100", "0800-0500", "235959+1100", "235959.9999-1130",
        };

        private static readonly string[] InvalidTimes =
        {
            "garbage", "0", "25", "2400", "2560", "080", "08001", "08:00", "0800Z", "0800 ", " 0800", "0800\n", "080060",
            "0800.5", "080000.", "080000.12345", "20240101", "+0100", "0800+01", "0800+01:00", "0800+2400", "0800+0060",
            "\u0660\u0668\u0660\u0660",
        };

        private static readonly string[] ValidDateTimes =
        {
            "2024", "202404", "20240401", "2024040112", "202404011230", "20240401123045", "20240401123045.1",
            "20240401123045.1234", "2024+0100", "202404+0100", "20240401+0100", "2024040112-0500", "202404010000",
            "20241231235959.9999-0000",
            "20240230", // A pattern doesn't know the length of each month.
        };

        private static readonly string[] InvalidDateTimes =
        {
            "unknown", "0", "202", "2024040", "20240401123", "00000000", "20240001", "20241301", "20240400", "20240132",
            "202404012400", "202404012500", "202404011260", "20240401123060", "2024-04-01", "2024-04-01T12:30:00",
            "20240401 1230", "202404011230\n", "20240401123045Z", "20240401123045.", "20240401123045.12345", "+0100",
            "20240401123045+01", "20240401123045+01:00", "20240401123045+9999", "\u0662\u0660\u0662\u0664",
        };

        #region Value
        [TestCaseSource(nameof(AllVersions))]
        public void Value_TmWithStrictValidation_AcceptsOnlyTimes(string version)
        {
            // Arrange
            var sut = CreatePrimitives(version, "TM", new StrictValidation()).Single();

            // Act & Assert
            AssertValues(sut, ValidTimes, InvalidTimes);
        }

        [TestCaseSource(nameof(AllVersions))]
        public void Value_DateTimeWithStrictValidation_AcceptsOnlyDatesAndTimes(string version)
        {
            // Arrange
            var primitives = CreatePrimitives(version, "TS", new StrictValidation())
                .Concat(CreatePrimitives(version, "DTM", new StrictValidation()))
                .ToList();

            // Act & Assert
            Assert.That(primitives, Is.Not.Empty);
            foreach (var sut in primitives)
            {
                AssertValues(sut, ValidDateTimes, InvalidDateTimes);
            }
        }

        [TestCaseSource(nameof(AllVersions))]
        public void Value_UseLegacyPatterns_AcceptsAnything(string version)
        {
            // Arrange
            var context = new StrictValidation { UseLegacyPatterns = true };
            var time = CreatePrimitives(version, "TM", context).Single();
            var dateTimes = CreatePrimitives(version, "TS", context).Concat(CreatePrimitives(version, "DTM", context));

            // Act & Assert
            AssertValues(time, ValidTimes.Concat(InvalidTimes), new string[0]);
            foreach (var sut in dateTimes)
            {
                AssertValues(sut, ValidDateTimes.Concat(InvalidDateTimes), new string[0]);
            }
        }
        #endregion

        #region Parse
        [TestCaseSource(nameof(AllVersions))]
        public void Parse_ValidTimes_Succeeds(string version)
        {
            // Arrange
            var text = CreateOru(version, "2024040112", "0800+0100");
            var xml = new DefaultXMLParser().Encode(new PipeParser().Parse(text));

            // Act
            var fromPipe = new PipeParser { ValidationContext = new StrictValidation() }.Parse(text);
            var fromXml = new DefaultXMLParser { ValidationContext = new StrictValidation() }.Parse(xml);

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(new Terser(fromPipe).Get("/MSH-7-1"), Is.EqualTo("2024040112"));
                Assert.That(new Terser(fromPipe).Get(Obx5Path), Is.EqualTo("0800+0100"));
                Assert.That(new Terser(fromXml).Get("/MSH-7-1"), Is.EqualTo("2024040112"));
                Assert.That(new Terser(fromXml).Get(Obx5Path), Is.EqualTo("0800+0100"));
            });
        }

        [Test]
        public void Parse_InvalidTime_ThrowsUnlessLegacy(
            [ValueSource(nameof(AllVersions))] string version,
            [Values] bool invalidDateTime)
        {
            // Arrange
            var text = invalidDateTime
                ? CreateOru(version, "2024-04-01", "0800")
                : CreateOru(version, "20240401", "2400");
            var xml = new DefaultXMLParser().Encode(new PipeParser().Parse(text));
            var strict = new StrictValidation();
            var legacy = new StrictValidation { UseLegacyPatterns = true };

            // Act & Assert
            Assert.Multiple(() =>
            {
                Assert.That(
                    () => new PipeParser { ValidationContext = strict }.Parse(text),
                    Throws.InstanceOf<HL7Exception>());
                Assert.That(
                    () => new DefaultXMLParser { ValidationContext = strict }.Parse(xml),
                    Throws.InstanceOf<HL7Exception>());
                Assert.That(() => new PipeParser { ValidationContext = legacy }.Parse(text), Throws.Nothing);
                Assert.That(() => new DefaultXMLParser { ValidationContext = legacy }.Parse(xml), Throws.Nothing);
            });
        }
        #endregion

        private static void AssertValues(IPrimitive sut, IEnumerable<string> valid, IEnumerable<string> invalid)
        {
            Assert.Multiple(() =>
            {
                foreach (var value in valid)
                {
                    Assert.That(() => sut.Value = value, Throws.Nothing, $"{sut.TypeName} '{value}'");
                    Assert.That(sut.Value, Is.EqualTo(value));
                }

                foreach (var value in invalid)
                {
                    Assert.That(
                        () => sut.Value = value,
                        Throws.TypeOf<DataTypeException>(),
                        $"{sut.TypeName} '{value}'");
                }
            });
        }

        // TS gives its first component. The result is empty when the version doesn't have the type.
        private static IEnumerable<IPrimitive> CreatePrimitives(
            string version,
            string typeName,
            StrictValidation context)
        {
            var factory = new DefaultModelClassFactory();
            var type = factory.GetTypeClass(typeName, version);
            if (type == null)
            {
                yield break;
            }

            var message = (IMessage)Activator.CreateInstance(factory.GetMessageClass("ACK", version, true), factory);
            message.ValidationContext = context;
            var instance = Activator.CreateInstance(type, message);
            yield return instance is IComposite composite
                ? (IPrimitive)composite.Components[0]
                : (IPrimitive)instance;
        }

        private static string CreateOru(string version, string messageTime, string observedTime)
        {
            return $"MSH|^~\\&|LAB|HOSP|EHR|HOSP|{messageTime}||ORU^R01|1|P|{version}\r"
                 + "PID|1||12345\r"
                 + "OBR|1|||REPORT\r"
                 + $"OBX|1|TM|REPORT||{observedTime}\r";
        }
    }
}