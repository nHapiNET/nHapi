namespace NHapi.NUnit.SourceGeneration.Generators
{
    using System.Collections.Concurrent;
    using System.IO;
    using System.Linq;
    using System.Text;
    using System.Threading.Tasks;

    using global::NUnit.Framework;

    using Microsoft.Extensions.Configuration;

    using NHapi.SourceGeneration;
    using NHapi.SourceGeneration.Generators;

    using VerifyNUnit;

    [TestFixture]
    public class MessageGeneratorTests
    {
        public MessageGeneratorTests()
        {
            this.Configuration = new ConfigurationBuilder()
                .SetBasePath(Directory.GetCurrentDirectory())
                .AddJsonFile(@"appsettings.test.json", false, false)
                .Build();
        }

        private IConfiguration Configuration { get; set; }

        [Test]
        [Explicit]
        [TestCase("2.1")]
        [TestCase("2.2")]
        [TestCase("2.3")]
        [TestCase("2.3.1")]
        [TestCase("2.4")]
        [TestCase("2.5")]
        [TestCase("2.5.1")]
        [TestCase("2.6")]
        [TestCase("2.7")]
        [TestCase("2.7.1")]
        [TestCase("2.8")]
        [TestCase("2.8.1")]
        public async Task MakeAll_GeneratesAllMessages(string version)
        {
            // Arrange
            var results = new ConcurrentDictionary<string, string>();

            FileAbstraction.UsingImplementation((filePath, bytes) =>
            {
                filePath = Path.GetRelativePath(Directory.GetCurrentDirectory(), filePath);
                results.TryAdd(filePath, Encoding.UTF8.GetString(bytes));
            });

            ConfigurationSettings.ConnectionString = this.Configuration.GetConnectionString("Hl7Database");

            // Act
            MessageGenerator.MakeAll("basepath", version);

            // Assert
            Assert.That(results, Is.Not.Empty);

            await Verifier.Verify(results)
                .UseTextForParameters(version.Replace(".", string.Empty));
        }

        [TestCase("MSH < OBR | RXO > NTE", "OBR RXO", TestName = "ResolveChoices_BarsBetweenParts_FlagsEveryAlternative")]
        [TestCase("MSH < IVC PYE CTD >", "", TestName = "ResolveChoices_NamedGroup_FlagsNothing")]
        [TestCase("MSH < IVC { PSS [ PSG PSL ] } >", "", TestName = "ResolveChoices_GroupsInNamedGroup_FlagsNothing")]
        [TestCase("MSH < IVC < OBR | RXO > PYE >", "OBR RXO", TestName = "ResolveChoices_ChoiceInNamedGroup_FlagsOnlyTheChoice")]
        [TestCase("MSH < IVC { PSS < OBR | RXO > NTE } >", "OBR RXO", TestName = "ResolveChoices_ChoiceInGroupInNamedGroup_FlagsOnlyTheChoice")]
        [TestCase("MSH < OBR | < IVC PYE > | RXO > NTE", "OBR RXO", TestName = "ResolveChoices_NamedGroupInChoice_FlagsOnlyTheChoice")]
        [TestCase("MSH < OBR | [{ IVC PYE }] | RXO > NTE", "OBR RXO", TestName = "ResolveChoices_RepeatingGroupInChoice_FlagsOnlyTheChoice")]
        [TestCase("MSH < IVC PYE > < OBR | RXO >", "OBR RXO", TestName = "ResolveChoices_ChoiceAfterNamedGroup_FlagsOnlyTheChoice")]
        public void ResolveChoices_FlagsSegmentsSeparatedByBars(string definition, string expectedChoices)
        {
            // Arrange
            var names = definition.Split(' ');
            var definitions = names.Select(name => new SegmentDef(name, null, true, false, null)).ToList();

            // Act
            var result = MessageGenerator.ResolveChoices(definitions);

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(result.Select(def => def.Name), Is.EqualTo(names.Where(name => name is not ("<" or "|" or ">"))));
                Assert.That(string.Join(" ", result.Where(def => def.IsChoice).Select(def => def.Name)), Is.EqualTo(expectedChoices));
            });
        }
    }
}