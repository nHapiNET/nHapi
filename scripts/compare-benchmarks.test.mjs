/*
  SPDX-FileCopyrightText: nHapi contributors
  SPDX-License-Identifier: MPL-2.0
*/

import assert from "node:assert/strict";
import { spawnSync } from "node:child_process";
import { mkdtempSync, rmdirSync, symlinkSync, unlinkSync } from "node:fs";
import { tmpdir } from "node:os";
import { join } from "node:path";
import { test } from "node:test";
import { fileURLToPath } from "node:url";
import { compareShards, CONTROL, readShards } from "./compare-benchmarks.mjs";

const folder = (name) => fileURLToPath(new URL(`testdata/compare-benchmarks/${name}`, import.meta.url));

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

function shard(number, before, after, plan = {}) {
  return { shard: number, shards: 1, beforeSha: "aaa", afterSha: "bbb", note: "A note.", benchmarks: [], before, after, ...plan };
}

const compareRuns = (before, after) => compareShards([shard(1, before, after)]).markdown;

test("shows both means, the change and the allocations", () => {
  const markdown = compareRuns(
    [run(control(), benchmark("A.Parse", 2000, { bytes: 4096 }))],
    [run(control(), benchmark("A.Parse", 1500, { bytes: 512 }))]);

  assert.match(markdown, /Before: `aaa` \(merge base\)\. After: `bbb` \(PR head\)\./);
  assert.match(markdown, /^A note\.$/m);
  assert.ok(markdown.includes("| A.Parse | .NET 10.0 | 1 | 2.00 us | 1.50 us | -25.0% | 0.0% / 0.0% | 4.00 KB | 512 B |"));
});

test("uses the median, so one slow run does not decide the result", () => {
  const markdown = compareRuns(
    [100, 101, 102].map((mean) => run(control(), benchmark("A.Parse", mean))),
    [101, 200, 100].map((mean) => run(control(), benchmark("A.Parse", mean))));

  assert.ok(markdown.includes("| A.Parse | .NET 10.0 | 1 | 101.00 ns | 101.00 ns | 0.0% (within noise) | 2.0% / 100.0% |"));
});

test("keeps the runtimes of one benchmark apart", () => {
  const framework = { job: ".NET Framework 4.6.2(Runtime=.NET Framework 4.6.2)" };
  const markdown = compareRuns(
    [run(control(), benchmark("A.Parse", 100), benchmark("A.Parse", 300, framework))],
    [run(control(), benchmark("A.Parse", 110), benchmark("A.Parse", 300, framework))]);

  assert.match(markdown, /\| A\.Parse \| \.NET 10\.0 \| 1 \| 100\.00 ns \| 110\.00 ns \| \+10\.0% \|/);
  assert.match(markdown, /\| A\.Parse \| \.NET Framework 4\.6\.2 \| 1 \| 300\.00 ns \| 300\.00 ns \| 0\.0% \(within noise\) \|/);
});

test("marks benchmarks as new, removed or failed", () => {
  const markdown = compareRuns(
    [run(control(), benchmark("A.Old", 100), benchmark("A.Broken", 100)), run(control(), benchmark("A.Old", 100), benchmark("A.Broken", 100))],
    [run(control(), benchmark("A.New", 100), benchmark("A.Broken", 100)), run(control(), benchmark("A.New", 100), benchmark("A.Broken", null))]);

  assert.ok(markdown.includes("| A.New | .NET 10.0 | 1 | - | 100.00 ns | new | - / 0.0% | - | 2.00 KB |"));
  assert.ok(markdown.includes("| A.Old | .NET 10.0 | 1 | 100.00 ns | - | removed | 0.0% / - | 2.00 KB | - |"));
  assert.ok(markdown.includes("| A.Broken | .NET 10.0 | 1 | 100.00 ns | - | failed | 0.0% / - | 2.00 KB | - |"));
});

test("flags the timings when the control moves by more than 5% or is missing", () => {
  const other = benchmark("A.Parse", 100);

  assert.match(compareRuns([run(control(100))], [run(control(105))]), /\[!NOTE\]\n> The control moved by 5% or less on shard 1, but/);
  assert.match(compareRuns([run(control(100))], [run(control(106))]), /\[!WARNING\]\n> Timings from shard 1 are unreliable: the control moved/);
  assert.match(compareRuns([run(control(100))], [run(control(94))]), /\[!WARNING\]\n> Timings from shard 1 are unreliable: the control moved/);
  assert.match(compareRuns([run(other)], [run(other)]), /\[!WARNING\]\n> Timings from shard 1 are unreliable: the control has no usable result/);
});

test("checks the control of each shard and marks only the rows of an unreliable one", () => {
  const { markdown } = compareShards([
    shard(1, [run(control(100), benchmark("B.Parse", 100))], [run(control(101), benchmark("B.Parse", 100))], { shards: 3 }),
    shard(2, [run(control(100), benchmark("A.Parse", 100))], [run(control(120), benchmark("A.Parse", 100))], { shards: 3 }),
    shard(3, [run(control(100), benchmark("C.Parse", 100))], [run(control(100), benchmark("C.Parse", 100))], { shards: 3 }),
  ]);

  assert.match(markdown, /\[!WARNING\]\n> Timings from shard 2 are unreliable: .*\n> The control moved by 5% or less on shards 1, 3, but/);
  assert.deepEqual(markdown.match(/^\| [\w.]+ \| \.NET 10\.0 \| [^|]+/gm).map((row) => row.trim()), [
    `| ${CONTROL} | .NET 10.0 | 1`,
    `| ${CONTROL} | .NET 10.0 | 2 (unreliable)`,
    `| ${CONTROL} | .NET 10.0 | 3`,
    "| A.Parse | .NET 10.0 | 2 (unreliable)",
    "| B.Parse | .NET 10.0 | 1",
    "| C.Parse | .NET 10.0 | 3",
  ]);
});

