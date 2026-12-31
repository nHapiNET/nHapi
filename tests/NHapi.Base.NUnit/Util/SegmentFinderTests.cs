/*
  SPDX-FileCopyrightText: nHapi contributors
  SPDX-License-Identifier: MPL-2.0
*/

namespace NHapi.Base.NUnit.Util
{
    using System;
    using System.Linq;
    using System.Text.RegularExpressions;

    using global::NUnit.Framework;

    using NHapi.Base.Model;
    using NHapi.Base.Util;
    using NHapi.Model.V24.Message;

    [TestFixture]
    public class SegmentFinderTests
    {
        #region FindSegment
        [Test]
        public void FindSegment_ExactName_ReturnsMatchingSegment()
        {
            // Arrange
            var msg = new ADT_A01();
            var sut = new SegmentFinder(msg);

            // Act
            var result = sut.FindSegment("MSH", 0);

            // Assert
            Assert.That(result.GetStructureName(), Is.EqualTo("MSH"));
        }

        [Test]
        public void FindSegment_TrailingWildcard_ReturnsMatchingSegment()
        {
            // Arrange -- "M*" matches MSH
            var msg = new ADT_A01();
            var sut = new SegmentFinder(msg);

            // Act
            var result = sut.FindSegment("M*", 0);

            // Assert
            Assert.That(result.GetStructureName(), Does.StartWith("M"));
        }

        [Test]
        public void FindSegment_LeadingWildcard_ReturnsMatchingSegment()
        {
            // Arrange -- "*SH" matches MSH
            var msg = new ADT_A01();
            var sut = new SegmentFinder(msg);

            // Act
            var result = sut.FindSegment("*SH", 0);

            // Assert
            Assert.That(result.GetStructureName(), Does.EndWith("SH"));
        }

        [Test]
        public void FindSegment_SingleCharWildcard_ReturnsThreeCharSegment()
        {
            // Arrange -- "???" matches any 3-character segment name
            var msg = new ADT_A01();
            var sut = new SegmentFinder(msg);

            // Act
            var result = sut.FindSegment("???", 0);

            // Assert
            Assert.That(result.GetStructureName().Length, Is.EqualTo(3));
        }

        [Test]
        public void FindSegment_CalledTwice_FindsNextMatchAfterFirst()
        {
            // Arrange -- two segments with names starting with a letter both match "*"
            var msg = new ADT_A01();
            var sut = new SegmentFinder(msg);

            // Act
            var first = sut.FindSegment("MSH", 0);
            var second = sut.FindSegment("EVN", 0);

            // Assert -- each call returns a different segment
            Assert.That(second.GetStructureName(), Is.Not.EqualTo(first.GetStructureName()));
        }

        [Test]
        public void ObsoleteFindSegment_DelegatesToFindSegment()
        {
            // Arrange
            var msg = new ADT_A01();
            var sut = new SegmentFinder(msg);

            // Act
#pragma warning disable CS0618
            var result = sut.findSegment("MSH", 0);
#pragma warning restore CS0618

            // Assert
            Assert.That(result.GetStructureName(), Is.EqualTo("MSH"));
        }
        #endregion

        #region FindGroup
        [Test]
        public void FindGroup_WildcardPattern_ReturnsFirstGroup()
        {
            // Arrange -- "*" matches any name; depth-first will eventually reach a group
            var msg = new ADT_A01();
            var sut = new SegmentFinder(msg);

            // Act
            var result = sut.FindGroup("*", 0);

            // Assert
            Assert.That(result, Is.InstanceOf<IGroup>());
        }

        [Test]
        public void ObsoleteFindGroup_DelegatesToFindGroup()
        {
            // Arrange
            var msg = new ADT_A01();
            var sut = new SegmentFinder(msg);

            // Act
#pragma warning disable CS0618
            var result = sut.findGroup("*", 0);
#pragma warning restore CS0618

            // Assert
            Assert.That(result, Is.InstanceOf<IGroup>());
        }
        #endregion

        #region GetSegment
        [Test]
        public void GetSegment_ExactName_ReturnsSegment()
        {
            // Arrange
            var msg = new ADT_A01();
            var sut = new SegmentFinder(msg);

            // Act
            var result = sut.GetSegment("MSH", 0);

            // Assert
            Assert.That(result, Is.InstanceOf<ISegment>());
            Assert.That(result.GetStructureName(), Is.EqualTo("MSH"));
        }

        [Test]
        public void GetSegment_WildcardMatchingSegment_ReturnsSegment()
        {
            // Arrange -- "M*" matches MSH which is a direct child of ADT_A01
            var msg = new ADT_A01();
            var sut = new SegmentFinder(msg);

            // Act
            var result = sut.GetSegment("M*", 0);

            // Assert
            Assert.That(result, Is.InstanceOf<ISegment>());
        }

