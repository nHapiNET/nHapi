/*
  SPDX-FileCopyrightText: nHapi contributors
  SPDX-License-Identifier: MPL-2.0

  Turns the BenchmarkDotNet results of every shard into one before-and-after Markdown table:

    node scripts/compare-benchmarks.mjs <results folder>

  The folder has the layout of the benchmark-comparison artifact: one shard-<n> folder per shard,
  holding the shard.json that plan-benchmarks.mjs wrote and the --artifacts folder of each run.

  Each side uses the median of its runs, so that one unusually slow run doesn't decide the result.
  A shard's timings are flagged as unreliable when its control benchmark moves by more than the
  threshold, because the control exercises code that performance changes aren't expected to touch. A
  change is marked as within noise when the run means of the two sides overlap.

  Run the tests with: node --test
*/

import { readdirSync, readFileSync, realpathSync } from "node:fs";
import { join, sep } from "node:path";
import { fileURLToPath } from "node:url";

export const CONTROL = "LargeEmbeddedFileTest.LegacyParseEr7WithLargeEmbeddedFile";
const CONTROL_THRESHOLD_PERCENT = 5;
const REPORT_SUFFIX = "-report-full-compressed.json";

function readJson(path) {
  // BenchmarkDotNet can write a byte order mark, which JSON.parse rejects.
  // eslint-disable-next-line security/detect-non-literal-fs-filename -- the file was listed from the results folder
  return JSON.parse(readFileSync(path, "utf8").replace(/^\uFEFF/, ""));
}

/** Reads the plan and the reports of every shard in the results folder. */
export function readShards(root) {
  // eslint-disable-next-line security/detect-non-literal-fs-filename -- the caller chooses the results folder
  const files = readdirSync(root, { recursive: true }).sort();

  return files.filter((file) => /^shard-\d+[\\/]shard\.json$/.test(file)).map((file) => {
    const plan = readJson(join(root, file));
    const readRun = (run) => files
      .filter((name) => name.startsWith(`shard-${plan.shard}${sep}${run}${sep}`) && name.endsWith(REPORT_SUFFIX))
      .map((name) => readJson(join(root, name)));
    const readSide = (side) => plan.runs.filter((run) => run.startsWith(`${side}-`)).map(readRun);

    return { ...plan, before: readSide("base"), after: readSide("head") };
  });
}

function getRuntime(benchmark, report) {
  const explicit = /Runtime=([^,)]+)/.exec(benchmark.DisplayInfo);
  if (explicit) {
    return explicit[1];
  }

  // Jobs without an explicit runtime use the runtime of the host process.
  const host = report.HostEnvironmentInfo.RuntimeVersion;
  return /^\.NET \d+\.\d+/.exec(host)?.[0] ?? host;
}

function median(values) {
  const sorted = values.toSorted((a, b) => a - b);
  const middle = Math.floor(sorted.length / 2);
  return sorted.length % 2 === 1 ? sorted.at(middle) : (sorted.at(middle - 1) + sorted.at(middle)) / 2;
}

function getName({ FullName, Namespace }) {
  const prefix = `${Namespace}.`;
  return FullName.startsWith(prefix) ? FullName.slice(prefix.length) : FullName;
}

/** Names a benchmark as "--list flat" does, which has a dot and not a plus before a nested class. */
function getId({ FullName }) {
  return FullName.replaceAll("+", ".");
}

/** Returns NaN when the change can't be expressed as a percentage. */
function percentChange(from, to) {
  if (from === to) {
    return 0;
  }

  return from === 0 ? Number.NaN : (100 * (to - from)) / from;
}

