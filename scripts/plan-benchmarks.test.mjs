/*
  SPDX-FileCopyrightText: nHapi contributors
  SPDX-License-Identifier: MPL-2.0
*/

import assert from "node:assert/strict";
import { spawnSync } from "node:child_process";
import { devNull } from "node:os";
import { join } from "node:path";
import { test } from "node:test";
import { CONTROL } from "./compare-benchmarks.mjs";
import { parseList, planShard } from "./plan-benchmarks.mjs";

const CONTROL_NAME = `NHapi.Benchmarks.${CONTROL}`;
const names = (count) => Array.from({ length: count }, (_, index) => `NHapi.Benchmarks.A.Parse${index}`);

test("puts every benchmark in exactly one shard, and the control in all of them", () => {
  for (const count of [0, 1, 3, 4, 13, 22]) {
    const benchmarks = [...names(count), CONTROL_NAME];
    const plans = [1, 2, 3, 4].map((shard) => planShard(benchmarks, shard, 4));

    plans.forEach((plan) => assert.equal(plan[0], CONTROL_NAME));
    assert.deepEqual(plans.flatMap((plan) => plan.slice(1)).sort(), names(count).sort());
    assert.ok(Math.max(...plans.map((plan) => plan.length)) - Math.min(...plans.map((plan) => plan.length)) <= 1);
  }
});

test("rejects a shard number that would leave benchmarks out", () => {
  for (const [shard, shards] of [[0, 4], [5, 4], [Number.NaN, 4], [1, Number.NaN]]) {
    assert.throws(() => planShard(names(4), shard, shards), /There is no shard/);
  }
});

test("reads the names of both sides, in the same order every time", () => {
  assert.deepEqual(parseList("N.B.Second\r\nN.A.First\r\n\r\nN.A.First\nN.C.Third\n"), ["N.A.First", "N.B.Second", "N.C.Third"]);
});

test("rejects output that is not a list of benchmarks", () => {
  assert.throws(() => parseList("\n"), /empty/);
  assert.throws(() => parseList("N.A.First\nUnhandled exception.\n"), /Not a benchmark name: 'Unhandled exception\.'/);
});

test("prints the filters of its shard", () => {
  const script = join(import.meta.dirname, "plan-benchmarks.mjs");
  const args = ["--shard", "2", "--shards", "2", "--runs", "base-1 head-1", "--output", devNull];
  const { status, stdout } = spawnSync(process.execPath, [script, ...args], { encoding: "utf8", input: [CONTROL_NAME, ...names(3)].join("\n") });

  assert.equal(stdout, `${CONTROL_NAME}\nNHapi.Benchmarks.A.Parse1\n`);
  assert.equal(status, 0);
});