test("says which shards and benchmarks are missing", () => {
  const benchmarks = [`NHapi.Benchmarks.${CONTROL}`, "NHapi.Benchmarks.A.Parse", "NHapi.Benchmarks.A.ParseAll", "NHapi.Benchmarks.B.Parse"];
  const results = run(control(), benchmark("A.ParseAll", 100), benchmark("B.Parse(Size: 1)", 100));
  const { markdown, isComplete } = compareShards([
    shard(1, [results], [results], { shards: 3, benchmarks }),
    shard(2, [run(benchmark("A.Parse", 100))], [[]], { shards: 3, benchmarks }),
  ]);

  assert.equal(isComplete, false);
  assert.match(markdown, /\[!CAUTION\]\n> This comparison is incomplete\.\n> There are no complete results from shards 2, 3\.\n> Not measured: `NHapi\.Benchmarks\.A\.Parse`\.\n/);
  assert.ok(markdown.includes("| B.Parse(Size: 1) | .NET 10.0 | 1 | 100.00 ns |"));
});

test("reports a planned benchmark that no shard ran", () => {
  const plan = { benchmarks: [`NHapi.Benchmarks.${CONTROL}`, "NHapi.Benchmarks.A.Parse"] };
  const { markdown, isComplete } = compareShards([shard(1, [run(control())], [run(control())], plan)]);

  assert.equal(isComplete, false);
  assert.match(markdown, /incomplete\.\n> Not measured: `NHapi\.Benchmarks\.A\.Parse`\./);
});

test("shows which shards a note applies to when they differ", () => {
  const { markdown } = compareShards(["Same.", "Other.", "Same."].map((note, index) => shard(index + 1, [run(control())], [run(control())], { shards: 3, note })));

  assert.match(markdown, /^- On shards 1, 3: Same\.\n- On shard 2: Other\.$/m);
});

test("rejects shards that measured different commits", () => {
  const results = [run(control())];
  assert.throws(() => compareShards([shard(1, results, results), shard(2, results, results, { afterSha: "ccc" })]), /different commits/);
});

test("does not vouch for the timings when a control result is unusable", () => {
  const framework = { job: ".NET Framework 4.6.2(Runtime=.NET Framework 4.6.2)" };
  const other = benchmark("A.Parse", 100);
  const usable = run(other, control(), benchmark(CONTROL, 100, framework));

  for (const mean of [Number.NaN, "NaN", 0, null]) {
    const markdown = compareRuns([run(other, control(), benchmark(CONTROL, mean, framework))], [usable]);
    assert.match(markdown, /\[!WARNING\]\n> Timings from shard 1 are unreliable: the control has no usable result/);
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

  assert.ok(markdown.includes("| A.NoMemory | .NET 10.0 | 1 | 100.00 ns | 100.00 ns | 0.0% (within noise) | 0.0% / 0.0% | - | - |"));
  assert.ok(markdown.includes("| A.Zero | .NET 10.0 | 1 | 0.00 ns | 0.00 ns | 0.0% (within noise) |"));
  assert.ok(markdown.includes("| A.FromZero | .NET 10.0 | 1 | 0.00 ns | 5.00 ns | n/a |"));
  assert.doesNotMatch(markdown, /NaN|Infinity/);
});

test("keeps two jobs on the same runtime apart", () => {
  const twoJobs = (first, second) => run(control(), benchmark("A.Parse", first), benchmark("A.Parse", second, { job: "Job-ABC(Server=True)" }));
  const markdown = compareRuns([twoJobs(100, 200), twoJobs(100, 200)], [twoJobs(110, 200), twoJobs(110, 200)]);

  assert.ok(markdown.includes("| A.Parse | .NET 10.0 | 1 | 100.00 ns | 110.00 ns | +10.0% |"));
  assert.ok(markdown.includes("| A.Parse | .NET 10.0 #2 | 1 | 200.00 ns | 200.00 ns | 0.0% (within noise) |"));
  assert.doesNotMatch(markdown, /failed/);
});

test("fails when nothing can be compared", () => {
  assert.throws(() => compareRuns([run(benchmark("A.Old", 1))], [run(benchmark("A.New", 1))]), /No benchmark has results on both sides/);
});

test("reads the results of every shard", () => {
  assert.equal(compareShards(readShards(folder("complete"))).isComplete, true);
  assert.match(compareShards(readShards(folder("complete"))).markdown, /10\.000 ms \| 10\.000 ms \| 0\.0%/);
  assert.match(compareShards(readShards(folder("incomplete"))).markdown, /from shard 2\.\n> Not measured: `NHapi\.Benchmarks\.Example\.Parse`\./);
  assert.throws(() => compareShards(readShards(folder("complete/shard-1"))), /No shard has any results/);
  assert.throws(() => readShards(folder("missing")), /ENOENT/);
});

test("runs from the command line, also through a link", (context) => {
  const runScript = (path, results) => spawnSync(process.execPath, [path, folder(results)], { encoding: "utf8" });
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

  for (const scripts of [import.meta.dirname, link]) {
    const script = join(scripts, "compare-benchmarks.mjs");
    const { status, stdout } = runScript(script, "complete");
    assert.match(stdout, /^## Benchmark comparison/);
    assert.equal(status, 0);
    assert.equal(runScript(script, "incomplete").status, 1);
  }
});