function addResult(side, seen, benchmark, runtime) {
  // Two jobs can share a runtime, so number the repeats within a run to keep them apart.
  const name = getName(benchmark);
  const id = `${name}|${runtime}`;
  const count = (seen.get(id) ?? 0) + 1;
  seen.set(id, count);

  const key = `${id}|${count}`;
  const entry = side.get(key)
    ?? { id: getId(benchmark), name, runtime: count > 1 ? `${runtime} #${count}` : runtime, means: [], allocations: [] };
  side.set(key, entry);

  // A benchmark that failed has no statistics, and one without a memory diagnoser has no memory.
  entry.means.push(...[benchmark.Statistics?.Mean].filter(Number.isFinite));
  entry.allocations.push(...[benchmark.Memory?.BytesAllocatedPerOperation].filter(Number.isFinite));
}

function addRun(side, run) {
  const seen = new Map();

  for (const report of run) {
    report.Benchmarks.forEach((benchmark) => addResult(side, seen, benchmark, getRuntime(benchmark, report)));
  }
}

/** Combines the runs of one side into a map of benchmark key to its medians and range. */
function combineRuns(runs) {
  const side = new Map();
  runs.forEach((run) => addRun(side, run));

  for (const entry of side.values()) {
    entry.complete = entry.means.length === runs.length;
    entry.mean = median(entry.means);
    entry.allocated = median(entry.allocations);
    entry.fastest = Math.min(...entry.means);
    entry.slowest = Math.max(...entry.means);
    entry.spread = percentChange(entry.fastest, entry.slowest);
  }

  return side;
}

function formatNumber(value, digits) {
  return value.toLocaleString("en-US", { minimumFractionDigits: digits, maximumFractionDigits: digits });
}

function formatTime(nanoseconds) {
  if (nanoseconds >= 1e6) {
    return `${formatNumber(nanoseconds / 1e6, 3)} ms`;
  }

  return nanoseconds >= 1e3
    ? `${formatNumber(nanoseconds / 1e3, 2)} us`
    : `${formatNumber(nanoseconds, 2)} ns`;
}

function formatSize(bytes) {
  if (!Number.isFinite(bytes)) {
    return "-";
  }

  return bytes >= 1024 ? `${formatNumber(bytes / 1024, 2)} KB` : `${formatNumber(bytes, 0)} B`;
}

function formatPercent(value) {
  if (!Number.isFinite(value)) {
    return "n/a";
  }

  const rounded = value.toFixed(1);
  if (Number(rounded) === 0) {
    return "0.0%";
  }

  return value > 0 ? `+${rounded}%` : `${rounded}%`;
}

function describeAbsence(old, current) {
  if (!old) {
    return "new";
  }

  return current ? "failed" : "removed";
}

function rangesOverlap(old, current) {
  return old.fastest <= current.slowest && current.fastest <= old.slowest;
}

function describeChange(old, current) {
  const change = formatPercent(percentChange(old.mean, current.mean));
  return rangesOverlap(old, current) ? `${change} (within noise)` : change;
}

function compareEntry(old, current) {
  const { name, runtime } = current ?? old;
  const row = { name, runtime, old, current, label: `${name} (${runtime})` };

  if (old?.complete && current?.complete) {
    row.percent = percentChange(old.mean, current.mean);
    row.change = describeChange(old, current);
  } else {
    row.percent = Number.NaN;
    row.change = describeAbsence(old, current);
  }

  return row;
}

function formatRow({ name, runtime, shard, old, current, change }, flagged) {
  const show = (entry, format) => (entry?.complete ? format(entry) : "-");
  const spread = (entry) => (Number.isFinite(entry.spread) ? `${entry.spread.toFixed(1)}%` : "n/a");
  const cells = [
    // GitHub would hide the type arguments of a generic class as an unknown HTML tag.
    name.replaceAll("|", String.raw`\|`).replaceAll("<", "&lt;"),
    runtime,
    flagged.includes(shard) ? `${shard} (unreliable)` : shard,
    show(old, (entry) => formatTime(entry.mean)),
    show(current, (entry) => formatTime(entry.mean)),
    change,
    `${show(old, spread)} / ${show(current, spread)}`,
    show(old, (entry) => formatSize(entry.allocated)),
    show(current, (entry) => formatSize(entry.allocated)),
  ];
  return `| ${cells.join(" | ")} |`;
}