        [Test]
        public void GetSegment_NameMatchesGroup_ThrowsHL7Exception()
        {
            // Arrange -- ADT_A01_PROCEDURE is a group child of ADT_A01, not a segment
            var msg = new ADT_A01();
            var groupName = msg.Names.First(n => msg.GetStructure(n) is IGroup);
            var sut = new SegmentFinder(msg);

            // Act / Assert
            Assert.That(() => sut.GetSegment(groupName, 0), Throws.TypeOf<HL7Exception>());
        }

        [Test]
        public void GetSegment_PatternNotFound_ThrowsHL7Exception()
        {
            // Arrange
            var msg = new ADT_A01();
            var sut = new SegmentFinder(msg);

            // Act / Assert
            Assert.That(() => sut.GetSegment("NONEXISTENT", 0), Throws.TypeOf<HL7Exception>());
        }

        [TestCase("P*", "PID")]
        [TestCase("P**", "PID")]
        [TestCase("*ID", "PID")]
        [TestCase("P?1", "PD1")]
        [TestCase("?V?", "EVN")]
        [TestCase("*1", "PD1")]
        [TestCase("*V*2", "PV2")]
        [TestCase("ROL", "ROL")]
        [TestCase("ROL?", "ROL2")]
        [TestCase("*", "MSH")]
        [TestCase("*?*", "MSH")]
        [TestCase("???*", "MSH")]
        [TestCase("*???", "MSH")]
        public void GetSegment_Wildcards_ReturnsFirstMatchingSegment(string pattern, string expectedName)
        {
            // Arrange
            var msg = new ADT_A01();
            var sut = new SegmentFinder(msg);

            // Act
            var result = sut.GetSegment(pattern, 0);

            // Assert
            Assert.That(result, Is.SameAs(msg.GetStructure(expectedName)));
        }

        [TestCase("OB[RX]")]
        [TestCase(@"PV\d")]
        [TestCase("P.D")]
        [TestCase("^PID$")]
        [TestCase("NK1|PV2")]
        [TestCase("(PV)+?")]
        [TestCase("[")]
        [TestCase("PID ")]
        [TestCase("P-D")]
        [TestCase("Z-*")]
        [TestCase("Z-?")]
        public void InvalidPattern_ThrowsHL7ExceptionThatSaysSo(string pattern)
        {
            // Arrange
            var msg = new ADT_A01();
            msg.AddNonstandardSegment("Z-1");
            var expectedMessage = $@"The pattern {pattern} is not valid.  Only [\w\*\?]* allowed.";

            // Act & Assert
            Assert.Multiple(() =>
            {
                AssertRejects(() => new SegmentFinder(msg).GetSegment(pattern, 0));
                AssertRejects(() => new SegmentFinder(msg).GetGroup(pattern, 0));
                AssertRejects(() => new SegmentFinder(msg).FindSegment(pattern, 0));
                AssertRejects(() => new SegmentFinder(msg).FindGroup(pattern, 0));
            });

            void AssertRejects(Action search)
            {
                Assert.That(() => search(), Throws.TypeOf<HL7Exception>().With.Message.EqualTo(expectedMessage));
            }
        }

        [TestCase("Z-1")]
        [TestCase("Z.1")]
        [TestCase("Z[1")]
        public void ExactNameWithOtherCharacters_ReturnsThatSegment(string name)
        {
            // Arrange
            var msg = new ADT_A01();
            msg.AddNonstandardSegment(name);
            var expected = msg.GetStructure(name);

            // Act & Assert
            Assert.Multiple(() =>
            {
                Assert.That(new SegmentFinder(msg).GetSegment(name, 0), Is.SameAs(expected));
                Assert.That(new SegmentFinder(msg).FindSegment(name, 0), Is.SameAs(expected));
            });
        }

        [Test]
        public void FindSegment_ValidPatternMatchesNoName_ThrowsHL7Exception()
        {
            // Arrange
            var sut = new SegmentFinder(new ADT_A01());

            // Act & Assert
            Assert.That(() => sut.FindSegment("Q?Q", 0), Throws.TypeOf<HL7Exception>());
        }

        [TestCase("")]
        [TestCase("?")]
        [TestCase("P?")]
        [TestCase("pid")]
        [TestCase("p*")]
        [TestCase("ID")]
        [TestCase("PIDX")]
        [TestCase("PID?")]
        public void GetSegment_PatternMatchesNoName_ThrowsHL7Exception(string pattern)
        {
            // Arrange
            var msg = new ADT_A01();
            var sut = new SegmentFinder(msg);

            // Act & Assert
            Assert.That(() => sut.GetSegment(pattern, 0), Throws.TypeOf<HL7Exception>());
        }

