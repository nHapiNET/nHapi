/*
  SPDX-FileCopyrightText: nHapi contributors
  SPDX-License-Identifier: MPL-2.0
*/

namespace NHapi.Benchmarks;

using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Jobs;
using NHapi.Base.Model;
using NHapi.Base.Parser;

/// <summary>
/// Baseline for parsing and encoding typical XML messages with <see cref="DefaultXMLParser"/>.
/// </summary>
/// <remarks>
/// These are the same messages as in <see cref="TypicalMessageBenchmarks"/>, so the two can be compared.
/// </remarks>
[MemoryDiagnoser]
[JsonExporterAttribute.FullCompressed]
[MarkdownExporterAttribute.GitHub]
[SimpleJob(RuntimeMoniker.Net462, baseline: true)]
[SimpleJob]
public class TypicalXmlMessageBenchmarks
{
    private readonly DefaultXMLParser parser = new();

    private IMessage adtA01;

    private IMessage oruR01;

    private string adtA01Xml;

    private string oruR01Xml;

    [GlobalSetup]
    public void GlobalSetup()
    {
        var pipeParser = new PipeParser();
        this.adtA01 = pipeParser.Parse(TypicalMessages.AdtA01);
        this.oruR01 = pipeParser.Parse(TypicalMessages.OruR01);
        this.adtA01Xml = this.parser.Encode(this.adtA01);
        this.oruR01Xml = this.parser.Encode(this.oruR01);
    }

    [Benchmark]
    public IMessage ParseAdtA01Xml()
    {
        return this.parser.Parse(this.adtA01Xml);
    }

    [Benchmark]
    public string EncodeAdtA01Xml()
    {
        return this.parser.Encode(this.adtA01);
    }

    [Benchmark]
    public IMessage ParseOruR01Xml()
    {
        return this.parser.Parse(this.oruR01Xml);
    }

    [Benchmark]
    public string EncodeOruR01Xml()
    {
        return this.parser.Encode(this.oruR01);
    }
}