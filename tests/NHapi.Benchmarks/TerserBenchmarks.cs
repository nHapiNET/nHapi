/*
  SPDX-FileCopyrightText: nHapi contributors
  SPDX-License-Identifier: MPL-2.0
*/

namespace NHapi.Benchmarks;

using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Jobs;
using NHapi.Base.Parser;
using NHapi.Base.Util;

/// <summary>
/// Reading values from a typical ORU^R01 with <see cref="Terser"/>, which looks up each segment with
/// <see cref="SegmentFinder"/>.
/// </summary>
[MemoryDiagnoser]
[JsonExporterAttribute.FullCompressed]
[MarkdownExporterAttribute.GitHub]
[SimpleJob(RuntimeMoniker.Net462, baseline: true)]
[SimpleJob]
public class TerserBenchmarks
{
    private Terser terser;

    [GlobalSetup]
    public void GlobalSetup()
    {
        this.terser = new Terser(new PipeParser().Parse(TypicalMessages.OruR01));
    }

    [Benchmark]
    public string GetByFullPath()
    {
        return this.terser.Get("/PATIENT_RESULT/ORDER_OBSERVATION/OBSERVATION(1)/OBX-3-1");
    }

    [Benchmark]
    public string GetBySearch()
    {
        return this.terser.Get("/.OBX-3-1");
    }

    [Benchmark]
    public string GetByWildcardSearch()
    {
        return this.terser.Get("/.O?X-3-1");
    }
}