/** Compares the two sides of one shard. */
function compareShard({ shard, before, after }) {
  const old = combineRuns(before);
  const current = combineRuns(after);
  return [...new Set([...current.keys(), ...old.keys()])]
    .map((key) => ({ ...compareEntry(old.get(key), current.get(key)), shard }));
}

/** A shard that stopped early has a run without reports. */
function isComplete({ before, after }) {
  return [...before, ...after].every((run) => run.length > 0);
}

function listShards(shards) {
  return `${shards.length === 1 ? "shard" : "shards"} ${shards.join(", ")}`;
}

function controlIsUsable(rows) {
  return rows.length > 0 && rows.every((row) => Number.isFinite(row.percent));
}

function controlIsSteady(rows) {
  return rows.every((row) => Math.abs(row.percent) <= CONTROL_THRESHOLD_PERCENT);
}

/** Sorts the shards by what their control says about their timings. */
function checkControls(shards, rows) {
  const checks = shards.map(({ shard }) => {
    const controls = rows.filter((row) => row.shard === shard && row.name === CONTROL);
    return { shard, usable: controlIsUsable(controls), steady: controlIsSteady(controls) };
  });
  const select = (predicate) => checks.filter(predicate).map(({ shard }) => shard);

  return {
    unusable: select(({ usable }) => !usable),
    moved: select(({ usable, steady }) => usable && !steady),
    steady: select(({ usable, steady }) => usable && steady),
  };
}

function describeControls({ unusable, moved, steady }) {
  const threshold = `${CONTROL_THRESHOLD_PERCENT}%`;
  const describe = (shards, text) => (shards.length > 0 ? [`> ${text.replace("SHARDS", listShards(shards))}`] : []);

  return [
    unusable.length + moved.length > 0 ? "> [!WARNING]" : "> [!NOTE]",
    ...describe(moved, `Timings from SHARDS are unreliable: the control moved by more than ${threshold}.`),
    ...describe(unusable, "Timings from SHARDS are unreliable: the control has no usable result on both sides."),
    ...describe(steady, `The control moved by ${threshold} or less on SHARDS, but that says nothing about the noise in other rows.`),
  ];
}

/** Lists the benchmarks that a shard planned for one side, but that don't have a result in every run. */
function findUnmeasured(planned, runs) {
  const entries = [...combineRuns(runs).values()];
  return planned.filter((name) => {
    const cases = entries.filter(({ id }) => id === name || id.startsWith(`${name}(`));
    return cases.length === 0 || cases.some((entry) => !entry.complete);
  });
}

function findMissing(shards, complete) {
  const selected = new Set(complete.flatMap((shard) => [...shard.selected.base, ...shard.selected.head]));

  return {
    shards: Array.from({ length: shards[0].shards }, (_, index) => index + 1)
      .filter((shard) => !complete.some((other) => other.shard === shard)),
    benchmarks: [...new Set([
      ...shards.flatMap(({ benchmarks }) => benchmarks).filter((name) => !selected.has(name)),
      ...complete.flatMap(({ selected: { base, head }, before, after }) => [
        ...findUnmeasured(base, before),
        ...findUnmeasured(head, after),
      ]),
    ])],
  };
}

function listNames(names) {
  return `\`${names.join("`, `")}\``;
}

function describeMissing({ shards, benchmarks }) {
  if (shards.length + benchmarks.length === 0) {
    return [];
  }

  return [
    "> [!CAUTION]",
    "> This comparison is incomplete.",
    ...(shards.length > 0 ? [`> There are no complete results from ${listShards(shards)}.`] : []),
    ...(benchmarks.length > 0 ? [`> Missing or failed in at least one run: ${listNames(benchmarks)}.`] : []),
    "",
  ];
}

