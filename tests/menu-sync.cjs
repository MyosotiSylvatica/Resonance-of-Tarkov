const fs = require("fs"),
  assert = require("assert");
async function run(file) {
  const source = fs.readFileSync(file, "utf8");
  const code = source.slice(
    source.indexOf("async function request("),
    source.indexOf("function reward("),
  );
  const actions = [],
    msg = { close() {} };
  const good = { version: 17, s: { Revision: 7, Level: 1, Perks: [] }, prices: [] };
  let broken = false;
  const fetch = async (_, o) => {
    const a = JSON.parse(o.body).Action;
    actions.push(a);
    if (a !== "snapshot" && !broken) throw Error("timeout");
    return {
      ok: true,
      json: async () => (broken ? { ...good, s: { ...good.s, Revision: 9 } } : good),
    };
  };
  const api = new Function(
    "fetch",
    "$",
    "window",
    "setTimeout",
    "render",
    `
 let data,s,season,picks,start,perks,costs,pending=false,token='',initialSeason={}
 ${code}
 return {request,revision:()=>s?.Revision}
 `,
  )(
    fetch,
    () => msg,
    {},
    (fn) => fn(),
    () => {
      if (broken) throw Error("render");
    },
  );
  await api.request();
  assert.deepEqual(actions, ["view", "snapshot"]);
  assert.equal(api.revision(), 7);
  await api.request("buy");
  assert.deepEqual(actions, ["view", "snapshot", "buy"]);
  broken = true;
  await api.request();
  assert.equal(api.revision(), 7);
  console.log(file, "read recovery, no buy replay, render rollback OK");
}
(async () => {
  for (const name of ["Pass", "Pass.en", "Pass.ru"]) await run("web/" + name + ".html");
})().catch((e) => {
  console.error(e.message);
  process.exitCode = 1;
});
