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
/// Setting a value of one data type when <see cref="DefaultValidation"/> has extra
/// bindings for another one, and what a new context or an edited list costs.
/// </summary>
[MemoryDiagnoser]
[JsonExporterAttribute.FullCompressed]
[MarkdownExporterAttribute.GitHub]
[SimpleJob(RuntimeMoniker.Net462, baseline: true)]
[SimpleJob]
public class RuleBindingCountBenchmarks
{
    private const string Version = "2.5.1";

    private ValidationContextImpl context;

    private NM nm;

    /// <summary>
    /// Gets or sets the number of bindings added for a data type the benchmarks don't use.
    /// </summary>
    [Params(0, 6, 50)]
    public int ExtraBindings { get; set; }

    [GlobalSetup]
    public void GlobalSetup()
    {
        this.context = this.CreateContext();
        this.nm = new NM(new ADT_A01 { ValidationContext = this.context });
    }

    [Benchmark]
    public void SetNmValue()
    {
        this.nm.Value = "123.45";
    }

    [Benchmark]
    public IPrimitiveTypeRule[] CreateContextAndGetPrimitiveRules()
    {
        return this.CreateContext().GetPrimitiveRules(Version, "ID", null);
    }

    [Benchmark]
    public IPrimitiveTypeRule[] EditBindingsAndGetPrimitiveRules()
    {
        // Any edit makes the next lookup index the list again, even one that puts the same item back.
        var binding = this.context.PrimitiveRuleBindings[0];
        this.context.PrimitiveRuleBindings[0] = binding;
        return this.context.GetPrimitiveRules(Version, "ID", null);
    }

    private ValidationContextImpl CreateContext()
    {
        var validation = new DefaultValidation();
        var rule = new SizeRule(200);
        for (var i = 0; i < this.ExtraBindings; i++)
        {
            validation.PrimitiveRuleBindings.Add(new RuleBinding(Version, "CX", rule));
        }

        return validation;
    }
}