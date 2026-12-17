namespace NHapi.Base.NUnit.Model
{
    using global::NUnit.Framework;

    using NHapi.Base.Model;
    using NHapi.Base.NUnit.Parser.ChoiceModel;
    using NHapi.Base.Parser;
    using NHapi.Model.V24.Message;
    using NHapi.Model.V24.Segment;

    [TestFixture]
    public class AbstractGroupTests
    {
        private ADT_A01 message;

        [SetUp]
        public void SetUp()
        {
            message = new ADT_A01();
        }

        [Test]
        public void Add_WithChoiceElement_MarksStructureAsChoiceElement()
        {
            // Arrange
            var group = new CHC_O01().ORDER.ORDER_DETAIL;

            // Act / Assert
            Assert.Multiple(() =>
            {
                Assert.That(group.Names, Is.EqualTo(new[] { "OBR", "RXO", "NTE" }));
                Assert.That(group.IsChoiceElement("OBR"), Is.True);
                Assert.That(group.IsChoiceElement("RXO"), Is.True);
                Assert.That(group.IsChoiceElement("NTE"), Is.False);
                Assert.That(group.IsRequired("RXO"), Is.True);
                Assert.That(group.IsRepeating("RXO"), Is.False);
                Assert.That(group.IsRepeating("NTE"), Is.True);
            });
        }

        [Test]
        public void Add_WithoutChoiceArgument_DoesNotMarkStructureAsChoiceElement()
        {
            // Arrange
            var order = (IGroup)new NCH_O01().GetStructure("ORDER");
            var group = (IGroup)order.GetStructure("ORDER_DETAIL");

            // Act / Assert
            Assert.Multiple(() =>
            {
                Assert.That(group.IsChoiceElement("OBR"), Is.False);
                Assert.That(group.IsChoiceElement("RXO"), Is.False);
                Assert.That(group.IsRequired("RXO"), Is.True);
            });
        }

        [Test]
        public void AddNonstandardSegment_WithKnownType_AllowsReturnOfSegment()
        {
            // Arrange
            var segmentToTest = "ARQ";
            var expectedSegmentType = typeof(ARQ);

            // Act
            message.AddNonstandardSegment(segmentToTest);
            message.GetStructure(segmentToTest, 0);
            var result = message.GetStructure(segmentToTest, 1);

            // Assert
            Assert.That(result.GetType(), Is.EqualTo(expectedSegmentType));
        }

        [Test]
        public void AddNonstandardSegment_WithUnknownType_AllowsReturnOfSegment()
        {
            // Arrange
            var segmentToTest = "ZZZ";
            var expectedSegmentType = typeof(GenericSegment);

            // Act
            message.AddNonstandardSegment(segmentToTest);
            var result = message.GetStructure(segmentToTest);

            // Assert
            Assert.That(result.GetType(), Is.EqualTo(expectedSegmentType));
        }

        [Test]
        [Ignore("Cant test this properly since NHapi doesn't yet support adding repetitions at specific locations")]
        public void TestInsertNewRepetition()
        {
            // Arrange
            var input = "MSH|^~\\&|ULTRA|TML|OLIS|OLIS|200905011130||ORU^R01|20169838|T|2.5\r"
                            + "PID|||7005728^^^TML^MR||TEST^RACHEL^DIAMOND||19310313|F|||200 ANYWHERE ST^^TORONTO^ON^M6G 2T9||(416)888-8888||||||1014071185^KR\r"
                            + "PV1|1||OLIS||||OLIST^BLAKE^DONALD^THOR^^^^^921379^^^^OLIST\r"
                            + "ORC|RE||T09-100442-RET-0^^OLIS_Site_ID^ISO|||||||||OLIST^BLAKE^DONALD^THOR^^^^L^921379\r"
                            + "OBR|0||T09-100442-RET-0^^OLIS_Site_ID^ISO|RET^RETICULOCYTE COUNT^HL79901 literal|||200905011106|||||||200905011106||OLIST^BLAKE^DONALD^THOR^^^^L^921379||7870279|7870279|T09-100442|MOHLTC|200905011130||B7|F||1^^^200905011106^^R\r"
                            + "OBX|1\r"
                            + "OBX|3\r"
                            + "OBX|4\r";

            var expected = "MSH|^~\\&|ULTRA|TML|OLIS|OLIS|200905011130||ORU^R01|20169838|T|2.5\r"
                           + "PID|||7005728^^^TML^MR||TEST^RACHEL^DIAMOND||19310313|F|||200 ANYWHERE ST^^TORONTO^ON^M6G 2T9||(416)888-8888||||||1014071185^KR\r"
                           + "PV1|1||OLIS||||OLIST^BLAKE^DONALD^THOR^^^^^921379^^^^OLIST\r"
                           + "ORC|RE||T09-100442-RET-0^^OLIS_Site_ID^ISO|||||||||OLIST^BLAKE^DONALD^THOR^^^^L^921379\r"
                           + "OBR|0||T09-100442-RET-0^^OLIS_Site_ID^ISO|RET^RETICULOCYTE COUNT^HL79901 literal|||200905011106|||||||200905011106||OLIST^BLAKE^DONALD^THOR^^^^L^921379||7870279|7870279|T09-100442|MOHLTC|200905011130||B7|F||1^^^200905011106^^R\r"
                           + "OBX|1\r"
                           + "OBX|2\r"
                           + "OBX|3\r"
                           + "OBX|4\r";

            var oruR01 = new ORU_R01();
            var parser = new PipeParser();

            parser.Parse(oruR01, input);

            // Action
            var newGroup = oruR01.GetPATIENT_RESULT().GetORDER_OBSERVATION().AddOBSERVATION();
            newGroup.OBX.SetIDOBX.Value = "2";

            var result = parser.Encode(oruR01);

            // Assert
            Assert.That(result, Is.EqualTo(expected));
        }

        [Test]
        public void TestRemoveRepetition()
        {
            // Arrange
            var input = "MSH|^~\\&|ULTRA|TML|OLIS|OLIS|200905011130||ORU^R01|20169838|T|2.5\r"
                        + "PID|||7005728^^^TML^MR||TEST^RACHEL^DIAMOND||19310313|F|||200 ANYWHERE ST^^TORONTO^ON^M6G 2T9||(416)888-8888||||||1014071185^KR\r"
                        + "PV1|1||OLIS||||OLIST^BLAKE^DONALD^THOR^^^^^921379^^^^OLIST\r"
                        + "ORC|RE||T09-100442-RET-0^^OLIS_Site_ID^ISO|||||||||OLIST^BLAKE^DONALD^THOR^^^^L^921379\r"
                        + "OBR|0||T09-100442-RET-0^^OLIS_Site_ID^ISO|RET^RETICULOCYTE COUNT^HL79901 literal|||200905011106|||||||200905011106||OLIST^BLAKE^DONALD^THOR^^^^L^921379||7870279|7870279|T09-100442|MOHLTC|200905011130||B7|F||1^^^200905011106^^R\r"
                        + "OBX|1\r"
                        + "OBX|2\r"
                        + "OBX|3\r";

            var expected = "MSH|^~\\&|ULTRA|TML|OLIS|OLIS|200905011130||ORU^R01|20169838|T|2.5\r"
                       + "PID|||7005728^^^TML^MR||TEST^RACHEL^DIAMOND||19310313|F|||200 ANYWHERE ST^^TORONTO^ON^M6G 2T9||(416)888-8888||||||1014071185^KR\r"
                       + "PV1|1||OLIS||||OLIST^BLAKE^DONALD^THOR^^^^^921379^^^^OLIST\r"
                       + "ORC|RE||T09-100442-RET-0^^OLIS_Site_ID^ISO|||||||||OLIST^BLAKE^DONALD^THOR^^^^L^921379\r"
                       + "OBR|0||T09-100442-RET-0^^OLIS_Site_ID^ISO|RET^RETICULOCYTE COUNT^HL79901 literal|||200905011106|||||||200905011106||OLIST^BLAKE^DONALD^THOR^^^^L^921379||7870279|7870279|T09-100442|MOHLTC|200905011130||B7|F||1^^^200905011106^^R\r"
                       + "OBX|1\r"
                       + "OBX|3\r";

            var oruR01 = new ORU_R01();
            var parser = new PipeParser();

            parser.Parse(oruR01, input);

            // Action
            var obx = oruR01.GetPATIENT_RESULT().GetORDER_OBSERVATION().GetOBSERVATION(1);
            oruR01.GetPATIENT_RESULT().GetORDER_OBSERVATION().RemoveOBSERVATIONAt(1);

            var result = parser.Encode(oruR01);

            Assert.Multiple(() =>
            {
                // Assert
                Assert.That(PipeParser.Encode(obx.OBX, EncodingCharacters.FromMessage(oruR01)), Is.EqualTo("OBX|2"));
                Assert.That(result, Is.EqualTo(expected));
            });
        }

        #region GetStructureName
        [Test]
        public void GetStructureName_ReturnsClassName()
        {
            // Act & Assert
            Assert.That(message.GetStructureName(), Is.EqualTo("ADT_A01"));
        }
        #endregion

        #region GetStructure
        [Test]
        public void GetStructure_UnknownName_ThrowsHL7Exception()
        {
            // Act & Assert
            Assert.That(() => message.GetStructure("UNKNOWN"), Throws.TypeOf<HL7Exception>());
        }

        [Test]
        public void GetStructure_NonRepeatingSecondRep_ThrowsHL7Exception()
        {
            // Arrange
            // MSH is non-repeating; requesting rep 1 should throw
            message.GetStructure("MSH", 0); // initialise rep 0 first

            // Act & Assert
            Assert.That(() => message.GetStructure("MSH", 1), Throws.TypeOf<HL7Exception>());
        }

        [Test]
        public void GetStructure_RepBeyondExisting_ThrowsHL7Exception()
        {
            // Arrange
            // NK1 is repeating; requesting rep 2 without first creating rep 1 should throw
            message.GetStructure("NK1", 0);

            // Act & Assert
            Assert.That(() => message.GetStructure("NK1", 2), Throws.TypeOf<HL7Exception>());
        }
        #endregion

        #region GetStructureNames
        [Test]
        public void Names_ContainsExpectedSegments()
        {
            // Act & Assert
            Assert.That(message.Names, Does.Contain("MSH").And.Contains("PID").And.Contains("EVN"));
        }
        #endregion

        #region AddStructure
        [Test]
        public void AddStructure_RepeatingSegment_ReturnsNewInstance()
        {
            // Arrange
            var first = message.GetStructure("NK1", 0);

            // Act
            var second = message.AddStructure("NK1");

            // Assert
            Assert.That(second, Is.Not.SameAs(first));
        }

        [Test]
        public void AddStructure_UnknownName_ThrowsHL7Exception()
        {
            // Act & Assert
            Assert.That(() => message.AddStructure("UNKNOWN"), Throws.TypeOf<HL7Exception>());
        }

        [Test]
        public void AddStructure_NonRepeatingWithExistingItem_ThrowsHL7Exception()
        {
            // Arrange
            message.GetStructure("MSH", 0); // initialise first rep

            // Act & Assert
            Assert.That(() => message.AddStructure("MSH"), Throws.TypeOf<HL7Exception>());
        }
        #endregion

        #region RemoveStructure
        [Test]
        public void RemoveStructure_ExistingItem_RemovesIt()
        {
            // Arrange
            var nk1 = message.GetStructure("NK1", 0);
            message.AddStructure("NK1");
            Assert.That(message.CurrentReps("NK1"), Is.EqualTo(2));

            // Act
            message.RemoveStructure("NK1", nk1);

            // Assert
            Assert.That(message.CurrentReps("NK1"), Is.EqualTo(1));
        }

        [Test]
        public void RemoveStructure_UnknownName_ThrowsHL7Exception()
        {
            // Act & Assert
            Assert.That(() => message.RemoveStructure("UNKNOWN", message.MSH), Throws.TypeOf<HL7Exception>());
        }
        #endregion

        #region IsRequired
        [Test]
        public void IsRequired_RequiredSegment_ReturnsTrue()
        {
            // Act & Assert
            Assert.That(message.IsRequired("MSH"), Is.True);
        }

        [Test]
        public void IsRequired_OptionalSegment_ReturnsFalse()
        {
            // Act & Assert
            Assert.That(message.IsRequired("NK1"), Is.False);
        }

        [Test]
        public void IsRequired_UnknownName_ThrowsHL7Exception()
        {
            // Act & Assert
            Assert.That(() => message.IsRequired("UNKNOWN"), Throws.TypeOf<HL7Exception>());
        }
        #endregion

        #region IsRepeating
        [Test]
        public void IsRepeating_RepeatingSegment_ReturnsTrue()
        {
            // Act & Assert
            Assert.That(message.IsRepeating("NK1"), Is.True);
        }

        [Test]
        public void IsRepeating_NonRepeatingSegment_ReturnsFalse()
        {
            // Act & Assert
            Assert.That(message.IsRepeating("MSH"), Is.False);
        }

        [Test]
        public void IsRepeating_UnknownName_ThrowsHL7Exception()
        {
            // Act & Assert
            Assert.That(() => message.IsRepeating("UNKNOWN"), Throws.TypeOf<HL7Exception>());
        }
        #endregion

        #region IsChoiceElement
        [Test]
        public void IsChoiceElement_StandardSegment_ReturnsFalse()
        {
            // Act & Assert
            Assert.That(message.IsChoiceElement("MSH"), Is.False);
        }

        [Test]
        public void IsChoiceElement_UnknownName_ThrowsHL7Exception()
        {
            // Act & Assert
            Assert.That(() => message.IsChoiceElement("UNKNOWN"), Throws.TypeOf<HL7Exception>());
        }
        #endregion

        #region IsGroup
        [Test]
        public void IsGroup_GroupStructure_ReturnsTrue()
        {
            // Act & Assert
            Assert.That(message.IsGroup("PROCEDURE"), Is.True);
        }

        [Test]
        public void IsGroup_SegmentStructure_ReturnsFalse()
        {
            // Act & Assert
            Assert.That(message.IsGroup("MSH"), Is.False);
        }

        [Test]
        public void IsGroup_UnknownName_ThrowsHL7Exception()
        {
            // Act & Assert
            Assert.That(() => message.IsGroup("UNKNOWN"), Throws.TypeOf<HL7Exception>());
        }
        #endregion

        #region CurrentReps
        [Test]
        public void CurrentReps_NoAccess_ReturnsZero()
        {
            // Act & Assert
            Assert.That(message.CurrentReps("NK1"), Is.EqualTo(0));
        }

        [Test]
        public void CurrentReps_AfterAccess_ReturnsCount()
        {
            // Arrange
            message.GetStructure("NK1", 0);
            message.GetStructure("NK1", 1);

            // Act & Assert
            Assert.That(message.CurrentReps("NK1"), Is.EqualTo(2));
        }

        [Test]
        public void CurrentReps_UnknownName_ThrowsHL7Exception()
        {
            // Act & Assert
            Assert.That(() => message.CurrentReps("UNKNOWN"), Throws.TypeOf<HL7Exception>());
        }
        #endregion

        #region GetAll
        [Test]
        public void GetAll_AfterAccess_ReturnsAllRepetitions()
        {
            // Arrange
            message.GetStructure("NK1", 0);
            message.GetStructure("NK1", 1);

            // Act
            var all = message.GetAll("NK1");

            // Assert
            Assert.That(all.Length, Is.EqualTo(2));
        }

        [Test]
        public void GetAll_UnknownName_ThrowsHL7Exception()
        {
            // Act & Assert
            Assert.That(() => message.GetAll("UNKNOWN"), Throws.TypeOf<HL7Exception>());
        }
        #endregion

        #region GetClass
        [Test]
        public void GetClass_Segment_ReturnsCorrectType()
        {
            // Act & Assert
            Assert.That(message.GetClass("MSH"), Is.EqualTo(typeof(MSH)));
        }

        [Test]
        public void GetClass_Group_ReturnsGroupType()
        {
            // Act & Assert
            Assert.That(message.GetClass("PROCEDURE"), Is.EqualTo(typeof(NHapi.Model.V24.Group.ADT_A01_PROCEDURE)));
        }
        #endregion

        #region AddNonstandardSegment_WithIndex
        [Test]
        public void AddNonstandardSegment_AtIndexZero_ThrowsHL7Exception()
        {
            // Act & Assert
            Assert.That(() => message.AddNonstandardSegment("ZZZ", 0), Throws.TypeOf<HL7Exception>());
        }

        [Test]
        public void AddNonstandardSegment_AtValidIndex_AddsSegment()
        {
            // Act
            message.AddNonstandardSegment("ZZZ", 1);

            // Assert
            Assert.That(message.GetStructure("ZZZ"), Is.Not.Null);
        }
        #endregion

        #region Obsolete
        [Test]
        public void ObsoleteAddNonstandardSegment_DelegatesToAddNonstandardSegment()
        {
            // Act
#pragma warning disable CS0618
            message.addNonstandardSegment("ZZZ");
#pragma warning restore CS0618

            // Assert
            Assert.That(message.GetStructure("ZZZ"), Is.Not.Null);
        }

        [Test]
        public void ObsoleteCurrentReps_DelegatesToCurrentReps()
        {
            // Arrange
            message.GetStructure("NK1", 0);

            // Act & Assert
#pragma warning disable CS0618
            Assert.That(message.currentReps("NK1"), Is.EqualTo(1));
#pragma warning restore CS0618
        }
        #endregion
    }
}
