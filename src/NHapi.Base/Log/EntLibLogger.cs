namespace NHapi.Base.Log
{
    using System;
    using System.Diagnostics;

    /// <summary>
    /// Logger implementation logging to Enterprise Library Logging Block.
    /// </summary>
    internal class EntLibLogger : ILog
    {
        /// <inheritdoc />
        public bool DebugEnabled => IsEnabled(TraceLevel.Verbose);

        /// <inheritdoc />
        public bool ErrorEnabled => IsEnabled(TraceLevel.Error);

        /// <inheritdoc />
        public bool FatalEnabled => IsEnabled(TraceLevel.Error);

        /// <inheritdoc />
        public bool InfoEnabled => IsEnabled(TraceLevel.Info);

        /// <inheritdoc />
        public bool TraceEnabled => IsEnabled(TraceLevel.Info);

        /// <inheritdoc />
        public bool WarnEnabled => IsEnabled(TraceLevel.Warning);

        /// <summary>
        /// Gets the "nHapi" switch, which decides both what is written and what the
        /// <c>Enabled</c> properties report.
        /// </summary>
        internal static TraceSwitch TraceSwitch { get; } = new TraceSwitch("nHapi", "nHapi Trace Switch");

        public void Debug(object message)
        {
            Debug(message, null);
        }

        public void Debug(object message, Exception t)
        {
            // Instead of setting a category, we use the Verbose severity to indicate
            // the need for debugging.  This avoids the need to have a consumer of
            // the library setup a category in the logging configuration.
            WriteLog(message, t, TraceLevel.Verbose);
        }

        public void Error(object message)
        {
            Error(message, null);
        }

        public void Error(object message, Exception t)
        {
            WriteLog(message, t, TraceLevel.Error);
        }

        public void Fatal(object message)
        {
            Fatal(message, null);
        }

        public void Fatal(object message, Exception t)
        {
            WriteLog(message, t, TraceLevel.Error);
        }

        public void Info(object message)
        {
            Info(message, null);
        }

        public void Info(object message, Exception t)
        {
            WriteLog(message, t, TraceLevel.Info);
        }

        public void Trace(object message)
        {
            Trace(message, null);
        }

        public void Trace(object message, Exception t)
        {
            WriteLog(message, t, TraceLevel.Info);
        }

        public void Warn(object message)
        {
            Warn(message, null);
        }

        public void Warn(object message, Exception t)
        {
            WriteLog(message, t, TraceLevel.Warning);
        }

        private static bool IsEnabled(TraceLevel severity)
        {
            return TraceSwitch.Level >= severity;
        }

        private static void WriteLog(object message, Exception t, TraceLevel severity)
        {
            WriteLog(message, t, severity, null);
        }

        private static void WriteLog(object message, Exception t, TraceLevel severity, string category)
        {
            if (IsEnabled(severity))
            {
                Exception ex;
                if (message == null)
                {
                    ex = t;
                }
                else
                {
                    ex = new Exception(message.ToString(), t);
                }

                WriteTrace(ex, category);
            }
        }

        private static void WriteTrace(Exception ex, string category)
        {
            if (category == null)
            {
                System.Diagnostics.Trace.WriteLine(ex);
            }
            else
            {
                System.Diagnostics.Trace.WriteLine(ex, category);
            }
        }
    }
}