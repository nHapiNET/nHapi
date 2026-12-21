/*
  SPDX-FileCopyrightText: nHapi contributors
  SPDX-License-Identifier: MPL-2.0
*/

namespace NHapi.Benchmarks;

using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Jobs;
using NHapi.Base.Parser;

/// <summary>
/// Escaping and unescaping a single value with <see cref="Escape"/>, with and without characters to escape.
/// </summary>
[MemoryDiagnoser]
[JsonExporterAttribute.FullCompressed]
[MarkdownExporterAttribute.GitHub]
[SimpleJob(RuntimeMoniker.Net462, baseline: true)]
[SimpleJob]
public class EscapeBenchmarks
{
    private const string PlainText = "GLUCOSE 1H POST 75 G GLUCOSE PO SCNC PT SER PLAS QN";

    private const string SpecialText = "GLUCOSE^1H POST|75 G~GLUCOSE&PO\\SCNC\rPT SER PLAS QN";

    private const string EscapedText = "GLUCOSE\\S\\1H POST\\F\\75 G\\R\\GLUCOSE\\T\\PO\\E\\SCNC\\X0D\\PT SER PLAS QN";

    private readonly EncodingCharacters encodingCharacters = new('|', null);

    [Benchmark]
    public string EscapePlainText()
    {
        return Escape.EscapeText(PlainText, this.encodingCharacters);
    }

    [Benchmark]
    public string EscapeSpecialText()
    {
        return Escape.EscapeText(SpecialText, this.encodingCharacters);
    }

    [Benchmark]
    public string UnescapePlainText()
    {
        return Escape.UnescapeText(PlainText, this.encodingCharacters);
    }

    [Benchmark]
    public string UnescapeEscapedText()
    {
        return Escape.UnescapeText(EscapedText, this.encodingCharacters);
    }
}