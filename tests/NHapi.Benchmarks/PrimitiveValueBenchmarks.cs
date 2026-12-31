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
/// <see cref="DefaultValidation"/> binds no rule to NM, one <see cref="SizeRule"/> to ID, one
/// <see cref="TrimLeadingWhitespace"/> to ST and two rules to FT.
/// </remarks>
[MemoryDiagnoser]
[JsonExporterAttribute.FullCompressed]
[MarkdownExporterAttribute.GitHub]
[SimpleJob(RuntimeMoniker.Net462, baseline: true)]
[SimpleJob]
public class PrimitiveValueBenchmarks
{
    private const string Version = "2.5.1";

    private IValidationContext context;

    private IValidationContext manyRulesContext;

    private IValidationContext subclassContext;

    private NM nm;

    private ID id;

    private FT ft;

    private ST st;

    [GlobalSetup]
    public void GlobalSetup()
    {
        this.context = new DefaultValidation();
        var message = new ADT_A01 { ValidationContext = this.context };
        this.nm = new NM(message);
        this.id = new ID(message);
        this.ft = new FT(message);
        this.st = new ST(message);

        // Three rules for FT in one version, beside bindings for FT in other versions.
        var manyRules = new DefaultValidation();
        foreach (var version in new[] { "2.2", "2.3", "2.3.1", "2.4", "2.5", Version })
        {
            manyRules.PrimitiveRuleBindings.Add(new RuleBinding(version, "FT", new TrimLeadingWhitespace()));
        }

        this.manyRulesContext = manyRules;

        // A binding which decides for itself what it applies to, so every binding has to be checked.
        var subclassed = new DefaultValidation();
        subclassed.PrimitiveRuleBindings.Add(new CustomBinding(Version, "CX", new SizeRule(200)));
        this.subclassContext = subclassed;
    }

    [Benchmark]
    public IPrimitiveTypeRule[] GetPrimitiveRulesWithNoMatch()
    {
        return this.context.GetPrimitiveRules(Version, "NM", this.nm);
    }

    [Benchmark]
    public IPrimitiveTypeRule[] GetPrimitiveRulesWithOneMatch()
    {
        return this.context.GetPrimitiveRules(Version, "ID", this.id);
    }

    [Benchmark]
    public IPrimitiveTypeRule[] GetPrimitiveRulesWithThreeMatches()
    {
        return this.manyRulesContext.GetPrimitiveRules(Version, "FT", this.ft);
    }

    [Benchmark]
    public IPrimitiveTypeRule[] GetPrimitiveRulesWithASubclassedBinding()
    {
        return this.subclassContext.GetPrimitiveRules(Version, "NM", this.nm);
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

    [Benchmark]
    public void SetFtValue()
    {
        this.ft.Value = "text";
    }

    [Benchmark]
    public void SetStValue()
    {
        this.st.Value = "Smith";
    }

    [Benchmark]
    public void SetStValueWithLeadingWhitespace()
    {
        this.st.Value = "  Smith";
    }

    private sealed class CustomBinding : RuleBinding
    {
        public CustomBinding(string version, string scope, IRule rule)
            : base(version, scope, rule)
        {
        }
    }
}