import assert from "node:assert/strict";
import { readFileSync } from "node:fs";
import vm from "node:vm";

// Run the actual Process evalscript with controlled TILE metadata, without a network.
const source = readFileSync("src/DarkVessels.Infrastructure/Providers/CopernicusDataProvider.cs", "utf8");
const script = source.split('OpticalEvalscript = """')[1].split('"""')[0]
    .replace("__PRODUCT__", '"S2B_MSIL2A_TEST"');
const context = vm.createContext({ Mosaicking: { TILE: "TILE" } });
vm.runInContext(script, context);
const scenes = { tiles: [
    { sentinel2ProductId: "S2A_MSIL2A_OTHER", date: "2024-09-16T05:43:21Z" },
    { sentinel2ProductId: "S2B_MSIL2A_TEST.SAFE", date: "2024-09-17T05:43:21Z" }
] };
const pixel = (r, g, b, mask = 1) => ({ B04: r, B03: g, B02: b, dataMask: mask });
const render = sample => [...context.evaluatePixel([pixel(0, 0.4, 0), sample], scenes)];
assert.deepEqual(render(pixel(0.4, 0, 0.2, 0)), [0, 0, 0, 0]);
const output = {};
context.updateOutputMetadata(scenes, {}, output);
assert.equal(output.userData.hasValidData, false);
assert.deepEqual(render(pixel(0, 0, 0)), [0, 0, 0, 1]);
assert.deepEqual(render(pixel(0.4, 0, 0.2)), [1, 0, 0.5, 1]);
assert.deepEqual(render(pixel(0, 0.2, 0.4)), [0, 0.5, 1, 1]);
assert.deepEqual(render(pixel(0.4, 0.4, 0.4)), [1, 1, 1, 1]);
context.updateOutputMetadata(scenes, {}, output);
assert.equal(output.userData.hasValidData, true);
assert.equal(output.userData.products.length, 1);
assert.equal(output.userData.products[0].sourceIdentifier, scenes.tiles[1].sentinel2ProductId);
