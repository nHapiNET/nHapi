namespace NHapi.NUnit.Parser
{
    using System;
    using System.Collections.Generic;

    using global::NUnit.Framework;

    using NHapi.Base.Model;
    using NHapi.Base.Parser;

    using V23 = NHapi.Model.V23.Message;
    using V231 = NHapi.Model.V231.Message;
    using V25 = NHapi.Model.V25.Message;
    using V251 = NHapi.Model.V251.Message;

    /// <summary>
    /// Tests for parsing choice segments in the ORM^O01 ORDER_DETAIL group, see
    /// https://github.com/nHapiNET/nHapi/issues/794.
    /// </summary>
    [TestFixture]
    public class OrmO01ChoiceSegmentTests
    {
        private const string ExpectedRxoValue = "65862000330";

        #region LegacyPipeParser
        [TestCaseSource(nameof(IssueVersions))]
        public void LegacyPipeParser_OrcFollowedByRxo_PopulatesRxo(string version, Func<IMessage, string> getRxoValue)
        {
            // Arrange
            var parser = new LegacyPipeParser();

            // Act
            var message = parser.Parse(GetOrcRxoMessage(version));

            // Assert
            Assert.That(getRxoValue(message), Is.EqualTo(ExpectedRxoValue));
        }
        #endregion

#pragma warning disable SA1201
        private static IEnumerable<object[]> IssueVersions()
        {
            yield return new object[] { "2.3", (Func<IMessage, string>)(m => ((V23.ORM_O01)m).GetORDER().ORDER_DETAIL.RXO.RequestedGiveCode.Identifier.Value) };
            yield return new object[] { "2.3.1", (Func<IMessage, string>)(m => ((V231.ORM_O01)m).GetORDER().ORDER_DETAIL.RXO.RequestedGiveCode.Identifier.Value) };
            yield return new object[] { "2.5", (Func<IMessage, string>)(m => ((V25.ORM_O01)m).GetORDER().ORDER_DETAIL.RXO.RequestedGiveCode.Identifier.Value) };
            yield return new object[] { "2.5.1", (Func<IMessage, string>)(m => ((V251.ORM_O01)m).GetORDER().ORDER_DETAIL.RXO.RequestedGiveCode.Identifier.Value) };
        }

        private static string GetOrcRxoMessage(string version)
        {
            return $"MSH|^~\\&|HIS|MedCenter|LIS|MedCenter|20060307110114||ORM^O01|MSGID20060307110114|P|{version}\r"
                 + "PID|||12001||Jones^John^^^Mr.||19670824|M|||123 West St.^^Denver^CO^80020^USA|||||||\r"
                 + "PV1||O|OP^PAREG^||||2342^Jones^Bob|||OP|||||||||2|||||||||||||||||||||||||20060307110111|\r"
                 + "ORC|NW|1016314\r"
                 + "RXO|65862000330^MIRTAZAPINE^NDC^^REMERON^|1||30MG|TAB||1 TAB By Mouth QHS(2000)||G||60|Doses|0|123456^Jones, NP^Joan\r";
        }
    }
}