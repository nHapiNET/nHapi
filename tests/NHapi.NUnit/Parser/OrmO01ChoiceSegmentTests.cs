namespace NHapi.NUnit.Parser
{
    using System;
    using System.Collections.Generic;

    using global::NUnit.Framework;

    using NHapi.Base.Model;
    using NHapi.Base.Parser;
    using NHapi.Base.Util;

    using V22 = NHapi.Model.V22.Message;
    using V23 = NHapi.Model.V23.Message;
    using V231 = NHapi.Model.V231.Message;
    using V24 = NHapi.Model.V24.Message;
    using V25 = NHapi.Model.V25.Message;
    using V251 = NHapi.Model.V251.Message;
    using V26 = NHapi.Model.V26.Message;

    /// <summary>
    /// Tests for parsing choice segments in the ORM^O01 ORDER_DETAIL group, see
    /// https://github.com/nHapiNET/nHapi/issues/794.
    /// </summary>
    [TestFixture]
    public class OrmO01ChoiceSegmentTests
    {
        private const string ExpectedRxoValue = "65862000330";

        private const string ExpectedObrValue = "003038";

        #region LegacyPipeParser
        [TestCaseSource(nameof(IssueVersions))]
        public void LegacyPipeParser_OrcFollowedByRxo_PopulatesRxo(string version, Func<IMessage, IGroup> getOrderDetail)
        {
            // Arrange
            var parser = new LegacyPipeParser();

            // Act
            var message = parser.Parse(GetOrcRxoMessage(version));

            // Assert
            Assert.That(GetValue(getOrderDetail(message), "RXO", 1), Is.EqualTo(ExpectedRxoValue));
        }
        #endregion

        #region PipeParser
        [TestCaseSource(nameof(AllVersions))]
        public void PipeParser_OrcFollowedByRxo_WithThrowHl7Exception_PopulatesRxo(string version, Func<IMessage, IGroup> getOrderDetail)
        {
            // Arrange
            var parser = new PipeParser();
            var options = new ParserOptions { UnexpectedSegmentBehaviour = UnexpectedSegmentBehaviour.ThrowHl7Exception };

            // Act
            var message = parser.Parse(GetOrcRxoMessage(version), options);

            // Assert
            var orderDetail = getOrderDetail(message);
            Assert.Multiple(() =>
            {
                Assert.That(GetValue(orderDetail, "RXO", 1), Is.EqualTo(ExpectedRxoValue));
                Assert.That(GetValue(orderDetail, "OBR", 4), Is.Null.Or.Empty);
            });
        }

        [TestCaseSource(nameof(AllVersions))]
        public void PipeParser_OrcFollowedByRxo_WithDefaultOptions_PopulatesRxo(string version, Func<IMessage, IGroup> getOrderDetail)
        {
            // Arrange
            var parser = new PipeParser();

            // Act
            var message = parser.Parse(GetOrcRxoMessage(version));

            // Assert
            Assert.That(GetValue(getOrderDetail(message), "RXO", 1), Is.EqualTo(ExpectedRxoValue));
        }

        [TestCaseSource(nameof(AllVersions))]
        public void PipeParser_OrcFollowedByObr_WithThrowHl7Exception_PopulatesObr(string version, Func<IMessage, IGroup> getOrderDetail)
        {
            // Arrange
            var parser = new PipeParser();
            var options = new ParserOptions { UnexpectedSegmentBehaviour = UnexpectedSegmentBehaviour.ThrowHl7Exception };

            // Act
            var message = parser.Parse(GetOrcObrMessage(version), options);

            // Assert
            var orderDetail = getOrderDetail(message);
            Assert.Multiple(() =>
            {
                Assert.That(GetValue(orderDetail, "OBR", 4), Is.EqualTo(ExpectedObrValue));
                Assert.That(GetValue(orderDetail, "RXO", 1), Is.Null.Or.Empty);
            });
        }
        #endregion

#pragma warning disable SA1201
        private static IEnumerable<object[]> IssueVersions()
        {
            yield return new object[] { "2.3", (Func<IMessage, IGroup>)(m => ((V23.ORM_O01)m).GetORDER().ORDER_DETAIL) };
            yield return new object[] { "2.3.1", (Func<IMessage, IGroup>)(m => ((V231.ORM_O01)m).GetORDER().ORDER_DETAIL) };
            yield return new object[] { "2.5", (Func<IMessage, IGroup>)(m => ((V25.ORM_O01)m).GetORDER().ORDER_DETAIL) };
            yield return new object[] { "2.5.1", (Func<IMessage, IGroup>)(m => ((V251.ORM_O01)m).GetORDER().ORDER_DETAIL) };
        }

        private static IEnumerable<object[]> AllVersions()
        {
            yield return new object[] { "2.2", (Func<IMessage, IGroup>)(m => ((V22.ORM_O01)m).GetORDER().ORDER_DETAIL) };

            foreach (var issueVersion in IssueVersions())
            {
                yield return issueVersion;
            }

            yield return new object[] { "2.4", (Func<IMessage, IGroup>)(m => ((V24.ORM_O01)m).GetORDER().ORDER_DETAIL) };
            yield return new object[] { "2.6", (Func<IMessage, IGroup>)(m => ((V26.ORM_O01)m).GetORDER().ORDER_DETAIL) };
        }

        private static string GetValue(IGroup group, string segmentName, int field)
        {
            return Terser.Get((ISegment)group.GetStructure(segmentName), field, 0, 1, 1);
        }

        private static string GetOrcRxoMessage(string version)
        {
            return GetMessageHeader(version)
                 + "ORC|NW|1016314\r"
                 + "RXO|65862000330^MIRTAZAPINE^NDC^^REMERON^|1||30MG|TAB||1 TAB By Mouth QHS(2000)||G||60|Doses|0|123456^Jones, NP^Joan\r";
        }

        private static string GetOrcObrMessage(string version)
        {
            return GetMessageHeader(version)
                 + "ORC|NW|20060307110114\r"
                 + "OBR|1|20060307110114||003038^Urinalysis^L|||20060307110114\r";
        }

        private static string GetMessageHeader(string version)
        {
            return $"MSH|^~\\&|HIS|MedCenter|LIS|MedCenter|20060307110114||ORM^O01|MSGID20060307110114|P|{version}\r"
                 + "PID|||12001||Jones^John^^^Mr.||19670824|M|||123 West St.^^Denver^CO^80020^USA|||||||\r"
                 + "PV1||O|OP^PAREG^||||2342^Jones^Bob|||OP|||||||||2|||||||||||||||||||||||||20060307110111|\r";
        }
    }
}