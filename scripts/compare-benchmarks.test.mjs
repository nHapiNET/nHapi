/*
  SPDX-FileCopyrightText: nHapi contributors
  SPDX-License-Identifier: MPL-2.0
*/

import assert from "node:assert/strict";
import { execFileSync } from "node:child_process";
import { mkdtempSync, rmdirSync, symlinkSync, unlinkSync } from "node:fs";
import { tmpdir } from "node:os";
import { join } from "node:path";
import { test } from "node:test";
import { fileURLToPath } from "node:url";
import { compareFolders, compareRuns } from "./compare-benchmarks.mjs";

const folder = (name) => fileURLToPath(new URL(`testdata/compare-benchmarks/${name}`, import.meta.url));
const CONTROL = "LargeEmbeddedFileTest.LegacyParseEr7WithLargeEmbeddedFile";

function benchmark(name, mean, { bytes = 2048, job = "DefaultJob" } = {}) {
  return {
    DisplayInfo: `${name}: ${job}`,
    Namespace: "NHapi.Benchmarks",
    FullName: `NHapi.Benchmarks.${name}`,
    Statistics: mean === null ? null : { Mean: mean },
    Memory: mean === null ? null : { BytesAllocatedPerOperation: bytes },
  };
}

function run(...benchmarks) {
  return [{
    HostEnvironmentInfo: { RuntimeVersion: ".NET 10.0.16 (10.0.16, 10.0.1626.57010)" },
    Benchmarks: benchmarks,
  }];
}

const control = (mean = 1e7) => benchmark(CONTROL, mean);

test("shows both means, the change and the allocations", () => {
  const markdown = compareRuns(
    [run(control(), benchmark("A.Parse", 2000, { bytes: 4096 }))],
    [run(control(), benchmark("A.Parse", 1500, { bytes: 512 }))],
    { beforeSha: "aaa", afterSha: "bbb", note: "A note." });

  assert.match(markdown, /Before: `aaa` \(merge base\)\. After: `bbb` \(PR head\)\./);
  assert.match(markdown, /^A note\.$/m);
  assert.ok(markdown.includes("| A.Parse | .NET 10.0 | 2.00 us | 1.50 us | -25.0% | 0.0% / 0.0% | 4.00 KB | 512 B |"));
});

test("uses the median, so one slow run does not decide the result", () => {
  const markdown = compareRuns(
    [100, 101, 102].map((mean) => run(control(), benchmark("A.Parse", mean))),
    [101, 200, 100].map((mean) => run(control(), benchmark("A.Parse", mean))));

  assert.ok(markdown.includes("| A.Parse | .NET 10.0 | 101.00 ns | 101.00 ns | 0.0% (within noise) | 2.0% / 100.0% |"));
});

test("keeps the runtimes of one benchmark apart", () => {
  const framework = { job: ".NET Framework 4.6.2(Runtime=.NET Framework 4.6.2)" };
  const markdown = compareRuns(
    [run(control(), benchmark("A.Parse", 100), benchmark("A.Parse", 300, framework))],
    [run(control(), benchmark("A.Parse", 110), benchmark("A.Parse", 300, framework))]);

  assert.match(markdown, /\| A\.Parse \| \.NET 10\.0 \| 100\.00 ns \| 110\.00 ns \| \+10\.0% \|/);
  assert.match(markdown, /\| A\.Parse \| \.NET Framework 4\.6\.2 \| 300\.00 ns \| 300\.00 ns \| 0\.0% \(within noise\) \|/);
});

test("marks benchmarks as new, removed or failed", () => {
  const markdown = compareRuns(
    [run(control(), benchmark("A.Old", 100), benchmark("A.Broken", 100)), run(control(), benchmark("A.Old", 100), benchmark("A.Broken", 100))],
    [run(control(), benchmark("A.New", 100), benchmark("A.Broken", 100)), run(control(), benchmark("A.New", 100), benchmark("A.Broken", null))]);

  assert.ok(markdown.includes("| A.New | .NET 10.0 | - | 100.00 ns | new | - / 0.0% | - | 2.00 KB |"));
  assert.ok(markdown.includes("| A.Old | .NET 10.0 | 100.00 ns | - | removed | 0.0% / - | 2.00 KB | - |"));
  assert.ok(markdown.includes("| A.Broken | .NET 10.0 | 100.00 ns | - | failed | 0.0% / - | 2.00 KB | - |"));
});

test("flags the timings when the control moves by more than 5% or is missing", () => {
  const other = benchmark("A.Parse", 100);

  assert.match(compareRuns([run(control(100))], [run(control(105))]), /\[!NOTE\]\n> The control moved by 5% or less, but .* \+5\.0%/);
  assert.match(compareRuns([run(control(100))], [run(control(106))]), /\[!WARNING\]\n> Timings are unreliable: .* \+6\.0%/);
  assert.match(compareRuns([run(control(100))], [run(control(94))]), /\[!WARNING\]\n> Timings are unreliable: .* -6\.0%/);
  assert.match(compareRuns([run(other)], [run(other)]), /\[!WARNING\]\n> The timing control has no usable result/);
});

