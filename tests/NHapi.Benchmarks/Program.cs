using BenchmarkDotNet.Running;
using NHapi.Benchmarks;

// With no arguments every benchmark runs, as CI expects. Otherwise the BenchmarkDotNet arguments
// are passed through, for example: --filter "*TypicalMessageBenchmarks*"
var switcherArgs = args.Length == 0 ? new[] { "--filter", "*" } : args;
BenchmarkSwitcher.FromAssembly(typeof(TypicalMessageBenchmarks).Assembly).Run(switcherArgs);