        [Test]
        public void GetSegment_EveryShortPattern_MatchesTheSameNamesAsARegularExpression()
        {
            // Arrange -- every pattern of one to four of these characters
            var alphabet = new[] { "P", "I", "D", "V", "1", "_", "*", "?" };
            var upToTwo = alphabet.Concat(alphabet.SelectMany(a => alphabet, (a, b) => a + b)).ToArray();
            var twoOnly = upToTwo.Where(p => p.Length == 2).ToArray();
            var patterns = upToTwo.Concat(twoOnly.SelectMany(a => upToTwo, (a, b) => a + b)).ToArray();
            var msg = new ADT_A01();
            msg.AddNonstandardSegment("ZZ_");

            // Act & Assert
            Assert.Multiple(() =>
            {
                Assert.That(patterns.Distinct().Count(), Is.EqualTo(8 + 64 + 512 + 4096));

                foreach (var pattern in patterns)
                {
                    AssertMatchesLikeARegularExpression(msg, pattern);
                }
            });
        }

        [TestCase("PID")]
        [TestCase("P*")]
        public void GetSegment_NullName_ThrowsArgumentNullException(string pattern)
        {
            // Arrange
            var msg = new MessageWithNames("MSH", null, "PID");
            var sut = new SegmentFinder(msg);

            // Act & Assert
            Assert.That(() => sut.GetSegment(pattern, 0), Throws.ArgumentNullException);
        }

        [Test]
        public void ObsoleteGetSegment_DelegatesToGetSegment()
        {
            // Arrange
            var msg = new ADT_A01();
            var sut = new SegmentFinder(msg);

            // Act
#pragma warning disable CS0618
            var result = sut.getSegment("MSH", 0);
#pragma warning restore CS0618

            // Assert
            Assert.That(result, Is.InstanceOf<ISegment>());
        }
        #endregion

        #region GetGroup
        [Test]
        public void GetGroup_GroupName_ReturnsGroup()
        {
            // Arrange -- find the first group child by inspecting message structure
            var msg = new ADT_A01();
            var groupName = msg.Names.First(n => msg.GetStructure(n) is IGroup);
            var sut = new SegmentFinder(msg);

            // Act
            var result = sut.GetGroup(groupName, 0);

            // Assert
            Assert.That(result, Is.InstanceOf<IGroup>());
        }

        [Test]
        public void GetGroup_NameMatchesSegment_ThrowsHL7Exception()
        {
            // Arrange -- MSH is a segment, not a group
            var msg = new ADT_A01();
            var sut = new SegmentFinder(msg);

            // Act / Assert
            Assert.That(() => sut.GetGroup("MSH", 0), Throws.TypeOf<HL7Exception>());
        }

        [Test]
        public void GetGroup_PatternNotFound_ThrowsHL7Exception()
        {
            // Arrange
            var msg = new ADT_A01();
            var sut = new SegmentFinder(msg);

            // Act / Assert
            Assert.That(() => sut.GetGroup("NONEXISTENT", 0), Throws.TypeOf<HL7Exception>());
        }

        [Test]
        public void ObsoleteGetGroup_DelegatesToGetGroup()
        {
            // Arrange
            var msg = new ADT_A01();
            var groupName = msg.Names.First(n => msg.GetStructure(n) is IGroup);
            var sut = new SegmentFinder(msg);

            // Act
#pragma warning disable CS0618
            var result = sut.getGroup(groupName, 0);
#pragma warning restore CS0618

            // Assert
            Assert.That(result, Is.InstanceOf<IGroup>());
        }
        #endregion

#pragma warning disable SA1201
        /// <summary>
        /// Checks that <paramref name="pattern"/> finds the first child whose name matches it as a regular
        /// expression, with <c>*</c> for any number of characters and <c>?</c> for one.
        /// </summary>
        private static void AssertMatchesLikeARegularExpression(IMessage msg, string pattern)
        {
            var regex = new Regex($"^{pattern.Replace("*", ".*").Replace("?", ".")}$");
            var expectedName = msg.Names.FirstOrDefault(n => n == pattern || regex.IsMatch(n));
            var sut = new SegmentFinder(msg);

            if (expectedName == null)
            {
                Assert.That(() => sut.GetSegment(pattern, 0), Throws.TypeOf<HL7Exception>(), pattern);
                return;
            }

            var expected = msg.GetStructure(expectedName);
            var actual = expected is ISegment
                ? (IStructure)sut.GetSegment(pattern, 0)
                : sut.GetGroup(pattern, 0);
            Assert.That(actual, Is.SameAs(expected), pattern);
        }

        private class MessageWithNames : ADT_A01
        {
            private readonly string[] names;

            public MessageWithNames(params string[] names)
            {
                this.names = names;
            }

            public override string[] Names => names ?? base.Names;
        }
#pragma warning restore SA1201
    }
}