test("does not vouch for the timings when a control result is unusable", () => {
  const framework = { job: ".NET Framework 4.6.2(Runtime=.NET Framework 4.6.2)" };
  const other = benchmark("A.Parse", 100);
  const usable = run(other, control(), benchmark(CONTROL, 100, framework));

  for (const mean of [Number.NaN, "NaN", 0, null]) {
    const markdown = compareRuns([run(other, control(), benchmark(CONTROL, mean, framework))], [usable]);
    assert.match(markdown, /\[!WARNING\]\n> The timing control has no usable result/);
    assert.doesNotMatch(markdown, /or less/);
  }
});

test("marks a change as within noise only when the runs of the two sides overlap", () => {
  const compare = (before, after) => compareRuns(
    before.map((mean) => run(control(), benchmark("A.Parse", mean))),
    after.map((mean) => run(control(), benchmark("A.Parse", mean))));

  assert.ok(compare([100, 110, 120], [120, 130, 140]).includes("| +18.2% (within noise) | 20.0% / 16.7% |"));
  assert.ok(compare([100, 110, 120], [121, 130, 140]).includes("| +18.2% | 20.0% / 15.7% |"));
  assert.ok(compare([121, 130, 140], [100, 110, 120]).includes("| -15.4% | 15.7% / 20.0% |"));
});

test("copes with results that have no memory or a zero mean", () => {
  const noMemory = benchmark("A.NoMemory", 100);
  delete noMemory.Memory;
  const markdown = compareRuns(
    [run(control(), noMemory, benchmark("A.Zero", 0), benchmark("A.FromZero", 0))],
    [run(control(), noMemory, benchmark("A.Zero", 0), benchmark("A.FromZero", 5))]);

  assert.ok(markdown.includes("| A.NoMemory | .NET 10.0 | 100.00 ns | 100.00 ns | 0.0% (within noise) | 0.0% / 0.0% | - | - |"));
  assert.ok(markdown.includes("| A.Zero | .NET 10.0 | 0.00 ns | 0.00 ns | 0.0% (within noise) |"));
  assert.ok(markdown.includes("| A.FromZero | .NET 10.0 | 0.00 ns | 5.00 ns | n/a |"));
  assert.doesNotMatch(markdown, /NaN|Infinity/);
});

test("keeps two jobs on the same runtime apart", () => {
  const twoJobs = (first, second) => run(control(), benchmark("A.Parse", first), benchmark("A.Parse", second, { job: "Job-ABC(Server=True)" }));
  const markdown = compareRuns([twoJobs(100, 200), twoJobs(100, 200)], [twoJobs(110, 200), twoJobs(110, 200)]);

  assert.ok(markdown.includes("| A.Parse | .NET 10.0 | 100.00 ns | 110.00 ns | +10.0% |"));
  assert.ok(markdown.includes("| A.Parse | .NET 10.0 #2 | 200.00 ns | 200.00 ns | 0.0% (within noise) |"));
  assert.doesNotMatch(markdown, /failed/);
});

test("fails when nothing can be compared", () => {
  assert.throws(() => compareRuns([run(benchmark("A.Old", 1))], [run(benchmark("A.New", 1))]), /No benchmark has results on both sides/);
});

test("reads reports from the artifacts folders", () => {
  assert.match(compareFolders([folder("run-1")], [folder("run-1")]), /10\.000 ms \| 10\.000 ms \| 0\.0%/);
  assert.throws(() => compareFolders([folder("no-reports")], [folder("run-1")]), /No BenchmarkDotNet JSON results/);
  assert.throws(() => compareFolders([folder("missing")], [folder("run-1")]), /ENOENT/);
});

test("runs from the command line, also through a link", (context) => {
  const args = ["--before", folder("run-1"), "--after", folder("run-1")];
  const runScript = (path) => execFileSync(process.execPath, [path, ...args], { encoding: "utf8" });
  const root = mkdtempSync(join(tmpdir(), "compare-benchmarks-"));
  const link = join(root, "scripts");

  /* eslint-disable security/detect-non-literal-fs-filename -- the paths are in the folder created above */
  // Windows allows a junction without special permissions. Other systems create a symlink here.
  symlinkSync(import.meta.dirname, link, "junction");
  context.after(() => {
    unlinkSync(link);
    rmdirSync(root);
  });
  /* eslint-enable security/detect-non-literal-fs-filename */

  assert.match(runScript(join(import.meta.dirname, "compare-benchmarks.mjs")), /^## Benchmark comparison/);
  assert.match(runScript(join(link, "compare-benchmarks.mjs")), /^## Benchmark comparison/);
});
