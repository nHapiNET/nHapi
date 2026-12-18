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
/// Baseline for parsing and encoding typical pipe-delimited messages with <see cref="PipeParser"/>.
/// </summary>
[MemoryDiagnoser]
[JsonExporterAttribute.FullCompressed]
[MarkdownExporterAttribute.GitHub]
[SimpleJob(RuntimeMoniker.Net462, baseline: true)]
[SimpleJob]
public class TypicalMessageBenchmarks
{
    private readonly PipeParser parser = new();

    private IMessage adtA01;

    private IMessage oruR01;

    [GlobalSetup]
    public void GlobalSetup()
    {
        this.adtA01 = this.parser.Parse(TypicalMessages.AdtA01);
        this.oruR01 = this.parser.Parse(TypicalMessages.OruR01);
    }

    [Benchmark]
    public IMessage ParseAdtA01()
    {
        return this.parser.Parse(TypicalMessages.AdtA01);
    }

    [Benchmark]
    public string EncodeAdtA01()
    {
        return this.parser.Encode(this.adtA01);
    }

    [Benchmark]
    public IMessage ParseOruR01()
    {
        return this.parser.Parse(TypicalMessages.OruR01);
    }

    [Benchmark]
    public string EncodeOruR01()
    {
        return this.parser.Encode(this.oruR01);
    }
}