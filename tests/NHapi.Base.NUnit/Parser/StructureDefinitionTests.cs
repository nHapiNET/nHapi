namespace NHapi.Base.NUnit.Parser
{
    using global::NUnit.Framework;

    using NHapi.Base.Parser;

    [TestFixture]
    public class StructureDefinitionTests
    {
        // Matches Java HAPI StructureDefinition.getAllPossibleFirstChildren: after a run of choice
        // elements, the first non-choice sibling is also added before the loop stops.
        #region GetAllPossibleFirstChildren
        [Test]
        public void GetAllPossibleFirstChildren_RequiredFirstChild_StopsAtRequiredChild()
        {
            // Arrange
            var group = CreateGroup(
                "ORDER_DETAIL",
                CreateSegment("OBR", required: true),
                CreateSegment("RXO", required: true),
                CreateSegment("NTE", repeating: true));

            // Act
            var result = group.GetAllPossibleFirstChildren();

            // Assert
            Assert.That(result, Is.EquivalentTo(new[] { "ORDER_DETAIL", "OBR" }));
        }

        [Test]
        public void GetAllPossibleFirstChildren_OptionalChildren_IncludesAllUntilRequiredChild()
        {
            // Arrange
            var group = CreateGroup(
                "GROUP",
                CreateSegment("NTE", repeating: true),
                CreateSegment("DG1"),
                CreateSegment("OBR", required: true),
                CreateSegment("OBX"));

            // Act
            var result = group.GetAllPossibleFirstChildren();

            // Assert
            Assert.That(result, Is.EquivalentTo(new[] { "GROUP", "NTE", "DG1", "OBR" }));
        }

        [Test]
        public void GetAllPossibleFirstChildren_RequiredChoiceChildren_IncludesEveryChoiceAndNextSibling()
        {
            // Arrange
            var group = CreateGroup(
                "ORDER_DETAIL",
                CreateSegment("OBR", required: true, choice: true),
                CreateSegment("RQD", required: true, choice: true),
                CreateSegment("RQ1", required: true, choice: true),
                CreateSegment("RXO", required: true, choice: true),
                CreateSegment("ODS", required: true, choice: true),
                CreateSegment("ODT", required: true, choice: true),
                CreateSegment("NTE", repeating: true),
                CreateSegment("DG1", repeating: true));

            // Act
            var result = group.GetAllPossibleFirstChildren();

            // Assert
            Assert.That(
                result,
                Is.EquivalentTo(new[] { "ORDER_DETAIL", "OBR", "RQD", "RQ1", "RXO", "ODS", "ODT", "NTE" }));
        }

        [Test]
        public void GetAllPossibleFirstChildren_OptionalChildBeforeChoice_IncludesOptionalChildEveryChoiceAndNextSibling()
        {
            // Arrange
            var group = CreateGroup(
                "GROUP",
                CreateSegment("NTE", repeating: true),
                CreateSegment("OBR", required: true, choice: true),
                CreateSegment("RXO", required: true, choice: true),
                CreateSegment("DG1"));

            // Act
            var result = group.GetAllPossibleFirstChildren();

            // Assert
            Assert.That(result, Is.EquivalentTo(new[] { "GROUP", "NTE", "OBR", "RXO", "DG1" }));
        }

        [Test]
        public void GetAllPossibleFirstChildren_ChoiceGroup_IncludesFirstChildrenOfChoiceGroupAndNextSibling()
        {
            // Arrange
            var nestedGroup = CreateGroup(
                "NESTED",
                CreateSegment("RXE", required: true),
                CreateSegment("RXR"));
            nestedGroup.IsRequired = true;
            nestedGroup.IsChoiceElement = true;

            var group = CreateGroup(
                "GROUP",
                CreateSegment("OBR", required: true, choice: true),
                nestedGroup,
                CreateSegment("NTE"));

            // Act
            var result = group.GetAllPossibleFirstChildren();

            // Assert
            Assert.That(result, Is.EquivalentTo(new[] { "GROUP", "OBR", "NESTED", "RXE", "NTE" }));
        }

        [Test]
        public void GetAllPossibleFirstChildren_Segment_ReturnsSegmentName()
        {
            // Arrange
            var segment = CreateSegment("RXO", required: true, choice: true);

            // Act
            var result = segment.GetAllPossibleFirstChildren();

            // Assert
            Assert.That(result, Is.EquivalentTo(new[] { "RXO" }));
        }
        #endregion

#pragma warning disable SA1201
        private static StructureDefinition CreateSegment(
            string name, bool required = false, bool repeating = false, bool choice = false)
        {
            return new StructureDefinition
            {
                Name = name,
                NameAsItAppearsInParent = name,
                IsSegment = true,
                IsRequired = required,
                IsRepeating = repeating,
                IsChoiceElement = choice,
            };
        }

        private static StructureDefinition CreateGroup(string name, params StructureDefinition[] children)
        {
            var group = new StructureDefinition
            {
                Name = name,
                NameAsItAppearsInParent = name,
                IsSegment = false,
            };

            for (var i = 0; i < children.Length; i++)
            {
                children[i].Parent = group;
                children[i].Position = i;
                group.Children.Add(children[i]);
            }

            return group;
        }
    }
}