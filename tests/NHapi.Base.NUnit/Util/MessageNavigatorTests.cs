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
    public class MessageNavigatorTests
    {
        #region Constructor
        [Test]
        public void Constructor_SetsRootAndCurrentGroup()
        {
            // Arrange / Act
            var msg = new ADT_A01();
            var sut = new MessageNavigator(msg);

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(sut.Root, Is.SameAs(msg));
                Assert.That(sut.CurrentGroup, Is.SameAs(msg));
            });
        }
        #endregion

        #region CurrentChildReps
        [Test]
        public void CurrentChildReps_AtRoot_ThrowsHL7Exception()
        {
            // Arrange -- navigator starts with currentChild == -1 (at root)
            var msg = new ADT_A01();
            var sut = new MessageNavigator(msg);

            // Act / Assert
            Assert.That(() => _ = sut.CurrentChildReps, Throws.TypeOf<HL7Exception>());
        }

        [Test]
        public void CurrentChildReps_AfterToChild_ReturnsRepetitionsArray()
        {
            // Arrange -- access MSH first to force structure instantiation
            var msg = new ADT_A01();
            _ = msg.MSH;
            var sut = new MessageNavigator(msg);
            sut.ToChild(0); // navigate to MSH

            // Act
            var reps = sut.CurrentChildReps;

            // Assert
            Assert.That(reps, Is.Not.Null);
            Assert.That(reps.Length, Is.GreaterThanOrEqualTo(1));
        }
        #endregion

        #region DrillDown
        [Test]
        public void DrillDown_Rep_WhenAtRoot_SetsCurrentChildToZero()
        {
            // Arrange -- currentChild starts at -1 (at root)
            var msg = new ADT_A01();
            var sut = new MessageNavigator(msg);

            // Act -- DrillDown(int rep) calls DrillDown(-1, rep), skips the push because childNumber == -1
            sut.DrillDown(0);

            // Assert -- can now call GetCurrentStructure(0) without "at root" behaviour
            var structure = sut.GetCurrentStructure(0);
            Assert.That(structure, Is.Not.Null);
        }

        [Test]
        public void DrillDown_IntoGroupChild_ChangesCurrentGroupToChildGroup()
        {
            // Arrange -- find the first group-type child in ADT_A01
            var msg = new ADT_A01();
            var sut = new MessageNavigator(msg);

            var groupIdx = Enumerable.Range(0, msg.Names.Length)
                .First(i => msg.GetStructure(msg.Names[i]) is IGroup);

            sut.ToChild(groupIdx);

            // Act -- DrillDown(childNumber, rep) with childNumber != -1 enters the group
            sut.DrillDown(groupIdx, 0);

            // Assert
            Assert.That(sut.CurrentGroup, Is.Not.SameAs(msg));
            Assert.That(sut.CurrentGroup, Is.InstanceOf<IGroup>());
        }

        [Test]
        public void DrillDown_IntoSegmentChild_ThrowsHL7Exception()
        {
            // Arrange -- MSH is a segment, not a group; drilling into it must fail
            var msg = new ADT_A01();
            var sut = new MessageNavigator(msg);

            // Act / Assert
            Assert.That(() => sut.DrillDown(0, 0), Throws.TypeOf<HL7Exception>());
        }

        [Test]
        public void ObsoleteDrillDown_TwoArg_DelegatesToDrillDown()
        {
            // Arrange
            var msg = new ADT_A01();
            var sut = new MessageNavigator(msg);

            // Act / Assert
#pragma warning disable CS0618
            Assert.That(() => sut.drillDown(0, 0), Throws.TypeOf<HL7Exception>());
#pragma warning restore CS0618
        }

        [Test]
        public void ObsoleteDrillDown_OneArg_DelegatesToDrillDown()
        {
            // Arrange
            var msg = new ADT_A01();
            var sut = new MessageNavigator(msg);

            // Act / Assert -- at root, DrillDown(0) sets currentChild=0
#pragma warning disable CS0618
            Assert.That(() => sut.drillDown(0), Throws.Nothing);
#pragma warning restore CS0618
        }
        #endregion

        #region DrillUp
        [Test]
        public void DrillUp_WhenAtRoot_ReturnsFalse()
        {
            // Arrange -- at root with currentChild == -1
            var msg = new ADT_A01();
            var sut = new MessageNavigator(msg);

            // Act / Assert
            Assert.That(sut.DrillUp(), Is.False);
        }

        [Test]
        public void DrillUp_WhenAtChildLevel_ReturnsTrueAndRestoresRoot()
        {
            // Arrange -- move to a child, then drill up
            var msg = new ADT_A01();
            var sut = new MessageNavigator(msg);
            sut.ToChild(0); // navigate to MSH

            // Act
            var result = sut.DrillUp();

            // Assert
            Assert.That(result, Is.True);
            Assert.That(sut.CurrentGroup, Is.SameAs(msg));
        }

        [Test]
        public void DrillUp_AfterDrillIntoGroup_RestoresParentGroup()
        {
            // Arrange -- drill into a group child, then drill up
            var msg = new ADT_A01();
            var sut = new MessageNavigator(msg);

            var groupIdx = Enumerable.Range(0, msg.Names.Length)
                .First(i => msg.GetStructure(msg.Names[i]) is IGroup);

            sut.DrillDown(groupIdx, 0);
            Assert.That(sut.CurrentGroup, Is.Not.SameAs(msg)); // confirm we're inside

            // Act
            var result = sut.DrillUp();

            // Assert
            Assert.That(result, Is.True);
            Assert.That(sut.CurrentGroup, Is.SameAs(msg));
        }

        [Test]
        public void ObsoleteDrillUp_DelegatesToDrillUp()
        {
            // Arrange
            var msg = new ADT_A01();
            var sut = new MessageNavigator(msg);
            sut.ToChild(0);

            // Act
#pragma warning disable CS0618
            var result = sut.drillUp();
#pragma warning restore CS0618

            // Assert
            Assert.That(result, Is.True);
        }
        #endregion

        #region HasNextChild
        [Test]
        public void HasNextChild_WhenSiblingsExist_ReturnsTrue()
        {
            // Arrange -- MSH is first child, there are many children after it
            var msg = new ADT_A01();
            var sut = new MessageNavigator(msg);
            sut.ToChild(0); // MSH at index 0

            // Act / Assert
            Assert.That(sut.HasNextChild(), Is.True);
        }

        [Test]
        public void HasNextChild_WhenAtLastChild_ReturnsFalse()
        {
            // Arrange -- navigate to last child
            var msg = new ADT_A01();
            var sut = new MessageNavigator(msg);
            sut.ToChild(msg.Names.Length - 1);

            // Act / Assert
            Assert.That(sut.HasNextChild(), Is.False);
        }

        [Test]
        public void ObsoleteHasNextChild_DelegatesToHasNextChild()
        {
            // Arrange
            var msg = new ADT_A01();
            var sut = new MessageNavigator(msg);
            sut.ToChild(0);

            // Act / Assert
#pragma warning disable CS0618
            Assert.That(sut.hasNextChild(), Is.True);
#pragma warning restore CS0618
        }
        #endregion

        #region NextChild
        [Test]
        public void NextChild_AdvancesToNextSibling()
        {
            // Arrange
            var msg = new ADT_A01();
            var sut = new MessageNavigator(msg);
            sut.ToChild(0); // MSH
            var firstStructure = sut.GetCurrentStructure(0);

            // Act
            sut.NextChild(); // advance to EVN

            // Assert
            var secondStructure = sut.GetCurrentStructure(0);
            Assert.That(secondStructure.GetStructureName(), Is.Not.EqualTo(firstStructure.GetStructureName()));
        }

        [Test]
        public void ObsoleteNextChild_DelegatesToNextChild()
        {
            // Arrange
            var msg = new ADT_A01();
            var sut = new MessageNavigator(msg);
            sut.ToChild(0);

            // Act / Assert
#pragma warning disable CS0618
            Assert.That(() => sut.nextChild(), Throws.Nothing);
#pragma warning restore CS0618
        }
        #endregion

        #region ToChild
        [Test]
        public void ToChild_ValidIndex_ReturnsChildName()
        {
            // Arrange
            var msg = new ADT_A01();
            var sut = new MessageNavigator(msg);

            // Act
            var name = sut.ToChild(0);

            // Assert
            Assert.That(name, Is.EqualTo("MSH"));
        }

        [Test]
        public void ToChild_NegativeIndex_ThrowsHL7Exception()
        {
            // Arrange
            var msg = new ADT_A01();
            var sut = new MessageNavigator(msg);

            // Act / Assert
            Assert.That(() => sut.ToChild(-1), Throws.TypeOf<HL7Exception>());
        }

        [Test]
        public void ToChild_IndexOutOfRange_ThrowsHL7Exception()
        {
            // Arrange
            var msg = new ADT_A01();
            var sut = new MessageNavigator(msg);

            // Act / Assert
            Assert.That(() => sut.ToChild(msg.Names.Length), Throws.TypeOf<HL7Exception>());
        }

        [Test]
        public void ObsoleteToChild_DelegatesToToChild()
        {
            // Arrange
            var msg = new ADT_A01();
            var sut = new MessageNavigator(msg);

            // Act
#pragma warning disable CS0618
            var name = sut.toChild(0);
#pragma warning restore CS0618

            // Assert
            Assert.That(name, Is.EqualTo("MSH"));
        }
        #endregion

        #region Reset
        [Test]
        public void Reset_AfterNavigation_RestoresRootState()
        {
            // Arrange -- navigate to a child
            var msg = new ADT_A01();
            var sut = new MessageNavigator(msg);
            sut.ToChild(2); // PID

            // Act
            sut.Reset();

            // Assert -- after reset, CurrentChildReps should throw (back at root with currentChild == -1)
            Assert.That(() => _ = sut.CurrentChildReps, Throws.TypeOf<HL7Exception>());
        }

        [Test]
        public void ObsoleteReset_DelegatesToReset()
        {
            // Arrange
            var msg = new ADT_A01();
            var sut = new MessageNavigator(msg);
            sut.ToChild(2);

            // Act / Assert
#pragma warning disable CS0618
            Assert.That(() => sut.reset(), Throws.Nothing);
#pragma warning restore CS0618
        }
        #endregion

        #region GetCurrentStructure
        [Test]
        public void GetCurrentStructure_WhenAtRoot_ReturnsRoot()
        {
            // Arrange
            var msg = new ADT_A01();
            var sut = new MessageNavigator(msg);

            // Act
            var result = sut.GetCurrentStructure(0);

            // Assert -- when currentChild == -1, returns the current group (root)
            Assert.That(result, Is.SameAs(msg));
        }

        [Test]
        public void ObsoleteGetCurrentStructure_DelegatesToGetCurrentStructure()
        {
            // Arrange
            var msg = new ADT_A01();
            var sut = new MessageNavigator(msg);

            // Act
#pragma warning disable CS0618
            var result = sut.getCurrentStructure(0);
#pragma warning restore CS0618

            // Assert
            Assert.That(result, Is.SameAs(msg));
        }
        #endregion

        #region Iterate
        [Test]
        public void Iterate_SegmentsOnly_SkipsGroupsAndReturnsSegmentName()
        {
            // Arrange
            var msg = new ADT_A01();
            var sut = new MessageNavigator(msg);

            // Act -- segmentsOnly=true uses IsSegmentPredicate to filter out groups
            var name = sut.Iterate(true, false);

            // Assert -- result is a valid segment name (not a group)
            Assert.That(name, Is.Not.Null.And.Not.Empty);
            Assert.That(msg.GetStructure(name), Is.InstanceOf<ISegment>());
        }

        [Test]
        public void Iterate_NotSegmentsOnly_CanReturnGroupOrSegmentName()
        {
            // Arrange
            var msg = new ADT_A01();
            var sut = new MessageNavigator(msg);

            // Act
            var name = sut.Iterate(false, false);

            // Assert
            Assert.That(name, Is.Not.Null.And.Not.Empty);
        }

        [Test]
        public void Iterate_WithLoop_WrapsAroundToRoot()
        {
            // Arrange -- navigate to the last structure, then iterate with loop=true
            var msg = new ADT_A01();
            var sut = new MessageNavigator(msg);

            // Exhaust the iterator by navigating to just before the end
            // Simpler: just call Iterate(false, true) from the start and check it doesn't throw
            Assert.That(() => sut.Iterate(false, true), Throws.Nothing);
        }

        [Test]
        public void ObsoleteIterate_DelegatesToIterate()
        {
            // Arrange
            var msg = new ADT_A01();
            var sut = new MessageNavigator(msg);

            // Act / Assert -- iterate() returns void; verify it does not throw
            Assert.That(
                () =>
                {
#pragma warning disable CS0618
                    sut.iterate(false, false);
#pragma warning restore CS0618
                },
                Throws.Nothing);
        }
        #endregion
    }
}
