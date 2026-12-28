/*
  HapiLogFactory.java

  Created on May 7, 2003 at 2:19:17 PM
*/

namespace NHapi.Base.Log
{
    using System;
    using System.Diagnostics;

    /// <summary>
    /// Factory for creating <see cref="IHapiLog"/> instances. It is a factory
    /// that delegates the discovery process to the <see cref="LogFactory"/>
    /// class and wraps the discovered <see cref="ILog"/> with a new instance of
    /// the <see cref="HapiLogImpl"/> class.
    /// </summary>
    /// <author>
    /// <a href="mailto:alexei.guevara@uhn.on.ca">Alexei Guevara</a>
    /// </author>
    /// <version>
    /// $Revision: 1.2 $ updated on $Date: 2003/05/07 20:12:36 $ by $Author: aguevara $.
    /// </version>
    public sealed class HapiLogFactory
    {
        /// <summary> Do not allow instantiation.</summary>
        private HapiLogFactory()
        {
        }

        /// <summary>
        /// Gets or sets how much nHapi logs, for the whole application. The messages go to the
        /// listeners in <see cref="Trace.Listeners"/>.
        /// </summary>
        /// <remarks>
        /// <para>
        /// This is the level of the <see cref="TraceSwitch"/> named <c>nHapi</c>. Until it's set here,
        /// it has the value from the application's configuration file, on the frameworks that read
        /// switches from it, and otherwise <see cref="TraceLevel.Off"/>. It can be changed at any time.
        /// <see cref="Trace.Refresh"/> discards a level that was set here.
        /// </para>
        /// <para>
        /// Log messages can contain text from the HL7 message, which may include patient data.
        /// </para>
        /// </remarks>
        /// <exception cref="ArgumentException">
        /// The value isn't a <see cref="TraceLevel"/>, or the configuration file has a value for the
        /// switch that isn't one.
        /// </exception>
        public static TraceLevel Level
        {
            get => EntLibLogger.TraceSwitch.Level;
            set => EntLibLogger.TraceSwitch.Level = value;
        }

        /// <summary>
        /// Convenience method to return a named HAPI logger, without the application
        /// having to care about factories.
        /// </summary>
        /// <param name="clazz">Class for which a log name will be derived.</param>
        public static IHapiLog GetHapiLog(Type clazz)
        {
            IHapiLog retVal = null;

            var log = LogFactory.GetLog(clazz);
            retVal = new HapiLogImpl(log);

            return retVal;
        }

        /// <summary>
        /// Convenience method to return a named HAPI logger, without the application
        /// having to care about factories.
        /// </summary>
        /// <param name="name">
        /// Logical name of the <see cref="ILog"/> instance to be
        /// returned (the meaning of this name is only known to the underlying
        /// logging implementation that is being wrapped).
        /// </param>
        public static IHapiLog GetHapiLog(string name)
        {
            IHapiLog retVal = null;

            var log = LogFactory.GetLog(name);
            retVal = new HapiLogImpl(log);

            return retVal;
        }
    }
}