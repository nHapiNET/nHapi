namespace NHapi.Base.Parser
{
    using System;
    using System.Collections.Generic;

    public class ParserOptions
    {
        public ParserOptions()
        {
            AllowUnknownVersions = false;
            DefaultObx2Type = null;
            InvalidObx2Type = null;
            EscapeSubcomponentDelimiterInPrimitive = false;
            UnexpectedSegmentBehaviour = UnexpectedSegmentBehaviour.AddInline;
            NonGreedyMode = false;
            IncludeLongNameInEncodedXml = false;
            DisableWhitespaceTrimmingOnAllXmlNodes = false;
            XmlNodeNamesToDisableWhitespaceTrimming = new HashSet<string>(StringComparer.Ordinal);
            PrettyPrintEncodedXml = true;
            EscapeAllEscapeCharactersOnEncode = false;
            UseLegacyXmlGroupNames = false;
        }

        /// <summary>
        /// <para>
        /// If set to <see langword="true"/>, the parser will allow messages to parse, even if they
        /// contain a version which is not known to the parser.
        /// </para>
        /// <para>
        /// When operating in this mode, if a message arrives which an unknown version string, the
        /// parser will attempt to parse it using a <see cref="NHapi.Base.Model.GenericMessage"/> class
        /// instead of a specific nhapi structure class.
        /// </para>
        /// </summary>
        /// <remarks>The default value is <see langword="false"/>.</remarks>
        public bool AllowUnknownVersions { get; set; }

        /// <summary>
        /// If this property is set, the value provides a default datatype ("ST",
        /// "NM", etc) for an OBX segment with a missing OBX-2 value. This is useful
        /// when parsing messages from systems which do not correctly populate OBX-2.
        /// </summary>
        /// <example>
        /// <para>
        /// For example, if this property is set to "ST", and the following OBX
        /// segment is encountered:
        /// <code>
        /// OBX|||||This is a value
        /// </code>
        /// It will be parsed as though it had read:
        /// <code>
        /// OBX||ST|||This is a value
        /// </code>
        /// </para>
        /// </example>
        public string DefaultObx2Type { get; set; }

        /// <summary>
        /// If this property is set, the value provides a default datatype ("ST",
        /// "NM", etc) for an OBX segment with an invalid OBX-2 value. This is useful
        /// when parsing messages from systems which do not correctly populate OBX-2.
        /// </summary>
        /// <example>
        /// <para>
        /// For example, if this property is set to "ST", and the following OBX
        /// segment is encountered:
        /// <code>
        /// OBX||INVALID|||This is a value
        /// </code>
        /// It will be parsed as though it had read:
        /// <code>
        /// OBX||ST|||This is a value
        /// </code>
        /// </para>
        /// </example>
        public string InvalidObx2Type { get; set; }

        /// <summary>
        /// <para>
        /// If set to <see langword="true"/>, an unescaped subcomponent separator in the first component of
        /// OBX-5 is read as text when the type of the field is a primitive, such as ST, TX, FT or NM. This is
        /// useful when parsing messages from systems which do not escape ampersands, for example in web links.
        /// </para>
        /// <para>
        /// If set to <see langword="false"/>, the separator starts a new subcomponent, as the standard
        /// describes. The value of the field is then the text before the first separator.
        /// </para>
        /// <para>
        /// The separator is escaped when the message is encoded, so the message isn't written back exactly as
        /// it arrived. Other components, composite types and other fields are not affected.
        /// </para>
        /// <para>
        /// <see cref="PipeParser"/>, <see cref="LegacyPipeParser"/>, <see cref="XMLParser"/> and
        /// <see cref="LegacyXMLParser"/> use this option. <see cref="PreParser.PreParser"/> does not, and
        /// always treats the separator as a separator.
        /// </para>
        /// </summary>
        /// <example>
        /// <para>
        /// For example, if this property is set to <see langword="true"/>, and the following OBX segment is
        /// encountered:
        /// <code>
        /// OBX||ST|||https://example.org/?x=1&amp;y=2
        /// </code>
        /// It will be parsed as though it had read:
        /// <code>
        /// OBX||ST|||https://example.org/?x=1\T\y=2
        /// </code>
        /// </para>
        /// </example>
        /// <remarks>
        /// The default value is <see langword="false"/>. Only OBX-5 is affected, not every field with a
        /// primitive type.
        /// </remarks>
        public bool EscapeSubcomponentDelimiterInPrimitive { get; set; }

        /// <summary>
        /// Gets or Sets the behaviour to use when parsing a message and a nonstandard segment is found.
        /// </summary>
        /// <remarks>The default value is <see cref="Parser.UnexpectedSegmentBehaviour.AddInline"/>.</remarks>
        public UnexpectedSegmentBehaviour UnexpectedSegmentBehaviour { get; set; }

        /// <summary>
        /// If set to <see langword="true"/>, pipe parser will be put in non-greedy mode. This setting
        /// applies only to <see cref="PipeParser"/> and will have no effect on <see cref="XMLParser"/>.
        /// </summary>
        ///
        /// <remarks>
        /// <para>The default value is <see langword="false"/>.</para>
        /// <para>
        ///     In non-greedy mode, if the message structure being parsed has an ambiguous choice of where to put a segment
        ///     because there is a segment matching the current segment name in both a later position in the message, and
        ///     in an earlier position as a part of a repeating group, the earlier position will be chosen.
        /// </para>
        /// <para>
        ///     This mode is useful for example when parsing OML^O21 messages containing multiple orders.
        /// </para>
        /// </remarks>
        ///
        /// <example>
        /// <para>
        ///     This is perhaps best explained with an example. Consider the following structure:
        ///     <code>
        ///         MSH
        ///         GROUP_1 (start)
        ///         {
        ///            AAA
        ///            BBB
        ///            GROUP_2 (start)
        ///            {
        ///               AAA
        ///            }
        ///            GROUP_2 (end)
        ///         }
        ///         GROUP_1 (end)
        ///     </code>
        /// </para>
        /// <para>
        ///     For the above example, consider a message containing the following segments:
        ///     <code>
        ///         MSH
        ///         AAA
        ///         BBB
        ///         AAA
        ///     </code>
        /// </para>
        /// <para>
        ///     In this example, when the second AAA segment is encountered, there are two possible choices. It would be
        ///     placed in GROUP_2, or it could be placed in a second repetition of GROUP_1. By default it will be placed in
        ///     GROUP_2, but in non-greedy mode it will be put in a new repetition of GROUP_1.
        /// </para>
        /// </example>
        public bool NonGreedyMode { get; set; }

        /// <summary>
        /// Gets or Sets flag which allows the Description attribute 'LongName' to be added in encoded xml with counter position.
        /// </summary>
        /// <example>
        /// <code>
        /// <![CDATA[
        /// <MSH.1 LongName="Field Separator">1</MSH.1>
        /// <MSH.2 LongName="Encoding Characters">2</MSH.2>
        /// ]]>
        /// </code>
        /// </example>
        /// <remarks>The default value is <see langword="false"/>.</remarks>
        public bool IncludeLongNameInEncodedXml { get; set; }

        /// <summary>
        /// <para>
        /// If set to <see langword="true"/>, the <see cref="XMLParser"/> is configured to treat all whitespace
        /// text nodes as literal, meaning that line breaks, tabs, multiple spaces, etc. will be preserved.
        /// </para>
        /// <para>
        /// If set to <see langword="false"/>, any values passed to <see cref="XmlNodeNamesToDisableWhitespaceTrimming"/>
        /// will be superseded since all whitespace will treated as literal.
        /// </para>
        /// </summary>
        /// <remarks>The default value is <see langword="false"/>.</remarks>
        public bool DisableWhitespaceTrimmingOnAllXmlNodes { get; set; }

        /// <summary>
        /// <para>
        /// Configures the <see cref="XMLParser"/> to treat all whitespace within the given <see cref="HashSet{String}"/>
        /// as literal, meaning that line breaks, tabs, multiple spaces, etc. will be preserved.
        /// </para>
        /// </summary>
        /// <remarks>The default value is an Empty <see cref="HashSet{String}"/>.</remarks>
        public HashSet<string> XmlNodeNamesToDisableWhitespaceTrimming { get; set; }

        /// <summary>
        /// <para>
        /// If set to <see langword="true"/>, the <see cref="XMLParser"/> will attempt to pretty-print the XML
        /// they generate.
        /// </para>
        /// <para>
        /// This means the messages will look nicer to humans, but may take up slightly more space/bandwidth.
        /// </para>
        /// </summary>
        /// <remarks>The default value is <see langword="true"/>.</remarks>
        public bool PrettyPrintEncodedXml { get; set; }

        /// <summary>
        /// <para>
        /// If set to <see langword="true"/>, the <see cref="PipeParser"/> escapes every escape character
        /// in a value when encoding, so values are always treated as literal text. For example the value
        /// <c>\X41\</c> is encoded as <c>\E\X41\E\</c> and the value <c>C:\Xrays\</c> as <c>C:\E\Xrays\E\</c>.
        /// This means a value parsed from <c>\E\X41\E\</c> or <c>\E\.br\E\</c> is encoded exactly as it arrived.
        /// </para>
        /// <para>
        /// If set to <see langword="false"/>, escape sequences found in a value, such as the formatting codes
        /// <c>\.br\</c>, <c>\H\</c> and <c>\N\</c>, hexadecimal data <c>\Xhh\</c>, the character set codes
        /// <c>\C..\</c> and <c>\M..\</c>, and locally defined <c>\Z..\</c>, are passed through unescaped. This lets you write
        /// formatted text into a value, but an escaped escape sequence such as <c>\E\X41\E\</c> becomes a live
        /// <c>\X41\</c> sequence when the message is encoded again.
        /// </para>
        /// <para>
        /// When this setting is <see langword="true"/>, formatting sequences which arrived unescaped, such as
        /// <c>\.br\</c> in an FT value, are escaped on encode too, because a parsed value can't show whether a
        /// sequence was written escaped or unescaped.
        /// </para>
        /// <para>
        /// This setting applies only to <see cref="PipeParser"/>. It has no effect on parsing.
        /// </para>
        /// </summary>
        /// <remarks>
        /// The default value is <see langword="false"/>, which keeps the existing behaviour. The default is
        /// planned to change to <see langword="true"/> in a future major version.
        /// </remarks>
        public bool EscapeAllEscapeCharactersOnEncode { get; set; }

        /// <summary>
        /// <para>
        /// If set to <see langword="true"/>, the <see cref="DefaultXMLParser"/> writes groups with a name of
        /// four letters or fewer with the element names that nHapi used before 3.3.0, such as <c>GOA</c>,
        /// <c>GIV</c> and <c>MF</c>.
        /// </para>
        /// <para>
        /// If set to <see langword="false"/>, it writes the names that HL7 defines, such as
        /// <c>PGL_PC6.GOAL</c>, <c>RGV_O15.GIVE</c> and <c>MFN_M01.MF</c>.
        /// </para>
        /// <para>
        /// Use this when the XML is read by a system with nHapi before 3.3.0. Those versions only know the old
        /// names, and leave out groups with the right names without an error. Turn it off when all readers have
        /// been updated.
        /// </para>
        /// <para>
        /// This setting applies only to encoding with <see cref="DefaultXMLParser"/>, which reads both names
        /// in any case. It has no effect on <see cref="LegacyDefaultXMLParser"/>.
        /// </para>
        /// </summary>
        /// <example>
        /// <code>
        /// var options = new ParserOptions { UseLegacyXmlGroupNames = true };
        /// var xml = new DefaultXMLParser().Encode(message, options);
        /// </code>
        /// </example>
        /// <remarks>
        /// The default value is <see langword="false"/>. This setting is temporary and will be removed in 4.0.
        /// </remarks>
        public bool UseLegacyXmlGroupNames { get; set; }
    }
}