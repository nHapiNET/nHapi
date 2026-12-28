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
    using NHapi.Base.Util;
    using NHapi.Model.V24.Message;

    [TestFixture]
    [NonParallelizable]
    public class EntLibLoggerTests
    {
        private const string Marker = "SECRETMARKER";

        private const string ListenerName = nameof(EntLibLoggerTests);

        private TraceLevel originalLevel;
        private StringBuilder output;

        [SetUp]
        public void SetUp()
        {
            originalLevel = EntLibLogger.TraceSwitch.Level;
            output = new StringBuilder();
            Trace.Listeners.Add(new TextWriterTraceListener(new StringWriter(output), ListenerName));
        }

        [TearDown]
        public void TearDown()
        {
            EntLibLogger.TraceSwitch.Level = originalLevel;
            Trace.Listeners.Remove(ListenerName);
        }

        #region Enabled
        [TestCase(TraceLevel.Off, false, false, false, false)]
        [TestCase(TraceLevel.Error, true, false, false, false)]
        [TestCase(TraceLevel.Warning, true, true, false, false)]
        [TestCase(TraceLevel.Info, true, true, true, false)]
        [TestCase(TraceLevel.Verbose, true, true, true, true)]
        public void Enabled_FollowsTraceSwitch(TraceLevel level, bool error, bool warning, bool info, bool verbose)
        {
            // Arrange
            var sut = HapiLogFactory.GetHapiLog(typeof(EntLibLoggerTests));

            // Act
            EntLibLogger.TraceSwitch.Level = level;

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(sut.FatalEnabled, Is.EqualTo(error), nameof(sut.FatalEnabled));
                Assert.That(sut.ErrorEnabled, Is.EqualTo(error), nameof(sut.ErrorEnabled));
                Assert.That(sut.WarnEnabled, Is.EqualTo(warning), nameof(sut.WarnEnabled));
                Assert.That(sut.InfoEnabled, Is.EqualTo(info), nameof(sut.InfoEnabled));
                Assert.That(sut.TraceEnabled, Is.EqualTo(info), nameof(sut.TraceEnabled));
                Assert.That(sut.DebugEnabled, Is.EqualTo(verbose), nameof(sut.DebugEnabled));
            });
        }

        [Test]
        public void Enabled_AgreesWithWhatIsWritten([Values] TraceLevel level)
        {
            // Arrange
            var sut = HapiLogFactory.GetHapiLog("test");
            EntLibLogger.TraceSwitch.Level = level;

            // Act & Assert
            Assert.Multiple(() =>
            {
                Assert.That(sut.FatalEnabled, Is.EqualTo(Writes(sut.Fatal)), nameof(sut.FatalEnabled));
                Assert.That(sut.ErrorEnabled, Is.EqualTo(Writes(sut.Error)), nameof(sut.ErrorEnabled));
                Assert.That(sut.WarnEnabled, Is.EqualTo(Writes(sut.Warn)), nameof(sut.WarnEnabled));
                Assert.That(sut.InfoEnabled, Is.EqualTo(Writes(sut.Info)), nameof(sut.InfoEnabled));
                Assert.That(sut.TraceEnabled, Is.EqualTo(Writes(sut.Trace)), nameof(sut.TraceEnabled));
                Assert.That(sut.DebugEnabled, Is.EqualTo(Writes(sut.Debug)), nameof(sut.DebugEnabled));
            });
        }
        #endregion

        #region Guarded messages
        [TestCase(TraceLevel.Verbose, true)]
        [TestCase(TraceLevel.Info, false)]
        [TestCase(TraceLevel.Off, false)]
        public void TerserSet_WritesGuardedMessageOnlyWhenVerbose(TraceLevel level, bool expected)
        {
            // Arrange
            var terser = new Terser(new ADT_A01());
            EntLibLogger.TraceSwitch.Level = level;

            // Act
            terser.Set("PID-8", "F");

            // Assert
            Assert.That(output.ToString().Contains("Setting PID-8 seg: PID ind: 8 0 1 1"), Is.EqualTo(expected));
        }

        [TestCase(TraceLevel.Verbose, true)]
        [TestCase(TraceLevel.Info, false)]
        [TestCase(TraceLevel.Off, false)]
        public void Parse_WritesGuardedMessagesOnlyWhenVerbose(TraceLevel level, bool expected)
        {
            // Arrange
            const string Text = "MSH|^~\\&|A|B|C|D|20060704||ADT^A01|1|P|2.4\rEVN|\rPID|1||12345\rPV1|1\r";
            EntLibLogger.TraceSwitch.Level = level;

            // Act
            new PipeParser().Parse(Text);

            // Assert
            var written = output.ToString();
            Assert.Multiple(() =>
            {
                Assert.That(written.Contains("Found class NHapi.Model.V24.Message.ADT_A01"), Is.EqualTo(expected));
                Assert.That(written.Contains("1reps delimited by: ~"), Is.EqualTo(expected));
            });
        }
        #endregion

        #region Text from the message
        [TestCase("OBX-2", "ORU^R01", Marker)]
        [TestCase("MSH-9", Marker + "^" + Marker, "ST")]
        [TestCase("MSH-9-3", "ORU^R01^" + Marker, "ST")]
        public void Parse_UnknownClassName_IsNotLogged(string field, string type, string valueType)
        {
            // Arrange
            var text = $"MSH|^~\\&|A|B|C|D|20060704||{type}|1|P|2.4\rPID|1||12345\rOBR|1\r"
                     + $"OBX|1|{valueType}|GLU||5\r";
            EntLibLogger.TraceSwitch.Level = TraceLevel.Verbose;

            // Act
            TryParse(text);

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(output.ToString(), Does.Not.Contain(Marker), field);
                Assert.That(output.ToString(), Does.Contain(" class found in package NHapi.Model.V24."), field);
            });
        }

        [Test]
        public void GetClass_UnknownName_LogsKindAndPackageWithoutName()
        {
            // Arrange
            var factory = new DefaultModelClassFactory();
            EntLibLogger.TraceSwitch.Level = TraceLevel.Verbose;

            // Act
            factory.GetSegmentClass(Marker, "2.4");
            factory.GetTypeClass(Marker, "2.4");
            factory.GetGroupClass(Marker, "2.4");
            factory.GetMessageClass(Marker, "2.4", true);

            // Assert
            var written = output.ToString();
            Assert.Multiple(() =>
            {
                Assert.That(written, Does.Not.Contain(Marker));
                Assert.That(written, Does.Contain("No Segment class found in package NHapi.Model.V24."));
                Assert.That(written, Does.Contain("No Datatype class found in package NHapi.Model.V24."));
                Assert.That(written, Does.Contain("No Group class found in package NHapi.Model.V24."));
                Assert.That(written, Does.Contain("No Message class found in package NHapi.Model.V24."));
            });
        }

        [Test]
        public void TerserSet_NonstandardSegment_LogsItsClassWithoutItsName()
        {
            // Arrange
            var message = new ADT_A01();
            message.AddNonstandardSegment(Marker);
            var terser = new Terser(message);
            output.Length = 0;
            EntLibLogger.TraceSwitch.Level = TraceLevel.Verbose;

            // Act
            terser.Set("/.SECRET*-1", "value");

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(output.ToString(), Does.Contain("seg: GenericSegment ind: 1 0 1 1"));
                Assert.That(output.ToString(), Does.Not.Contain(Marker));
            });
        }
        #endregion

        #region Listener that throws
        [Test]
        public void GetMessageClass_ListenerThrows_IsNotIgnored()
        {
            // Arrange
            var sut = new DefaultModelClassFactory();
            var listener = new ThrowingListener();
            EntLibLogger.TraceSwitch.Level = TraceLevel.Verbose;
            Trace.Listeners.Add(listener);

            // Act & Assert
            try
            {
                Assert.That(
                    () => sut.GetMessageClass("ADT_A02", "2.4", true),
                    Throws.TypeOf<NotSupportedException>());
            }
            finally
            {
                Trace.Listeners.Remove(listener);
            }
        }
        #endregion

        private static void TryParse(string text)
        {
            try
            {
                new PipeParser().Parse(text);
            }
            catch (HL7Exception)
            {
                // Only what was logged matters here. An unknown OBX-2 is an error.
            }
        }

        private bool Writes(Action<object> write)
        {
            output.Length = 0;
            write("message");
            return output.ToString().Contains("message");
        }

#pragma warning disable SA1201
        private sealed class ThrowingListener : TraceListener
        {
            public override void Write(string message)
            {
                throw new NotSupportedException(message);
            }

            public override void WriteLine(string message)
            {
                throw new NotSupportedException(message);
            }
        }
#pragma warning restore SA1201
    }
}