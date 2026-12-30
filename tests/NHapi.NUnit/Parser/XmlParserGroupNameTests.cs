/*
  SPDX-FileCopyrightText: nHapi contributors
  SPDX-License-Identifier: MPL-2.0
*/

namespace NHapi.NUnit.Parser
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Reflection;
    using System.Xml;

    using global::NUnit.Framework;

    using NHapi.Base.Model;
    using NHapi.Base.Parser;
    using NHapi.Base.Util;
    using NHapi.Model.V25.Message;

    /// <summary>
    /// Tests the element names of groups in XML: a group is always MESSAGE.GROUP, whatever the length of its
    /// name. Earlier versions wrote short names (GOA for GOAL), which are still read.
    /// </summary>
    [TestFixture]
    public class XmlParserGroupNameTests
    {
        private const string NameSpace = "urn:hl7-org:v2xml";

        private const string PglPc6 =
            "MSH|^~\\&|||||20260101||PGL^PC6^PGL_PC6|1|P|2.5\r"
            + "PID|||1\r"
            + "GOL|AD|20260101|A\rNTE|1||note A\r"
            + "GOL|AD|20260101|B\rNTE|1||note B\r";

        private const string RgvO15 =
            "MSH|^~\\&|||||20260101||RGV^O15^RGV_O15|1|P|2.5\r"
            + "ORC|RE|1\r"
            + "RXG|1||^^^20260101|A|1||mg\rTQ1|1\rRXR|PO\r"
            + "RXG|2||^^^20260102|B|2||mg\rTQ1|1\rRXR|IV\r";

        private const string RrgO16 =
            "MSH|^~\\&|||||20260101||RRG^O16^RRG_O16|1|P|2.5\r"
            + "MSA|AA|1\r"
            + "PID|||1\r"
            + "ORC|OK|1\rRXG|1||^^^20260101|A|1||mg\rTQ1|1\rRXR|PO\r";

        private static readonly string[] Versions =
        {
            "21", "22", "23", "231", "24", "25", "251", "26", "27", "271", "28", "281",
        };

        [TestCase(PglPc6, "PGL_PC6.GOAL", "GOA", 2)]
        [TestCase(RgvO15, "RGV_O15.GIVE", "GIV", 2)]
        [TestCase(RrgO16, "RRG_O16.GIVE", "GIV", 1)]
        public void Encode_GroupWithFourLetterName_WritesMessageAndGroupName(
            string er7,
            string elementName,
            string shortName,
            int count)
        {
            // Act
            var document = Load(new DefaultXMLParser().Encode(new PipeParser().Parse(er7)));

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(document.GetElementsByTagName(elementName), Has.Count.EqualTo(count));
                Assert.That(document.GetElementsByTagName(shortName), Has.Count.Zero);
            });
        }

        [TestCase(PglPc6, "PGL_PC6.GOAL", "GOA", "right")]
        [TestCase(PglPc6, "PGL_PC6.GOAL", "GOA", "short")]
        [TestCase(PglPc6, "PGL_PC6.GOAL", "GOA", "right,short")]
        [TestCase(PglPc6, "PGL_PC6.GOAL", "GOA", "short,right")]
        [TestCase(RgvO15, "RGV_O15.GIVE", "GIV", "right")]
        [TestCase(RgvO15, "RGV_O15.GIVE", "GIV", "short")]
        [TestCase(RgvO15, "RGV_O15.GIVE", "GIV", "right,short")]
        [TestCase(RgvO15, "RGV_O15.GIVE", "GIV", "short,right")]
        [TestCase(RrgO16, "RRG_O16.GIVE", "GIV", "right")]
        [TestCase(RrgO16, "RRG_O16.GIVE", "GIV", "short")]
        public void Parse_RightAndShortGroupNames_KeepsAllSegmentsInOrder(
            string er7,
            string elementName,
            string shortName,
            string names)
        {
            // Arrange
            var xml = WithGroupNames(er7, elementName, shortName, names.Split(','));

            // Act
            var message = new DefaultXMLParser().Parse(xml);

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(new PipeParser().Encode(message), Is.EqualTo(er7));
                Assert.That(AllNames(message), Is.EqualTo(AllNames(new PipeParser().Parse(er7))));
            });
        }

        [TestCase(PglPc6, "PGL_PC6.GOAL", "GOA", "right")]
        [TestCase(PglPc6, "PGL_PC6.GOAL", "GOA", "short")]
        [TestCase(PglPc6, "PGL_PC6.GOAL", "GOA", "right,short")]
        [TestCase(RgvO15, "RGV_O15.GIVE", "GIV", "right")]
        [TestCase(RrgO16, "RRG_O16.GIVE", "GIV", "right")]
        public void Parse_LegacyParserAndRightOrShortGroupNames_KeepsAllSegmentsInOrder(
            string er7,
            string elementName,
            string shortName,
            string names)
        {
            // Arrange
            var xml = WithGroupNames(er7, elementName, shortName, names.Split(','))
                .Replace($" xmlns=\"{NameSpace}\"", string.Empty);

            // Act
            var message = new LegacyDefaultXMLParser().Parse(xml);

            // Assert
            Assert.That(new PipeParser().Encode(message), Is.EqualTo(er7));
        }

        [TestCase(PglPc6, "GOA", "PGL_PC6.GOAL")]
        [TestCase(RgvO15, "GIV", "RGV_O15.GIVE")]
        public void Encode_LegacyParser_StillWritesShortGroupNames(string er7, string shortName, string elementName)
        {
            // Act
            var document = Load(new LegacyDefaultXMLParser().Encode(new PipeParser().Parse(er7)));

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(document.GetElementsByTagName(shortName), Has.Count.EqualTo(2));
                Assert.That(document.GetElementsByTagName(elementName), Has.Count.Zero);
            });
        }

        [Test]
        public void Parse_LegacyParserAndRightNameOfDietGroup_ReadsDiet()
        {
            // Arrange
            const string xml =
                "<OMD_O03><MSH><MSH.1>|</MSH.1><MSH.2>^~\\&amp;</MSH.2><MSH.9><MSG.1>OMD</MSG.1><MSG.2>O03</MSG.2>"
                + "</MSH.9><MSH.12><VID.1>2.5</VID.1></MSH.12></MSH><OMD_O03.ORDER_DIET><ORC><ORC.1>NW</ORC.1></ORC>"
                + "<OMD_O03.DIET><ODS><ODS.1>S</ODS.1></ODS></OMD_O03.DIET></OMD_O03.ORDER_DIET></OMD_O03>";

            // Act
            var message = (OMD_O03)new LegacyDefaultXMLParser().Parse(xml);

            // Assert
            Assert.That(message.GetORDER_DIET().DIET.GetODS().Type.Value, Is.EqualTo("S"));
        }

        [Test]
        public void Parse_CustomSegmentWithShortNameOfGroup_IsKeptBesideTheGroups()
        {
            // Arrange
            const string segment = "<GOA><GOA.1>custom</GOA.1></GOA>";
            var xml = WithGroupNames(PglPc6, "PGL_PC6.GOAL", "GOA", new[] { "right", "short" })
                .Replace("</PGL_PC6.GOAL>", "</PGL_PC6.GOAL>" + segment);
            var xmlParser = new DefaultXMLParser();

            // Act
            var message = (PGL_PC6)xmlParser.Parse(xml);
            var again = (PGL_PC6)xmlParser.Parse(xmlParser.Encode(message));

            // Assert
            foreach (var result in new[] { message, again })
            {
                Assert.Multiple(() =>
                {
                    Assert.That(result.GOALRepetitionsUsed, Is.EqualTo(2));
                    Assert.That(result.GetGOAL(0).GOL.GoalID.Identifier.Value, Is.EqualTo("A"));
                    Assert.That(result.GetGOAL(1).GOL.GoalID.Identifier.Value, Is.EqualTo("B"));
                    Assert.That(result.GetAll("GOA"), Has.Length.EqualTo(1));
                    Assert.That(new Terser(result).Get("/GOA-1"), Is.EqualTo("custom"));
                });
            }
        }

        [Test]
        public void Parse_GroupWithNameOfSegment_ReadsRightAndShortNames([Values] bool shortName)
        {
            // Arrange
            var message = new NHapi.Model.V26.Message.EHC_E02();
            message.MSH.FieldSeparator.Value = "|";
            message.MSH.EncodingCharacters.Value = "^~\\&";
            message.MSH.VersionID.VersionID.Value = "2.6";
            var section = message.GetPRODUCT_SERVICE_SECTION();
            Terser.Set(section.PSS, 2, 0, 1, 1, "section");
            var group = section.GetPSG();
            Terser.Set(group.PSG, 2, 0, 1, 1, "group");
            Terser.Set(group.GetPSL(0), 2, 0, 1, 1, "line");
            var xmlParser = new DefaultXMLParser();
            var xml = xmlParser.Encode(message);
            var result = new NHapi.Model.V26.Message.EHC_E02();

            // Act
            xmlParser.Parse(result, shortName ? xml.Replace("EHC_E02.PSG>", "PSG>") : xml);

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(xml, Does.Contain("<EHC_E02.PSG>"));
                Assert.That(new PipeParser().Encode(result), Is.EqualTo(new PipeParser().Encode(message)));
                Assert.That(AllNames(result), Is.EqualTo(AllNames(message)));
            });
        }

        [Test]
        public void Encode_TenSegmentsWithTheSameName_WritesTheThreeLetterName()
        {
            // Arrange
            var message = new PipeParser().Parse(PglPc6);
            for (var i = 0; i < 10; i++)
            {
                var name = ((IGroup)message).AddNonstandardSegment("ZZZ");
                Terser.Set((ISegment)message.GetStructure(name), 1, 0, 1, 1, "value");
            }

            // Act
            var document = Load(new DefaultXMLParser().Encode(message));

            // Assert
            Assert.That(message.Names, Does.Contain("ZZZ10"));
            Assert.That(document.GetElementsByTagName("ZZZ"), Has.Count.EqualTo(10));
        }

        [Test]
        public void Parse_ElementWithNumberedSegmentName_IsNotFilledFromTheSegment()
        {
            // Arrange
            var xml = new DefaultXMLParser().Encode(new PipeParser().Parse(PglPc6))
                .Replace("</PGL_PC6>", "<ZZZ><ZZZ.1>value</ZZZ.1></ZZZ><ZZZ10><ZZZ.1>other</ZZZ.1></ZZZ10></PGL_PC6>");

            // Act
            var message = new DefaultXMLParser().Parse(xml);

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(new Terser(message).Get("/ZZZ-1"), Is.EqualTo("value"));
                Assert.That(message.GetAll("ZZZ10"), Is.Empty);
            });
        }

        [TestCase("PGL_PC6", "GOAL", "PGL_PC6.GOAL")]
        [TestCase("RGV_O15", "GIVE", "RGV_O15.GIVE")]
        [TestCase("OMD_O03", "DIET", "OMD_O03.DIET")]
        [TestCase("MFN_M01", "MF", "MFN_M01.MF")]
        [TestCase("QVR_Q17", "QBP", "QVR_Q17.QBP")]
        [TestCase("ADT_A01", "INSURANCE", "ADT_A01.INSURANCE")]
        [TestCase("ADT_A17", "PID2", "PID")]
        [TestCase("ADT_A17", "PID", "PID")]
        public void MakeGroupElementName_Name_ReturnsElementName(string messageName, string name, string expected)
        {
            // Act
            var result = ParserForSubclasses.CallMakeGroupElementName(messageName, name);

            // Assert
            Assert.That(result, Is.EqualTo(expected));
        }

        [Test]
        public void UseLegacyXmlGroupNames_Default_IsFalse()
        {
            // Assert
            Assert.That(new ParserOptions().UseLegacyXmlGroupNames, Is.False);
        }

        [TestCase(PglPc6, "PGL_PC6.GOAL", "GOA", 2)]
        [TestCase(RgvO15, "RGV_O15.GIVE", "GIV", 2)]
        [TestCase(RrgO16, "RRG_O16.GIVE", "GIV", 1)]
        public void Encode_EveryOverload_UsesTheOption(string er7, string elementName, string shortName, int count)
        {
            // Arrange
            var parser = new DefaultXMLParser();
            var message = new PipeParser().Parse(er7);
            var on = new ParserOptions { UseLegacyXmlGroupNames = true };
            var off = new ParserOptions { UseLegacyXmlGroupNames = false };

            // Act
            var legacy = new[]
            {
                parser.EncodeDocument(message, on),
                Load(parser.Encode(message, on)),
                Load(parser.Encode(message, "XML", on)),
            };
            var standard = new[]
            {
                parser.EncodeDocument(message),
                parser.EncodeDocument(message, null),
                parser.EncodeDocument(message, off),
                Load(parser.Encode(message)),
                Load(parser.Encode(message, off)),
                Load(parser.Encode(message, "XML")),
                Load(parser.Encode(message, "XML", off)),
            };

            // Assert
            Assert.Multiple(() =>
            {
                foreach (var document in legacy)
                {
                    Assert.That(document.GetElementsByTagName(shortName), Has.Count.EqualTo(count));
                    Assert.That(document.GetElementsByTagName(elementName), Has.Count.Zero);
                }

                foreach (var document in standard)
                {
                    Assert.That(document.GetElementsByTagName(shortName), Has.Count.Zero);
                    Assert.That(document.GetElementsByTagName(elementName), Has.Count.EqualTo(count));
                }
            });
        }

        [Test]
        public void Parse_EitherOption_ReadsBothNames([Values] bool written, [Values] bool read)
        {
            // Arrange
            var parser = new DefaultXMLParser();
            var xml = parser.Encode(
                new PipeParser().Parse(RgvO15),
                new ParserOptions { UseLegacyXmlGroupNames = written });

            // Act
            var message = parser.Parse(xml, new ParserOptions { UseLegacyXmlGroupNames = read });

            // Assert
            Assert.That(new PipeParser().Encode(message), Is.EqualTo(RgvO15));
        }

        [Test]
        public void EncodeAndParse_EveryGroupInTheModel_HasTheRightNameAndIsReadBack(
            [ValueSource(nameof(Versions))] string version,
            [Values] bool useLegacyNames)
        {
            // Arrange
            var xmlParser = new DefaultXMLParser();
            var options = new ParserOptions { UseLegacyXmlGroupNames = useLegacyNames };
            var failures = new List<string>();

            foreach (var type in MessageTypes(version))
            {
                foreach (var path in GroupPaths(Create(type), new string[0]))
                {
                    var source = Create(type);
                    var target = Create(type);
                    var messageName = source.GetStructureName();
                    Navigate(source, path);

                    // Act
                    var document = xmlParser.EncodeDocument(source, options);
                    var names = new List<string>();
                    for (var node = Next(document.DocumentElement, path, 0); node != null; node = Next(node, path, names.Count))
                    {
                        names.Add(node.LocalName);
                    }

                    xmlParser.Parse(target, document.OuterXml);

                    // Assert
                    var description = $"{messageName}/{string.Join("/", path)}";
                    if (!names.SequenceEqual(path.Select(name => ElementName(messageName, name, useLegacyNames))))
                    {
                        failures.Add($"{description} is written as {string.Join("/", names)}");
                    }

                    if (!IsUsed(target, path))
                    {
                        failures.Add($"{description} isn't read back");
                    }
                }
            }

            Assert.That(failures, Is.Empty);
        }

        private static IEnumerable<Type> MessageTypes(string version)
        {
            return Assembly.Load($"NHapi.Model.V{version}").GetTypes()
                .Where(type => typeof(IMessage).IsAssignableFrom(type)
                    && !type.IsAbstract
                    && type.GetConstructor(Type.EmptyTypes) != null);
        }

        private static IMessage Create(Type type)
        {
            return (IMessage)Activator.CreateInstance(type);
        }

        private static IEnumerable<string[]> GroupPaths(IGroup group, string[] path)
        {
            foreach (var name in group.Names.Where(group.IsGroup))
            {
                var childPath = path.Concat(new[] { name }).ToArray();
                yield return childPath;

                foreach (var descendant in GroupPaths((IGroup)group.GetStructure(name), childPath))
                {
                    yield return descendant;
                }
            }
        }

        private static void Navigate(IGroup group, IEnumerable<string> path)
        {
            foreach (var name in path)
            {
                group = (IGroup)group.GetStructure(name);
            }
        }

        private static bool IsUsed(IGroup group, IEnumerable<string> path)
        {
            foreach (var name in path)
            {
                if (group.GetAll(name).Length != 1)
                {
                    return false;
                }

                group = (IGroup)group.GetStructure(name);
            }

            return true;
        }

        private static XmlNode Next(XmlNode node, string[] path, int depth)
        {
            // required segments are written as empty elements, so look for the group by either name
            return depth == path.Length
                ? null
                : node.ChildNodes.OfType<XmlElement>().LastOrDefault(
                    child => child.LocalName.Contains(".")
                        || child.LocalName == ElementName(string.Empty, path[depth], true));
        }

        private static string ElementName(string messageName, string groupName, bool useLegacyNames)
        {
            if (!useLegacyNames || groupName.Length > 4 || groupName == "DIET")
            {
                return $"{messageName}.{groupName}";
            }

            return groupName.Length == 4 ? groupName.Substring(0, 3) : groupName;
        }

        private static IEnumerable<string> AllNames(IGroup group)
        {
            foreach (var name in group.Names)
            {
                yield return name;

                if (group.IsGroup(name))
                {
                    foreach (var child in group.GetAll(name).Cast<IGroup>().SelectMany(AllNames))
                    {
                        yield return child;
                    }
                }
            }
        }

        private static XmlDocument Load(string xml)
        {
            var document = new XmlDocument();
            document.LoadXml(xml);
            return document;
        }

        /// <summary>
        /// Encodes the message, and gives each occurrence of the group the right or the short name in turn.
        /// </summary>
        private static string WithGroupNames(string er7, string elementName, string shortName, string[] names)
        {
            var document = Load(new DefaultXMLParser().Encode(new PipeParser().Parse(er7)));
            var groups = document.GetElementsByTagName("*").Cast<XmlElement>()
                .Where(element => element.Name == elementName || element.Name == shortName)
                .ToList();

            for (var i = 0; i < groups.Count; i++)
            {
                var name = names[i % names.Length] == "right" ? elementName : shortName;
                var renamed = document.CreateElement(name, NameSpace);
                while (groups[i].HasChildNodes)
                {
                    renamed.AppendChild(groups[i].FirstChild);
                }

                groups[i].ParentNode.ReplaceChild(renamed, groups[i]);
            }

            return document.OuterXml;
        }

        private class ParserForSubclasses : DefaultXMLParser
        {
            public static string CallMakeGroupElementName(string messageName, string name)
            {
                return MakeGroupElementName(messageName, name);
            }
        }
    }
}