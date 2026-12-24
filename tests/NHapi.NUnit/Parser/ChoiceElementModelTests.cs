/*
  SPDX-FileCopyrightText: nHapi contributors
  SPDX-License-Identifier: MPL-2.0
*/

namespace NHapi.NUnit.Parser
{
    using System;
    using System.Linq;
    using System.Reflection;

    using global::NUnit.Framework;

    using NHapi.Base;
    using NHapi.Base.Model;
    using NHapi.Base.Parser;
    using NHapi.Base.Util;

    /// <summary>
    /// Tests that the generated models only mark segments as choice elements where the standard separates
    /// them with vertical bars (see 2.12.1 in v2.6), and not where angle brackets only name a required group.
    /// </summary>
    [TestFixture]
    public class ChoiceElementModelTests
    {
        private const string PatientCareStructures =
            "PGL_PC6 PPG_PCG PPP_PCB PPR_PC1 PPT_PCL PPV_PCA PRR_PC5 PTR_PCF";

        private const string LineItemGroup =
            "PRODUCT_SERVICE_SECTION/PRODUCT_SERVICE_GROUP/PRODUCT_SERVICE_LINE_ITEM";

        #region IsChoiceElement
        [TestCase("V21", "ORM_O01 ORR_O02")]
        [TestCase("V22", "ORM_O01 ORR_O02")]
        [TestCase("V23", "ORM_O01 ORR_O02 OSR_Q06")]
        [TestCase("V231", "ORM_O01 ORR_O02 OSR_Q06 " + PatientCareStructures)]
        [TestCase("V24", "ORM_O01 ORR_O02 OSR_Q06 " + PatientCareStructures)]
        [TestCase("V25", "ORM_O01 ORR_O02 OSR_Q06 " + PatientCareStructures)]
        [TestCase("V251", "ORM_O01 ORR_O02 OSR_Q06 " + PatientCareStructures)]
        [TestCase("V26", "ORM_O01 ORR_O02 OSR_Q06 " + PatientCareStructures)]
        [TestCase("V27", "CCI_I22 CCM_I21 CCR_I16 CCU_I20 CQU_I19 " + PatientCareStructures)]
        [TestCase("V271", "CCI_I22 CCM_I21 CCR_I16 CCU_I20 CQU_I19 " + PatientCareStructures)]
        [TestCase("V28", "CCI_I22 CCM_I21 CCR_I16 CCU_I20 CQU_I19 PGL_PC6 PPG_PCG PPP_PCB PPR_PC1")]
        [TestCase("V281", "CCI_I22 CCM_I21 CCR_I16 CCU_I20 CQU_I19 PGL_PC6 PPG_PCG PPP_PCB PPR_PC1")]
        public void IsChoiceElement_IsTrueOnlyInStructuresWithChoices(string version, string expectedStructures)
        {
            // Arrange
            var messageTypes = Assembly.Load($"NHapi.Model.{version}")
                .GetTypes()
                .Where(type => typeof(IMessage).IsAssignableFrom(type) && !type.IsAbstract);

            // Act
            var structures = messageTypes
                .Where(type => HasChoiceElement((IGroup)Activator.CreateInstance(type)))
                .Select(type => type.Name);

            // Assert
            Assert.That(structures, Is.EquivalentTo(expectedStructures.Split(' ')));
        }
        #endregion

        #region Parse
        [TestCase("2.6")]
        [TestCase("2.7")]
        [TestCase("2.7.1")]
        [TestCase("2.8")]
        [TestCase("2.8.1")]
        public void Parse_RepeatedAutInInvoiceLineItem_DoesNotAddLineItem(string version)
        {
            // Arrange
            var parser = new PipeParser();

            // Act
            var message = parser.Parse(GetInvoiceWithRepeatedAut(version));

            // Assert
            var terser = new Terser(message);
            var serviceGroup = terser.GetSegment("PRODUCT_SERVICE_SECTION/PRODUCT_SERVICE_GROUP/PSG").ParentStructure;
            Assert.Multiple(() =>
            {
                Assert.That(serviceGroup.GetAll("PRODUCT_SERVICE_LINE_ITEM"), Has.Length.EqualTo(2));
                Assert.That(terser.Get($"{LineItemGroup}(0)/PSL-1"), Is.EqualTo("LINE1"));
                Assert.That(terser.Get($"{LineItemGroup}(0)/LOC-1"), Is.EqualTo("WARD1"));
                Assert.That(terser.Get($"{LineItemGroup}(1)/PSL-1"), Is.EqualTo("LINE2"));
            });
        }

        [TestCase("2.6")]
        [TestCase("2.7")]
        [TestCase("2.7.1")]
        [TestCase("2.8")]
        [TestCase("2.8.1")]
        public void Parse_RepeatedAutInInvoiceLineItem_WithThrowHl7Exception_ThrowsHl7Exception(string version)
        {
            // Arrange
            var parser = new PipeParser();
            var options = new ParserOptions { UnexpectedSegmentBehaviour = UnexpectedSegmentBehaviour.ThrowHl7Exception };

            // Act & Assert
            Assert.That(
                () => parser.Parse(GetInvoiceWithRepeatedAut(version), options),
                Throws.TypeOf<HL7Exception>().With.Message.Contains("AUT"));
        }
        #endregion

        /// <summary>
        /// An invoice with two line items.  The first has two AUT segments, but the standard allows only one.
        /// </summary>
        private static string GetInvoiceWithRepeatedAut(string version)
        {
            return $"MSH|^~\\&|CLINIC|SITE|PAYER|HQ|20240115093000||EHC^E01^EHC_E01|1|P|{version}\r"
                + "IVC|INV1\r"
                + "PSS|SECTION1\r"
                + "PSG|GROUP1\r"
                + "PSL|LINE1\r"
                + "AUT|PLAN1\r"
                + "AUT|PLAN2\r"
                + "LOC|WARD1\r"
                + "PSL|LINE2\r";
        }

        private static bool HasChoiceElement(IGroup group)
        {
            return group.Names.Any(name =>
                group.IsChoiceElement(name) || (group.IsGroup(name) && HasChoiceElement((IGroup)group.GetStructure(name))));
        }
    }
}