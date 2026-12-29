const fs = require("node:fs"),
  assert = require("node:assert/strict");
for (const file of ["Pass.html", "Pass.en.html", "Pass.ru.html"]) {
  const html = fs.readFileSync(__dirname + "/../web/" + file, "utf8");
  const code = html.slice(html.indexOf("function load33("), html.indexOf("function setup()"));
  const test = new Function(
    "s",
    "tab",
    "controls",
    "market",
    "costs",
    "data",
    code + ";return extra33()",
  );
  const s = {
    Level: 100,
    Summit: 25,
    SummitClaimed: 24,
    Loadouts: [[0], null, [], null, null],
    SlotCount: 3,
  };
  const calls = [];
  function render(tab) {
    calls.length = 0;
    return test(
      s,
      tab,
      (_, cmd, off) => {
        new Function(cmd);
        if (!off) calls.push(cmd);
        return "";
      },
      { boxes: ["a", "b", "c", "d", "e", "f"] },
      [1],
      {},
    );
  }
  assert.match(render(1), /LV 50/);
  assert.equal(calls.filter((c) => c.includes("loadout")).length, 3);
  assert.equal(calls.filter((c) => c.includes("load33")).length, 2);
  render(0);
  assert.deepEqual(
    calls,
    [0, 1, 2].map((i) => "request('summit',{Level:25,Choice:" + i + "})"),
  );
  s.SummitClaimed = 25;
  render(0);
  assert.equal(calls.length, 0);
  s.Summit = 100;
  render(0);
  assert.ok(calls.some((c) => c.includes("Level:30,")));
  assert.ok(calls.some((c) => c.includes("Choice:20")));
  console.log(file, "summit and preset controls passed");
}
