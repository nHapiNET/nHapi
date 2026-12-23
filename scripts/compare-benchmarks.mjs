/*
  SPDX-FileCopyrightText: nHapi contributors
  SPDX-License-Identifier: MPL-2.0

  Turns two sets of BenchmarkDotNet results into a before-and-after Markdown table. Each path is the
  --artifacts folder of one benchmark run:

    node scripts/compare-benchmarks.mjs --before out/base-1 --before out/base-2 \
      --after out/head-1 --after out/head-2

  Each side uses the median of its runs, so that one unusually slow run doesn't decide the result.
  Timings are flagged as unreliable when the control benchmark moves by more than the threshold,
  because the control exercises code that performance changes aren't expected to touch. A change is
  marked as within noise when the run means of the two sides overlap.

  Run the tests with: node --test
*/

import { readdirSync, readFileSync, realpathSync } from "node:fs";
import { join } from "node:path";
import { fileURLToPath } from "node:url";
import { parseArgs } from "node:util";

const CONTROL = "LargeEmbeddedFileTest.LegacyParseEr7WithLargeEmbeddedFile";
const CONTROL_THRESHOLD_PERCENT = 5;
const REPORT_SUFFIX = "-report-full-compressed.json";

/** Reads every BenchmarkDotNet JSON report in the artifacts folder of one run. */
export function readRun(folder) {
  // eslint-disable-next-line security/detect-non-literal-fs-filename -- the caller chooses the results folder
  const files = readdirSync(folder, { recursive: true }).filter((file) => file.endsWith(REPORT_SUFFIX)).sort();
  if (files.length === 0) {
    throw new Error(`No BenchmarkDotNet JSON results found in '${folder}'.`);
  }

  // BenchmarkDotNet can write a byte order mark, which JSON.parse rejects.
  // eslint-disable-next-line security/detect-non-literal-fs-filename -- the file was listed from that folder
  return files.map((file) => JSON.parse(readFileSync(join(folder, file), "utf8").replace(/^\uFEFF/, "")));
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
    ?? { name, runtime: count > 1 ? `${runtime} #${count}` : runtime, means: [], allocations: [] };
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

function describeMissing(old, current) {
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
    row.change = describeMissing(old, current);
  }

  return row;
}

function formatRow({ name, runtime, old, current, change }) {
  const show = (entry, format) => (entry?.complete ? format(entry) : "-");
  const spread = (entry) => (Number.isFinite(entry.spread) ? `${entry.spread.toFixed(1)}%` : "n/a");
  const cells = [
    name.replaceAll("|", String.raw`\|`),
    runtime,
    show(old, (entry) => formatTime(entry.mean)),
    show(current, (entry) => formatTime(entry.mean)),
    change,
    `${show(old, spread)} / ${show(current, spread)}`,
    show(old, (entry) => formatSize(entry.allocated)),
    show(current, (entry) => formatSize(entry.allocated)),
  ];
  return `| ${cells.join(" | ")} |`;
}

function describeControl(rows) {
  const controls = rows.filter((row) => row.name === CONTROL);
  if (controls.length === 0 || controls.some((row) => !Number.isFinite(row.percent))) {
    return [
      "> [!WARNING]",
      "> The timing control has no usable result on both sides, so treat the timings as unreliable.",
    ];
  }

  const moves = controls.map((row) => `${formatPercent(row.percent)} on ${row.label}`).join(", ");
  return controls.some((row) => Math.abs(row.percent) > CONTROL_THRESHOLD_PERCENT)
    ? ["> [!WARNING]", `> Timings are unreliable: the control moved by more than ${CONTROL_THRESHOLD_PERCENT}%. ${moves}.`]
    : [
      "> [!NOTE]",
      `> The control moved by ${CONTROL_THRESHOLD_PERCENT}% or less, but that says nothing about the noise in other rows. ${moves}.`,
    ];
}

const READING_NOTES = [
  "\"Run spread\" is the gap between the fastest and slowest run, before / after. \"Within noise\" means that the",
  "two sides' runs overlap. The mark isn't proof either way: a marked change can be real, and an unmarked one can",
  "be chance. .NET 10 timings have moved by up to 16.5% with no code change. Allocations are the steadier figure.",
].join(" ");

/** Compares two sides, each an array of runs from readRun, and returns the Markdown. */
export function compareRuns(beforeRuns, afterRuns, { beforeSha, afterSha, note } = {}) {
  const before = combineRuns(beforeRuns);
  const after = combineRuns(afterRuns);
  const rows = [...new Set([...after.keys(), ...before.keys()])]
    .map((key) => compareEntry(before.get(key), after.get(key)));
  if (!rows.some((row) => row.old?.complete && row.current?.complete)) {
    throw new Error("No benchmark has results on both sides.");
  }

  return [
    "## Benchmark comparison",
    "",
    `Before: \`${beforeSha}\` (merge base). After: \`${afterSha}\` (PR head).`,
    `Each mean is the median of the run means, from ${beforeRuns.length} before and ${afterRuns.length} after on this runner.`,
    "",
    ...(note ? [note, ""] : []),
    ...describeControl(rows),
    "",
    "| Benchmark | Runtime | Mean before | Mean after | Change | Run spread | Allocated before | Allocated after |",
    "|---|---|--:|--:|--:|--:|--:|--:|",
    ...rows.map(formatRow),
    "",
    READING_NOTES,
    "",
  ].join("\n");
}

/** Reads the artifacts folders of both sides and returns the Markdown. */
export function compareFolders(beforeFolders, afterFolders, options) {
  return compareRuns(beforeFolders.map(readRun), afterFolders.map(readRun), options);
}

function isMain() {
  // Node resolves symlinks in import.meta.url but not in argv.
  // eslint-disable-next-line security/detect-non-literal-fs-filename -- Node sets this to the script it was given
  return Boolean(process.argv[1]) && realpathSync(process.argv[1]) === fileURLToPath(import.meta.url);
}

if (isMain()) {
  const { values } = parseArgs({
    options: {
      before: { type: "string", multiple: true, default: [] },
      after: { type: "string", multiple: true, default: [] },
      "before-sha": { type: "string", default: "unknown" },
      "after-sha": { type: "string", default: "unknown" },
      note: { type: "string" },
    },
  });
  process.stdout.write(compareFolders(values.before, values.after, {
    beforeSha: values["before-sha"],
    afterSha: values["after-sha"],
    note: values.note,
  }));
}
