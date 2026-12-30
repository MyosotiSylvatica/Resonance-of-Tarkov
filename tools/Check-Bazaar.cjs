// Copyright (c) 2026 Echo
// SPDX-License-Identifier: MIT
// Check the reviewed price list against the local SPT database. Never add new SKUs automatically.
const fs = require("node:fs");
const path = require("node:path");
const option = process.argv.indexOf("--game-root");
const game = option === -1 ? process.env.ROT_GAME : process.argv[option + 1];
const root = path.join(game, "SPT_Runtime", "SPT_Data");
function read(name) {
  return JSON.parse(fs.readFileSync(name, "utf8").replace(/^\uFEFF/, ""));
}
const items = read(path.join(root, "database/templates/items.json"));
const config = read(path.join(root, "configs/item.json"));
const flea = read(path.join(root, "configs/ragfair.json")).dynamic.blacklist;
const fence = read(path.join(root, "configs/trader.json")).fence;
const prices = new Map(
  read(path.join(root, "database/templates/handbook.json")).Items.map((row) => [row.Id, row.Price]),
);
const blocked = new Set([
  ...config.blacklist,
  ...config.lootableItemBlacklist,
  ...config.rewardItemBlacklist,
  ...config.bossItems,
  ...flea.custom,
]);
const loadable = new Set();
for (const item of Object.values(items)) {
  if (item._type !== "Item" || blocked.has(item._id) || !item._props?.Prefab?.path) continue;
  for (const slot of [...(item._props.Chambers || []), ...(item._props.Cartridges || [])]) {
    for (const filter of slot._props.filters || []) {
      for (const id of filter.Filter || []) loadable.add(id);
    }
  }
}
function valid(good) {
  const item = items[good.Tpl];
  const p = item?._props;
  if (!p?.Prefab?.path || !prices.get(good.Tpl) || p.QuestItem || p.Unlootable || p.IsUnsaleable)
    return false;
  if (
    /deprecated|_quest_|^test_|_dummy|_debug|_dev$|_unused|_fake|shrapnel|do_not_use|placeholder/i.test(
      [item._name, good.En, good.Zh].join(" "),
    )
  )
    return false;
  if (
    good.Group === 1 &&
    (!loadable.has(good.Tpl) || p.ammoType !== "bullet" || p.StackMaxSize <= 1)
  )
    return false;
  for (let ancestor = item; ancestor; ancestor = items[ancestor._parent]) {
    if (blocked.has(ancestor._id)) return false;
    if (!p.CanSellOnRagfair) {
      if (fence.blacklist.includes(ancestor._id)) return false;
      const limit = fence.itemCategoryRoublePriceLimit[ancestor._id];
      if (limit && prices.get(good.Tpl) > limit) return false;
    }
  }
  return p.CanSellOnRagfair || good.Group !== 1 || p.PenetrationPower <= fence.ammoMaxPenLimit;
}
const file = path.join(__dirname, "../assets/data/Bazaar.json");
const goods = read(file);
const approved = goods.filter(valid);
for (const key of ["Sku", "Tpl"]) {
  if (new Set(approved.map((g) => g[key])).size !== approved.length)
    throw Error("Duplicate " + key);
}
console.log(
  "Approved",
  approved.length,
  "of",
  goods.length,
  "including",
  approved.filter((g) => g.Group === 1).length,
  "ammo types",
);
if (approved.length !== goods.length) {
  if (!process.argv.includes("--prune"))
    throw Error("Ineligible goods. Review before running --prune.");
  fs.writeFileSync(file, JSON.stringify(approved, null, 2) + "\n");
}
