/*
  SPDX-FileCopyrightText: nHapi contributors
  SPDX-License-Identifier: MPL-2.0
*/

namespace NHapi.Benchmarks;

using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Jobs;
using NHapi.Base.Validation;
using NHapi.Base.Validation.Implementation;
using NHapi.Model.V251.Datatype;
using NHapi.Model.V251.Message;

/// <summary>
/// Setting primitive values under <see cref="DefaultValidation"/>, which looks up the primitive
/// validation rules on every set.
/// </summary>
/// <remarks>
/// <see cref="DefaultValidation"/> binds no rule to NM and one <see cref="SizeRule"/> to ID.
/// </remarks>
[MemoryDiagnoser]
[JsonExporterAttribute.FullCompressed]
[MarkdownExporterAttribute.GitHub]
[SimpleJob(RuntimeMoniker.Net462, baseline: true)]
[SimpleJob]
public class PrimitiveValueBenchmarks
{
    private IValidationContext context;

    private NM nm;

    private ID id;

    [GlobalSetup]
    public void GlobalSetup()
    {
        this.context = new DefaultValidation();
        var message = new ADT_A01 { ValidationContext = this.context };
        this.nm = new NM(message);
        this.id = new ID(message);
    }

    [Benchmark]
    public IPrimitiveTypeRule[] GetPrimitiveRulesWithNoMatch()
    {
        return this.context.GetPrimitiveRules("2.5.1", "NM", this.nm);
    }

    [Benchmark]
    public IPrimitiveTypeRule[] GetPrimitiveRulesWithOneMatch()
    {
        return this.context.GetPrimitiveRules("2.5.1", "ID", this.id);
    }

    [Benchmark]
    public void SetNmValue()
    {
        this.nm.Value = "123.45";
    }

    [Benchmark]
    public void SetIdValue()
    {
        this.id.Value = "Y";
    }
}