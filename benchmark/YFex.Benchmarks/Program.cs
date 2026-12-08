using BenchmarkDotNet.Configs;
using BenchmarkDotNet.Jobs;
using BenchmarkDotNet.Running;
using BenchmarkDotNet.Toolchains.InProcess.Emit;
using YFex.Benchmarks;

// The disassembly diagnoser of BenchmarkDotNet 0.15.8 fails on .NET 11 (filters 09 §3), so no machine code is shown.
IConfig config = DefaultConfig.Instance
    .AddJob(Job.Default.WithToolchain(InProcessEmitToolchain.Instance))
    .WithOptions(ConfigOptions.JoinSummary);
BenchmarkSwitcher.FromAssembly(typeof(FilterMatchesBenchmarks).Assembly).Run(args, config);
