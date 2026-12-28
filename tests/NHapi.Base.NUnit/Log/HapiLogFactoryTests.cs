/*
  SPDX-FileCopyrightText: nHapi contributors
  SPDX-License-Identifier: MPL-2.0
*/

namespace NHapi.Base.NUnit.Log
{
    using System;
    using System.Diagnostics;
    using System.IO;
    using System.Text;

    using global::NUnit.Framework;

    using NHapi.Base.Log;
    using NHapi.Base.Parser;

    [TestFixture]
    [NonParallelizable]
    public class HapiLogFactoryTests
    {
        private const string ListenerName = nameof(HapiLogFactoryTests);

        private TraceLevel originalLevel;
        private StringBuilder output;

        [SetUp]
        public void SetUp()
        {
            originalLevel = HapiLogFactory.Level;
            output = new StringBuilder();
            Trace.Listeners.Add(new TextWriterTraceListener(new StringWriter(output), ListenerName));
        }

        [TearDown]
        public void TearDown()
        {
            HapiLogFactory.Level = originalLevel;
            Trace.Listeners.Remove(ListenerName);
        }

        [Test]
        public void Level_SetsTheTraceSwitch([Values] TraceLevel level)
        {
            // Act
            HapiLogFactory.Level = level;

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(HapiLogFactory.Level, Is.EqualTo(level));
                Assert.That(EntLibLogger.TraceSwitch.Level, Is.EqualTo(level));
            });
        }

        [Test]
        public void Level_ChangedAfterFirstUse_AppliesToExistingParser()
        {
            // Arrange
            const string Text = "MSH|^~\\&|A|B|C|D|20060704||ADT^A01|1|P|2.4\rEVN|\rPID|1||12345\rPV1|1\r";
            var sut = new PipeParser();
            HapiLogFactory.Level = TraceLevel.Off;
            sut.Parse(Text);
            var writtenWhenOff = output.ToString();

            // Act
            HapiLogFactory.Level = TraceLevel.Verbose;
            sut.Parse(Text);
            var writtenWhenVerbose = output.ToString();

            HapiLogFactory.Level = TraceLevel.Off;
            sut.Parse(Text);

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(writtenWhenOff, Is.Empty);
                Assert.That(writtenWhenVerbose, Does.Contain("Found class NHapi.Model.V24.Message.ADT_A01"));
                Assert.That(output.ToString(), Is.EqualTo(writtenWhenVerbose));
            });
        }

        [Test]
        public void Level_NotATraceLevel_ThrowsArgumentException()
        {
            // Act & Assert
            Assert.That(() => HapiLogFactory.Level = (TraceLevel)99, Throws.InstanceOf<ArgumentException>());
        }
    }
}