function describeNotes(shards) {
  const notes = [...new Set(shards.map(({ note }) => note))];
  return notes.length === 1
    ? notes
    : notes.map((note) => `- On ${listShards(shards.filter((shard) => shard.note === note).map(({ shard }) => shard))}: ${note}`);
}

/** Names the benchmarks that the pull request deletes, which can't run when both sides use its set. */
function describeRemoved(shards) {
  const removed = [...new Set(shards.flatMap((shard) => shard.removed))];
  return removed.length > 0 ? ["", `The PR removes these benchmarks, so they weren't measured: ${listNames(removed)}.`] : [];
}

function sortRows(rows) {
  const collator = new Intl.Collator("en", { numeric: true });
  const isOther = (row) => Number(row.name !== CONTROL);
  return rows.toSorted((a, b) => isOther(a) - isOther(b) || collator.compare(a.name, b.name));
}

function checkPlans(shards) {
  const describe = ({ shards: count, beforeSha, afterSha }) => `${count} ${beforeSha} ${afterSha}`;
  if (shards.some((shard) => describe(shard) !== describe(shards[0]))) {
    throw new Error("The shards measured different commits.");
  }
}

const READING_NOTES = [
  "The control rows come first, once for each shard. Each shard ran both sides on its own machine, so compare means",
  "within a row and not between shards. \"Run spread\" is the gap between the fastest and slowest run, before / after.",
  "\"Within noise\" means that the two sides' runs overlap. The mark isn't proof either way: a marked change can be",
  "real, and an unmarked one can be chance. .NET 10 timings have moved by up to 16.5% with no code change.",
  "Allocations are the steadier figure.",
].join(" ");

const NOTHING_TO_COMPARE = `## Benchmark comparison

> [!CAUTION]
> There is nothing to compare, because no shard has results for both sides. The logs of the shards say why.
`;

/**
 * Compares the two sides of every shard from readShards. Returns the Markdown, and whether every
 * planned benchmark has a result in every run.
 */
export function compareShards(shards) {
  checkPlans(shards);
  const complete = shards.filter(isComplete);
  const rows = sortRows(complete.flatMap(compareShard));
  if (!rows.some((row) => row.old?.complete && row.current?.complete)) {
    return { markdown: NOTHING_TO_COMPARE, isComplete: false };
  }

  const missing = findMissing(shards, complete);
  const controls = checkControls(complete, rows);
  const flagged = [...controls.moved, ...controls.unusable];
  const [{ beforeSha, afterSha, before, after }] = complete;
  const markdown = [
    "## Benchmark comparison",
    "",
    `Before: \`${beforeSha}\` (merge base). After: \`${afterSha}\` (PR head).`,
    `Each mean is the median of the run means, from ${before.length} before and ${after.length} after on the same runner.`,
    "",
    ...describeNotes(complete),
    ...describeRemoved(complete),
    "",
    ...describeMissing(missing),
    ...describeControls(controls),
    "",
    "| Benchmark | Runtime | Shard | Mean before | Mean after | Change | Run spread | Allocated before | Allocated after |",
    "|---|---|---|--:|--:|--:|--:|--:|--:|",
    ...rows.map((row) => formatRow(row, flagged)),
    "",
    READING_NOTES,
    "",
  ].join("\n");

  return { markdown, isComplete: missing.shards.length + missing.benchmarks.length === 0 };
}

/** Returns whether Node was started with the module at this URL. */
export function isMain(url) {
  // Node resolves symlinks in import.meta.url but not in argv.
  // eslint-disable-next-line security/detect-non-literal-fs-filename -- Node sets this to the script it was given
  return Boolean(process.argv[1]) && realpathSync(process.argv[1]) === fileURLToPath(url);
}

if (isMain(import.meta.url)) {
  const { markdown, isComplete: hasEverything } = compareShards(readShards(process.argv[2] ?? "."));
  process.stdout.write(markdown);
  process.exitCode = hasEverything ? 0 : 1;
}
