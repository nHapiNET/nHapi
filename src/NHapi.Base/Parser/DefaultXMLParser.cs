namespace NHapi.Base.Parser
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Text;
    using System.Xml;

    using NHapi.Base.Log;
    using NHapi.Base.Model;

    /// <summary>
    /// A default XMLParser. This class assigns segment elements (in an XML-encoded message)
    /// to Segment objects (in a Message object) using the name of a segment and the names
    /// of any groups in which the segment is nested. The names of group classes must correspond
    /// to the names of group elements (they must be identical except that a dot in the element
    /// name, following the message name, is replaced with an underscore, in order to constitute a
    /// valid class name).
    /// </summary>
    /// <remarks>
    /// At the time of writing, the group names in the XML spec are changing. Many of the group
    /// names have been automatically generated based on the group contents. However, these automatic
    /// names are gradually being replaced with manually assigned names. This process is expected to
    /// be complete by November 2002. As a result, mismatches are likely. Messages could be
    /// transformed prior to parsing (using XSLT) as a work-around. Alternatively the group class names
    /// could be changed to reflect updates in the XML spec.  Ultimately, HAPI group classes will be
    /// changed to correspond with the official group names, once these are all assigned.
    /// </remarks>
    /// <author>Bryan Tripp.</author>
    public class DefaultXMLParser : XMLParser
    {
        private static readonly IHapiLog Log = HapiLogFactory.GetHapiLog(typeof(DefaultXMLParser));

        private static readonly HashSet<string> ForceGroupNames = new HashSet<string> { "DIET", "GIVE", "GOAL", "MF", "QBP" };

        /// <summary>Creates a new instance of DefaultXMLParser. </summary>
        public DefaultXMLParser()
        {
        }

        /// <summary>Creates a new instance of DefaultXMLParser. </summary>
        public DefaultXMLParser(IModelClassFactory modelClassFactory)
            : base(modelClassFactory)
        {
        }

        /// <summary>Test harness. </summary>
        [STAThread]
        public static new void Main(string[] args)
        {
            if (args.Length != 1)
            {
                Console.Out.WriteLine("Usage: DefaultXMLParser pipe_encoded_file");
                Environment.Exit(1);
            }

            // read and parse message from file
            try
            {
                var messageFile = new FileInfo(args[0]);
                var fileLength = SupportClass.FileLength(messageFile);
                var r = new StreamReader(messageFile.FullName, Encoding.Default);
                var buffer = new char[fileLength];
                Console.Out.WriteLine(
                    $"Reading message file ... {r.Read(buffer, 0, buffer.Length)} of {fileLength} chars");
                r.Close();
                var messString = Convert.ToString(buffer);

                ParserBase inParser;
                ParserBase outParser;
                var pipeParser = new PipeParser();
                XMLParser xmlParser = new DefaultXMLParser();
                Console.Out.WriteLine($"Encoding: {pipeParser.GetEncoding(messString)}");

                if (EncodingDetector.IsEr7Encoded(messString))
                {
                    inParser = pipeParser;
                    outParser = xmlParser;
                }
                else if (EncodingDetector.IsXmlEncoded(messString))
                {
                    inParser = xmlParser;
                    outParser = pipeParser;
                }
                else
                {
                    throw new HL7Exception("Message encoding is not recognized");
                }

                var mess = inParser.Parse(messString);
                Console.Out.WriteLine($"Got message of type {mess.GetType().FullName}");

                var otherEncoding = outParser.Encode(mess);
                Console.Out.WriteLine(otherEncoding);
            }
            catch (Exception e)
            {
                SupportClass.WriteStackTrace(e, Console.Error);
            }
        }

        /// <inheritdoc/>
        public override XmlDocument EncodeDocument(IMessage source, ParserOptions parserOptions)
        {
            parserOptions ??= DefaultParserOptions;

            var messageClassName = source.GetType().FullName;
            var messageName = messageClassName!.Substring(messageClassName.LastIndexOf('.') + 1);

            if (source is GenericMessage)
            {
                messageName = messageName.Replace("+", string.Empty);
            }

            XmlDocument doc;
            try
            {
                doc = new XmlDocument();
                var root = doc.CreateElement(messageName, NameSpace);
                doc.AppendChild(root);
            }
            catch (Exception e)
            {
                throw new HL7Exception(
                    $"Can't create XML document - {e.GetType().FullName}",
                    ErrorCode.APPLICATION_INTERNAL_ERROR,
                    e);
            }

            Encode(source, doc.DocumentElement, parserOptions);
            return doc;
        }

        /// <inheritdoc/>
        public override IMessage ParseDocument(XmlDocument xmlMessage, string version, ParserOptions parserOptions)
        {
            if (xmlMessage is null)
            {
                throw new ArgumentNullException(nameof(xmlMessage));
            }

            parserOptions ??= DefaultParserOptions;

            AssertNamespaceUri(xmlMessage.DocumentElement!.NamespaceURI);

            var messageName = xmlMessage.DocumentElement!.LocalName;
            var message = InstantiateMessage(messageName, version, true);
            Parse(message, xmlMessage.DocumentElement, parserOptions);
            return message;
        }

        // TODO: should this be public?
        // https://github.com/nHapiNET/nHapi/issues/399
        /// <inheritdoc />
        public override void Parse(IMessage message, string @string, ParserOptions parserOptions)
        {
            parserOptions ??= DefaultParserOptions;

            try
            {
                var xmlDocument = new XmlDocument();
                xmlDocument.Load(new StringReader(@string));

                Parse(message, xmlDocument.DocumentElement, parserOptions);
            }
            catch (XmlException e)
            {
                throw new HL7Exception("XmlException parsing XML", ErrorCode.APPLICATION_INTERNAL_ERROR, e);
            }
        }

        /// <summary>
        /// Given the name of a message and a Group class, returns the corresponding group element name in an
        /// XML-encoded message. This is the message name and group name separated by a dot. For example,
        /// ADT_A01.INSURANCE.
        /// <para>
        /// If it looks like a segment name (ie: has 3 characters), no change is made.
        /// </para>
        /// </summary>
        /// <remarks>
        /// A name alone doesn't always say whether it belongs to a group or a segment. PSG is both in EHC_E02,
        /// and is treated as a segment here. The parser itself uses the kind of structure, not this method.
        /// </remarks>
        protected internal static string MakeGroupElementName(string messageName, string className)
        {
            string ret;

            if (className.Length > 4 || ForceGroupNames.Contains(className))
            {
                var elementName = new StringBuilder();
                elementName.Append(messageName);
                elementName.Append('.');
                elementName.Append(className);
                ret = elementName.ToString();
            }
            else if (className.Length == 4)
            {
                ret = className.Substring(0, 3 - 0);
            }
            else
            {
                ret = className;
            }

            return ret;
        }

        /// <summary>
        /// Returns the element name of a group (message name, dot, group name) or of a segment (its three
        /// letter name, without the number that later occurrences have in the model, so PID for PID2).
        /// </summary>
        private static string GetElementName(string messageName, string name, bool isGroup)
        {
            if (isGroup)
            {
                return $"{messageName}.{name}";
            }

            if (name.Length <= 3)
            {
                return name;
            }

            for (var i = 3; i < name.Length; i++)
            {
                if (!char.IsDigit(name[i]))
                {
                    return MakeGroupElementName(messageName, name);
                }
            }

            return name.Substring(0, 3);
        }

        /// <summary>
        /// Returns the element name that earlier versions wrote for a group with a name of four letters or
        /// fewer (GOA for GOAL), or null if the group has a longer name.
        /// </summary>
        private static string GetShortGroupElementName(string groupName)
        {
            if (groupName.Length > 4)
            {
                return null;
            }

            return groupName.Length == 4 ? groupName.Substring(0, 3) : groupName;
        }

        /// <summary>
        /// Returns the element name to write for a group. This is the name that earlier versions wrote if
        /// <see cref="ParserOptions.UseLegacyXmlGroupNames"/> is set.
        /// </summary>
        private static string GetGroupElementNameToWrite(string messageName, string groupName, ParserOptions parserOptions)
        {
            // earlier versions already wrote the right name for DIET
            var shortName = parserOptions.UseLegacyXmlGroupNames && !groupName.Equals("DIET", StringComparison.Ordinal)
                ? GetShortGroupElementName(groupName)
                : null;

            return shortName ?? GetElementName(messageName, groupName, true);
        }

        /// <summary>
        /// Is <paramref name="elementName"/> the short element name of one of the groups in
        /// <paramref name="groupObject"/>?
        /// </summary>
        private static bool IsShortGroupElementName(IGroup groupObject, string elementName)
        {
            foreach (var name in groupObject.Names)
            {
                if (elementName.Equals(GetShortGroupElementName(name), StringComparison.Ordinal)
                    && groupObject.IsGroup(name))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Does the element contain fields (GIV.1 in GIV)? If so it's a segment, and not a group that has
        /// the same short name.
        /// </summary>
        private static bool ContainsFields(XmlNode element)
        {
            var elementName = element.LocalName;
            for (var child = element.FirstChild; child != null; child = child.NextSibling)
            {
                if (child.NodeType == XmlNodeType.Element)
                {
                    var childName = child.LocalName;
                    return childName.Length > elementName.Length
                        && childName[elementName.Length] == '.'
                        && childName.StartsWith(elementName, StringComparison.Ordinal);
                }
            }

            return false;
        }

        /// <summary> Populates the given group object with data from the given group element, ignoring
        /// any unrecognized nodes.
        /// </summary>
        private void Parse(IGroup groupObject, XmlElement groupElement, ParserOptions parserOptions)
        {
            var childNames = groupObject.Names;
            var messageName = groupObject.Message.GetStructureName();

            var allChildNodes = groupElement.ChildNodes;
            var unparsedElementList = new List<string>();
            for (var i = 0; i < allChildNodes.Count; i++)
            {
                var node = allChildNodes[i];
                var name = node.LocalName;
                if (node.NodeType == XmlNodeType.Element && !unparsedElementList.Contains(name))
                {
                    AssertNamespaceUri(node.NamespaceURI);
                    unparsedElementList.Add(name);
                }
            }

            // we're not too fussy about order here (all occurrences get parsed as repetitions) ...
            foreach (var nextChildName in childNames)
            {
                var childName = nextChildName;
                if (groupObject.IsGroup(nextChildName))
                {
                    childName = GetElementName(messageName, nextChildName, true);
                }

                unparsedElementList.Remove(childName);

                // 4 char segment names are second occurrences of a segment within a single message
                // structure. e.g. the second PID segment in an A17 patient swap message is known
                // to nhapi's code representation as PID2
                if (nextChildName.Length == 4 && char.IsDigit(nextChildName[3]))
                {
                    Log.Trace($"Skipping rep segment: {nextChildName}");
                }
                else
                {
                    ParseReps(groupElement, groupObject, messageName, nextChildName, nextChildName, parserOptions);
                }
            }

            foreach (var segmentName in unparsedElementList)
            {
                if (IsShortGroupElementName(groupObject, segmentName)
                    && GetSegmentElements(groupElement, groupObject, segmentName).Count == 0)
                {
                    // these were all groups, and have been parsed
                    continue;
                }

                var segmentIndexName = groupObject.AddNonstandardSegment(segmentName);
                ParseReps(groupElement, groupObject, messageName, segmentName, segmentIndexName, parserOptions);
            }
        }

        /// <summary>
        /// Copies data from a <see cref="IGroup"/> object into the corresponding <paramref name="groupElement"/>,
        /// creating any necessary child nodes.
        /// </summary>
        /// <param name="groupObject">The <see cref="IGroup"/> to encode.</param>
        /// <param name="groupElement">The <see cref="XmlElement"/> to encode into.</param>
        /// <param name="parserOptions">Contains configuration that will be applied when encoding.</param>
        /// <exception cref="HL7Exception">If unable to encode <paramref name="groupObject"/>.</exception>
        private void Encode(IGroup groupObject, XmlElement groupElement, ParserOptions parserOptions)
        {
            var childNames = groupObject.Names;
            var messageName = groupObject.Message.GetStructureName();

            try
            {
                foreach (var name in childNames)
                {
                    var reps = groupObject.GetAll(name);
                    foreach (var rep in reps)
                    {
                        var elementName = rep is IGroup
                            ? GetGroupElementNameToWrite(messageName, name, parserOptions)
                            : GetElementName(messageName, name, false);
                        var childElement =
                            groupElement.OwnerDocument!.CreateElement(elementName, NameSpace);

                        groupElement.AppendChild(childElement);

                        if (rep is IGroup group)
                        {
                            Encode(group, childElement, parserOptions);
                        }
                        else if (rep is ISegment segment)
                        {
                            Encode(segment, childElement, parserOptions);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                throw new HL7Exception(
                    "Can't encode group " + groupObject.GetType().FullName,
                    ErrorCode.APPLICATION_INTERNAL_ERROR,
                    ex);
            }
        }

        // param childIndexName may have an integer on the end if >1 sibling with same name (e.g. NTE2)
        private void ParseReps(
            XmlElement groupElement,
            IGroup groupObject,
            string messageName,
            string childName,
            string childIndexName,
            ParserOptions parserOptions)
        {
            var isGroup = groupObject.IsGroup(childIndexName);

            // a segment name of more than four characters (ZZZ10) isn't a valid element name, so it must not be
            // read from the elements of the segment that it's a later occurrence of (ZZZ)
            var elementName = isGroup || childName.Length <= 4
                ? GetElementName(messageName, childName, isGroup)
                : MakeGroupElementName(messageName, childName);
            var reps = isGroup
                ? GetGroupElements(groupElement, elementName, GetShortGroupElementName(childName))
                : GetSegmentElements(groupElement, groupObject, elementName);
            Log.Debug($"# of elements matching {elementName}: {reps.Count}");

            if (groupObject.IsRepeating(childIndexName))
            {
                for (var i = 0; i < reps.Count; i++)
                {
                    ParseRep(reps[i], groupObject.GetStructure(childIndexName, i), parserOptions);
                }
            }
            else
            {
                if (reps.Count > 0)
                {
                    ParseRep(reps[0], groupObject.GetStructure(childIndexName, 0), parserOptions);
                }

                if (reps.Count > 1)
                {
                    string newIndexName;
                    var i = 1;
                    try
                    {
                        for (i = 1; i < reps.Count; i++)
                        {
                            newIndexName = childName + (i + 1);
                            var structure = groupObject.GetStructure(newIndexName);
                            ParseRep(reps[i], structure, parserOptions);
                        }
                    }
                    catch (Exception ex)
                    {
                        Log.Info("Issue Parsing", ex);
                        newIndexName = groupObject.AddNonstandardSegment(childName);
                        for (var j = i; j < reps.Count; j++)
                        {
                            ParseRep(reps[i], groupObject.GetStructure(newIndexName, j - i), parserOptions);
                        }
                    }
                }
            }
        }

        private void ParseRep(XmlElement theElem, IStructure theObj, ParserOptions parserOptions)
        {
            if (theObj is IGroup group)
            {
                Parse(group, theElem, parserOptions);
            }
            else if (theObj is ISegment segment)
            {
                Parse(segment, theElem, parserOptions);
            }

            Log.Debug("Parsed element: " + theElem.Name);
        }

        // includes direct children only, with either name, in document order
        private IList<XmlElement> GetGroupElements(XmlElement theElement, string theName, string theShortName)
        {
            return GetChildElements(
                theElement,
                child => child.LocalName.Equals(theName, StringComparison.Ordinal)
                    || (theShortName != null
                        && child.LocalName.Equals(theShortName, StringComparison.Ordinal)
                        && !ContainsFields(child)));
        }

        // includes direct children only, without the groups that have the same short name
        private IList<XmlElement> GetSegmentElements(XmlElement theElement, IGroup groupObject, string theName)
        {
            return GetChildElements(
                theElement,
                child => child.LocalName.Equals(theName, StringComparison.Ordinal)
                    && (ContainsFields(child) || !IsShortGroupElementName(groupObject, theName)));
        }

        private IList<XmlElement> GetChildElements(XmlElement theElement, Predicate<XmlNode> matches)
        {
            var result = new List<XmlElement>(10);
            var children = theElement.ChildNodes;

            for (var i = 0; i < children.Count; i++)
            {
                var child = children[i];
                if (child.NodeType != XmlNodeType.Element || !matches(child))
                {
                    continue;
                }

                AssertNamespaceUri(child.NamespaceURI);
                result.Add((XmlElement)child);
            }

            return result;
        }
    }
}