const fs = require("fs"),
  assert = require("node:assert/strict");
const read = (p) => fs.readFileSync(__dirname + "/../web/" + p, "utf8");
for (const [page, next] of [
  ["Pass.html", "/en"],
  ["Pass.en.html", "/ru"],
  ["Pass.ru.html", "/"],
]) {
  const html = read(page);
  assert(html.includes("location.href='" + next + "'+location.hash"));
  for (const m of html.matchAll(/<script>([\s\S]*?)<\/script>/g)) new Function(m[1]);
}
const s = read("Pass.ru.html");
assert(s.includes('"/perks/ru"'));
const translate = s.slice(s.indexOf("(function localize"), s.lastIndexOf("loadBook();"));
const label = (data) => ({ nodeType: 3, data });
const first = label("Pass"),
  next = label("Tasks"),
  amount = label("Level 10");
let cb;
new Function("document", "MutationObserver", translate)(
  { body: { nodeType: 1, childNodes: [first] } },
  class {
    constructor(f) {
      cb = f;
    }
    observe() {}
  },
);
cb([{ addedNodes: [next, amount] }]);
assert.equal(first.data, "Пропуск");
assert.equal(next.data, "Задания");
assert.equal(amount.data, "Уровень 10");
console.log("RU web navigation and dynamic labels passed");
