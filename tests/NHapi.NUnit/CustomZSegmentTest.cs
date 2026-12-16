namespace NHapi.NUnit
{
    using System;

    using global::NUnit.Framework;

    using NHapi.Base;
    using NHapi.Base.Parser;
    using NHapi.Model.V22_ZSegments;
    using NHapi.Model.V22_ZSegments.Message;

    [TestFixture]
    public class CustomZSegmentTest
    {
        [Test]
        public void ParseADT_A08()
        {
            // this is some fictive data
            var message = @"MSH|^~\&|SUNS1|OVI02|AZIS|CMD|200606221348||ADT^A08|1049691900|P|2.2
EVN|A08|200601060800
PID||8912716038^^^51276|0216128^^^51276||BARDOUN^LEA SACHA||19981201|F|||AVENUE FRANC GOLD 8^^LUXEMBOURGH^^6780^150||053/12456789||N|S|||99120162652||^^^|||||B
PV1||O|^^|U|||07632^MORTELO^POL^^^DR.|^^^^^|||||N||||||0200001198
PV2|||^^AZIS||N|||200601060800
IN1|0001|2|314000|||||||||19800101|||1|BARDOUN^LEA SACHA|1|19981201|AVENUE FRANC GOLD 8^^LUXEMBOURGH^^6780^150|||||||||||||||||
ZIN|0164652011399|0164652011399|101|101|45789^Broken bone"
            .Replace("\r\n", "\r").Replace("\n", "\r");

            /*  **********************************************************
             * Requirements:
             *
             * 1) You need to update the project's app.config <configSections>
             * element to include the 'Hl7PackageCollection' configuration section
             *
             * <configSections>
             *  <section name="Hl7PackageCollection" type="NHapi.Base.Model.Configuration.HL7PackageConfigurationSection, NHapi.Base"/>
             * </configSections>
             *
             * And then you need to add a configuration that details the namespace and
             * custom version name so that the PipeParser can find the custom definitions:
             *
             * <Hl7PackageCollection>
             *     <HL7Package name="NHapi.Model.V22_ZSegments" version="2.2.CustomZ"/>
             * </Hl7PackageCollection>
             *
             * 2) You need to use this PipeParse.Parse(message, version) method
             * and use the version you defined in the app.config above.
             *
            * ***********************************************************/
            var parser = new PipeParser();

            var m = parser.Parse(message, Constants.VERSION);

            Assert.That(m, Is.Not.Null);

            Console.WriteLine($"Type: {m.GetType()}");

            var adtA08 = (ADT_A08)m;

            Assert.Multiple(() =>
            {
                // verify some Z segment data
                Assert.That(adtA08.ZIN.AccidentData.Id.Value, Is.EqualTo("45789"));
                Assert.That(adtA08.ZIN.AccidentData.Text.Value, Is.EqualTo("Broken bone"));
            });
        }

        [Test]
        public void EncodeADT_A08_ParsedWithCustomVersion_RoundTrips()
        {
            // Arrange
            var parser = new PipeParser();
            var message = GetCustomVersionMessage();

            // Act
            var parsed = parser.Parse(message, Constants.VERSION);
            var encoded = parser.Encode(parsed);

            // Assert
            Assert.Multiple(() =>
            {
                // The custom package's ADT_A08 inherits the v2.2 model's version, so the message
                // reports 2.2 rather than 2.2.CustomZ, and encoding isn't affected by the custom
                // version string.
                Assert.That(parsed.Version, Is.EqualTo("2.2"));
                Assert.That(encoded, Is.EqualTo(message + "\r"));
                Assert.That(VersionRulesRegistry.Shared.Resolve(Constants.VERSION).Version, Is.EqualTo(Hl7Version.V22));
            });
        }

        /// <summary>
        /// A message whose model reports a custom version string encodes, because the encoding
        /// characters follow the rules <see cref="VersionRulesRegistry"/> resolves for "2.2.CustomZ",
        /// which are the 2.2 rules, rather than reading the version with <see cref="System.Version"/>.
        /// </summary>
        [Test]
        public void EncodeADT_A08_ModelReportsCustomVersion_RoundTrips()
        {
            // Arrange
            var parser = new PipeParser();
            var custom = new CustomVersionADT_A08();
            var message = GetCustomVersionMessage();
            parser.Parse(custom, message);

            // Act
            var encoded = parser.Encode(custom);

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(custom.Version, Is.EqualTo(Constants.VERSION));
                Assert.That(encoded, Is.EqualTo(message + "\r"));
            });
        }

#pragma warning disable SA1204
        private static string GetCustomVersionMessage()
        {
            return "MSH|^~\\&|SUNS1|OVI02|AZIS|CMD|200606221348||ADT^A08|1049691900|P|2.2\r"
                 + "EVN|A08|200601060800\r"
                 + "PID||8912716038^^^51276|0216128^^^51276||BARDOUN^LEA SACHA||19981201|F\r"
                 + "PV1||O\r"
                 + "ZIN|0164652011399|0164652011399|101|101|45789^Broken bone";
        }
#pragma warning restore SA1204

        private class CustomVersionADT_A08 : ADT_A08
        {
            public CustomVersionADT_A08()
            {
            }

            public CustomVersionADT_A08(IModelClassFactory factory)
                : base(factory)
            {
            }

            public override string Version => Constants.VERSION;
        }
    }
}