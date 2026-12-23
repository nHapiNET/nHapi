/*
  SPDX-FileCopyrightText: nHapi contributors
  SPDX-License-Identifier: MPL-2.0
*/

import assert from "node:assert/strict";
import { spawnSync } from "node:child_process";
import { mkdtempSync, readFileSync, rmSync, writeFileSync } from "node:fs";
import { tmpdir } from "node:os";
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

test("accepts nested and generic classes", () => {
  const list = ["N.Outer.Inner.Parse", "N.Pair<Int32, String>.Parse"];
  assert.deepEqual(parseList(list.join("\n")), list);
});

test("prints the filters of its shard and saves the plan", (context) => {
  const root = mkdtempSync(join(tmpdir(), "plan-benchmarks-"));
  const file = (name) => join(root, name);
  context.after(() => rmSync(root, { recursive: true }));

  /* eslint-disable security/detect-non-literal-fs-filename -- the paths are in the folder created above */
  writeFileSync(file("base"), [CONTROL_NAME, ...names(3)].join("\n"));
  writeFileSync(file("head"), [CONTROL_NAME, ...names(4)].join("\n"));
  writeFileSync(file("original"), [CONTROL_NAME, "NHapi.Benchmarks.A.Old", ...names(3)].join("\n"));
  const { status, stdout } = spawnSync(process.execPath, [
    join(import.meta.dirname, "plan-benchmarks.mjs"), "--shard", "2", "--shards", "2", "--runs", "base-1 head-1",
    "--base", file("base"), "--head", file("head"), "--original", file("original"), "--output", file("shard.json"),
  ], { encoding: "utf8" });
  const plan = JSON.parse(readFileSync(file("shard.json"), "utf8"));
  /* eslint-enable security/detect-non-literal-fs-filename */

  assert.equal(status, 0);
  assert.equal(stdout, `${CONTROL_NAME}\nNHapi.Benchmarks.A.Parse1\nNHapi.Benchmarks.A.Parse3\n`);
  assert.deepEqual(plan.selected.base, [CONTROL_NAME, "NHapi.Benchmarks.A.Parse1"]);
  assert.deepEqual(plan.selected.head, [CONTROL_NAME, "NHapi.Benchmarks.A.Parse1", "NHapi.Benchmarks.A.Parse3"]);
  assert.deepEqual(plan.removed, ["NHapi.Benchmarks.A.Old"]);
});
