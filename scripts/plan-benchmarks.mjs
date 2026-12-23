/*
  SPDX-FileCopyrightText: nHapi contributors
  SPDX-License-Identifier: MPL-2.0

  Chooses the benchmarks for one shard of the Compare Benchmarks workflow. It reads the output of
  "--list flat" for both sides from standard input, saves the plan as JSON for compare-benchmarks.mjs,
  and prints the shard's benchmarks, one a line, to use as filters:

    node scripts/plan-benchmarks.mjs --shard 1 --shards 4 --runs "base-1 head-1" \
      --before-sha <sha> --after-sha <sha> --note <text> --output shard.json < benchmarks.txt

  Every shard works from the same list, so a new benchmark is always in exactly one shard.
*/

import { writeFileSync } from "node:fs";
import { text } from "node:stream/consumers";
import { parseArgs } from "node:util";
import { CONTROL, isMain } from "./compare-benchmarks.mjs";

/** Reads benchmark names, and rejects any line that isn't one rather than skip a benchmark. */
export function parseList(output) {
  const names = [...new Set(output.split(/\r?\n/).filter((line) => line !== ""))];
  const unexpected = names.find((name) => !/^[^\s.]+\.\S+$/.test(name));
  if (names.length === 0 || unexpected) {
    throw new Error(unexpected ? `Not a benchmark name: '${unexpected}'.` : "The list of benchmarks is empty.");
  }

  // Plain code unit order is the same on every machine, whatever its locale.
  return names.sort((a, b) => (a < b ? -1 : 1));
}

/**
 * Deals the sorted benchmarks out in turn, which spreads the slow classes between the shards. Every
 * shard also gets the control.
 */
export function planShard(benchmarks, shard, shards) {
  if (!Array.from({ length: shards }, (_, index) => index + 1).includes(shard)) {
    throw new Error(`There is no shard ${shard} of ${shards}.`);
  }

  const isControl = (name) => name.endsWith(`.${CONTROL}`);
  const others = benchmarks.filter((name) => !isControl(name));
  return [...benchmarks.filter(isControl), ...others.filter((_, index) => index % shards === shard - 1)];
}

if (isMain(import.meta.url)) {
  const string = { type: "string" };
  const { values } = parseArgs({
    options: {
      shard: string, shards: string, runs: string, "before-sha": string, "after-sha": string, note: string, output: string,
    },
  });
  const [shard, shards] = [Number(values.shard), Number(values.shards)];
  const benchmarks = parseList(await text(process.stdin));
  const planned = planShard(benchmarks, shard, shards);
  const plan = {
    shard,
    shards,
    runs: values.runs.split(" "),
    beforeSha: values["before-sha"],
    afterSha: values["after-sha"],
    note: values.note,
    benchmarks,
  };

  // eslint-disable-next-line security/detect-non-literal-fs-filename -- the caller chooses the output file
  writeFileSync(values.output, `${JSON.stringify(plan, null, 2)}\n`);
  process.stdout.write(`${planned.join("\n")}\n`);
}
