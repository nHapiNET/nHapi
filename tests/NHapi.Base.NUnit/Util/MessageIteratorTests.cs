/*
  SPDX-FileCopyrightText: nHapi contributors
  SPDX-License-Identifier: MPL-2.0
*/

namespace NHapi.Base.NUnit.Util
{
    using System;

    using global::NUnit.Framework;

    using NHapi.Base.Model;
    using NHapi.Base.Util;
    using NHapi.Model.V24.Message;

    [TestFixture]
    public class MessageIteratorTests
    {
        #region Index
        [Test]
        public void Index_Constructor_SetsNameAndRep()
        {
            // Arrange / Act
            var idx = new MessageIterator.Index("PID", 2);

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(idx.Name, Is.EqualTo("PID"));
                Assert.That(idx.Rep, Is.EqualTo(2));
            });
        }

        [Test]
        public void Index_Equals_SameNameAndRep_ReturnsTrue()
        {
            // Arrange
            var a = new MessageIterator.Index("PID", 0);
            var b = new MessageIterator.Index("PID", 0);

            // Act / Assert
            Assert.That(a.Equals(b), Is.True);
        }

        [Test]
        public void Index_Equals_DifferentRep_ReturnsFalse()
        {
            // Arrange
            var a = new MessageIterator.Index("PID", 0);
            var b = new MessageIterator.Index("PID", 1);

            // Act / Assert
            Assert.That(a.Equals(b), Is.False);
        }

        [Test]
        public void Index_Equals_DifferentName_ReturnsFalse()
        {
            // Arrange
            var a = new MessageIterator.Index("PID", 0);
            var b = new MessageIterator.Index("MSH", 0);

            // Act / Assert
            Assert.That(a.Equals(b), Is.False);
        }

        [Test]
        public void Index_Equals_Null_ReturnsFalse()
        {
            // Arrange
            var a = new MessageIterator.Index("PID", 0);

            // Act / Assert
            Assert.That(a.Equals(null), Is.False);
        }

        [Test]
        public void Index_GetHashCode_EqualIndexes_ReturnsSameHash()
        {
            // Arrange
            var a = new MessageIterator.Index("PID", 0);
            var b = new MessageIterator.Index("PID", 0);

            // Act / Assert
            Assert.That(a.GetHashCode(), Is.EqualTo(b.GetHashCode()));
        }

        [Test]
        public void Index_ToString_ReturnsNameColonRep()
        {
            // Arrange
            var idx = new MessageIterator.Index("PID", 2);

            // Act / Assert
            Assert.That(idx.ToString(), Is.EqualTo("PID:2"));
        }
        #endregion

        #region Position
        [Test]
        public void Position_NameRepConstructor_SetsParentAndIndex()
        {
            // Arrange
            var msg = new ADT_A01();

            // Act
            var pos = new MessageIterator.Position(msg, "MSH", 0);

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(pos.Parent, Is.SameAs(msg));
                Assert.That(pos.Index.Name, Is.EqualTo("MSH"));
                Assert.That(pos.Index.Rep, Is.EqualTo(0));
            });
        }

        [Test]
        public void Position_IndexConstructor_SetsParentAndIndex()
        {
            // Arrange
            var msg = new ADT_A01();
            var idx = new MessageIterator.Index("PID", 0);

            // Act
            var pos = new MessageIterator.Position(msg, idx);

            // Assert
            Assert.That(pos.Index, Is.SameAs(idx));
        }

        [Test]
        public void Position_Equals_SameParentAndIndex_ReturnsTrue()
        {
            // Arrange
            var msg = new ADT_A01();
            var a = new MessageIterator.Position(msg, "MSH", 0);
            var b = new MessageIterator.Position(msg, "MSH", 0);

            // Act / Assert
            Assert.That(a.Equals(b), Is.True);
        }

        [Test]
        public void Position_Equals_DifferentIndex_ReturnsFalse()
        {
            // Arrange
            var msg = new ADT_A01();
            var a = new MessageIterator.Position(msg, "MSH", 0);
            var b = new MessageIterator.Position(msg, "PID", 0);

            // Act / Assert
            Assert.That(a.Equals(b), Is.False);
        }

        [Test]
        public void Position_Equals_Null_ReturnsFalse()
        {
            // Arrange
            var msg = new ADT_A01();
            var a = new MessageIterator.Position(msg, "MSH", 0);

            // Act / Assert
            Assert.That(a.Equals(null), Is.False);
        }

        [Test]
        public void Position_GetHashCode_EqualPositions_ReturnsSameHash()
        {
            // Arrange
            var msg = new ADT_A01();
            var a = new MessageIterator.Position(msg, "MSH", 0);
            var b = new MessageIterator.Position(msg, "MSH", 0);

            // Act / Assert
            Assert.That(a.GetHashCode(), Is.EqualTo(b.GetHashCode()));
        }

        [Test]
        public void Position_ToString_ContainsParentNameAndIndex()
        {
            // Arrange
            var msg = new ADT_A01();
            var pos = new MessageIterator.Position(msg, "MSH", 0);

            // Act / Assert
            Assert.That(pos.ToString(), Does.Contain("MSH(0)"));
        }
        #endregion

        #region Contains
        [Test]
        public void Contains_Segment_MatchingName_ReturnsTrue()
        {
            // Arrange
            var msg = new ADT_A01();
            var msh = msg.GetStructure("MSH");

            // Act / Assert
            Assert.That(MessageIterator.Contains(msh, "MSH", false, false), Is.True);
        }

        [Test]
        public void Contains_Segment_NonMatchingName_ReturnsFalse()
        {
            // Arrange
            var msg = new ADT_A01();
            var msh = msg.GetStructure("MSH");

            // Act / Assert
            Assert.That(MessageIterator.Contains(msh, "PID", false, false), Is.False);
        }

        [Test]
        public void Contains_Group_ContainsNamedSegment_ReturnsTrue()
        {
            // Arrange -- ADT_A01 as group contains MSH
            var msg = new ADT_A01();

            // Act / Assert
            Assert.That(MessageIterator.Contains(msg, "MSH", false, false), Is.True);
        }

        [Test]
        public void Contains_Group_SegmentAbsent_ReturnsFalse()
        {
            // Arrange
            var msg = new ADT_A01();

            // Act / Assert
            Assert.That(MessageIterator.Contains(msg, "NONEXISTENT", false, false), Is.False);
        }

        [Test]
        public void Contains_Group_FirstDescendantsOnly_StopsAtFirstChild()
        {
            // Arrange -- with firstDescendentsOnly=true, only the first child (MSH) is checked
            var msg = new ADT_A01();

            // PID is not the first child, so it won't be found when firstDescendentsOnly=true
            Assert.That(MessageIterator.Contains(msg, "PID", true, false), Is.False);
        }

        [Test]
        public void ObsoleteContains_DelegatesToContains()
        {
            // Arrange
            var msg = new ADT_A01();
            var msh = msg.GetStructure("MSH");

            // Act / Assert
#pragma warning disable CS0618
            Assert.That(MessageIterator.contains(msh, "MSH", false, false), Is.True);
#pragma warning restore CS0618
        }
        #endregion

        #region GetIndex
        [Test]
        public void GetIndex_ExistingChild_ReturnsIndex()
        {
            // Arrange
            var msg = new ADT_A01();
            var msh = msg.GetStructure("MSH");

            // Act
            var index = MessageIterator.GetIndex(msg, msh);

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(index, Is.Not.Null);
                Assert.That(index.Name, Is.EqualTo("MSH"));
                Assert.That(index.Rep, Is.EqualTo(0));
            });
        }

        [Test]
        public void GetIndex_ChildNotInParent_ReturnsNull()
        {
            // Arrange -- msh from msg2 is not a child of msg1
            var msg1 = new ADT_A01();
            var msg2 = new ADT_A01();
            var msh = msg2.GetStructure("MSH");

            // Act
            var index = MessageIterator.GetIndex(msg1, msh);

            // Assert
            Assert.That(index, Is.Null);
        }

        [Test]
        public void ObsoleteGetIndex_DelegatesToGetIndex()
        {
            // Arrange
            var msg = new ADT_A01();
            var msh = msg.GetStructure("MSH");

            // Act
#pragma warning disable CS0618
            var index = MessageIterator.getIndex(msg, msh);
#pragma warning restore CS0618

            // Assert
            Assert.That(index, Is.Not.Null);
            Assert.That(index.Name, Is.EqualTo("MSH"));
        }
        #endregion

        #region IsLast
        [Test]
        public void IsLast_LastChild_ReturnsTrue()
        {
            // Arrange -- PDA is the last child of ADT_A01
            var msg = new ADT_A01();
            var names = msg.Names;
            var lastName = names[names.Length - 1];
            var pos = new MessageIterator.Position(msg, lastName, 0);

            // Act / Assert
            Assert.That(MessageIterator.IsLast(pos), Is.True);
        }

        [Test]
        public void IsLast_FirstChild_ReturnsFalse()
        {
            // Arrange -- MSH is the first child, not the last
            var msg = new ADT_A01();
            var pos = new MessageIterator.Position(msg, "MSH", 0);

            // Act / Assert
            Assert.That(MessageIterator.IsLast(pos), Is.False);
        }

        [Test]
        public void ObsoleteIsLast_DelegatesToIsLast()
        {
            // Arrange
            var msg = new ADT_A01();
            var pos = new MessageIterator.Position(msg, "MSH", 0);

            // Act / Assert
#pragma warning disable CS0618
            Assert.That(MessageIterator.isLast(pos), Is.False);
#pragma warning restore CS0618
        }
        #endregion

        #region MatchExistsAfterPosition
        [Test]
        public void MatchExistsAfterPosition_MatchAfterPosition_ReturnsTrue()
        {
            // Arrange -- MSH is first in ADT_A01; EVN comes after it
            var msg = new ADT_A01();
            var pos = new MessageIterator.Position(msg, "MSH", 0);

            // Act / Assert
            Assert.That(MessageIterator.MatchExistsAfterPosition(pos, "EVN", false, false), Is.True);
        }

        [Test]
        public void MatchExistsAfterPosition_MatchBeforePosition_ReturnsFalse()
        {
            // Arrange -- EVN comes after MSH; looking for MSH after EVN should be false
            var msg = new ADT_A01();
            var pos = new MessageIterator.Position(msg, "EVN", 0);

            // Act / Assert
            Assert.That(MessageIterator.MatchExistsAfterPosition(pos, "MSH", false, false), Is.False);
        }

        [Test]
        public void MatchExistsAfterPosition_NameAbsentInMessage_ReturnsFalse()
        {
            // Arrange
            var msg = new ADT_A01();
            var pos = new MessageIterator.Position(msg, "MSH", 0);

            // Act / Assert
            Assert.That(MessageIterator.MatchExistsAfterPosition(pos, "NONEXISTENT", false, false), Is.False);
        }

        [Test]
        public void ObsoleteMatchExistsAfterPosition_DelegatesToMatchExistsAfterPosition()
        {
            // Arrange
            var msg = new ADT_A01();
            var pos = new MessageIterator.Position(msg, "MSH", 0);

            // Act / Assert
#pragma warning disable CS0618
            Assert.That(MessageIterator.matchExistsAfterPosition(pos, "EVN", false, false), Is.True);
#pragma warning restore CS0618
        }
        #endregion

        #region MessageIterator instance
        [Test]
        public void Direction_SetAndGet_ReturnsNewValue()
        {
            // Arrange
            var msg = new ADT_A01();
            var sut = new MessageIterator(msg.GetStructure("MSH"), "MSH", false);

            // Act
            sut.Direction = "PID";

            // Assert
            Assert.That(sut.Direction, Is.EqualTo("PID"));
        }

        [Test]
        public void MoveNext_AtGroupStart_ReturnsTrue()
        {
            // Arrange -- starting at the message root (a group), first child exists
            var msg = new ADT_A01();
            var sut = new MessageIterator(msg, "MSH", false);

            // Act / Assert
            Assert.That(sut.MoveNext(), Is.True);
        }

        [Test]
        public void Reset_DoesNotThrow()
        {
            // Arrange
            var msg = new ADT_A01();
            var sut = new MessageIterator(msg, "MSH", false);

            // Act / Assert
            Assert.That(() => sut.Reset(), Throws.Nothing);
        }

        [Test]
        public void Remove_ThrowsNotSupportedException()
        {
            // Arrange
            var msg = new ADT_A01();
            var sut = new MessageIterator(msg, "MSH", false);

            // Act / Assert
            Assert.That(() => sut.Remove(), Throws.TypeOf<NotSupportedException>());
        }

        [Test]
        public void ObsoleteRemove_ThrowsNotSupportedException()
        {
            // Arrange
            var msg = new ADT_A01();
            var sut = new MessageIterator(msg, "MSH", false);

            // Act / Assert
#pragma warning disable CS0618
            Assert.That(() => sut.remove(), Throws.TypeOf<NotSupportedException>());
#pragma warning restore CS0618
        }
        #endregion
    }
}
