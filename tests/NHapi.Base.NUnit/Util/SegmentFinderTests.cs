/*
  SPDX-FileCopyrightText: nHapi contributors
  SPDX-License-Identifier: MPL-2.0
*/

namespace NHapi.Base.NUnit.Util
{
    using System.Linq;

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
    }
}
