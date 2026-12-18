import assert from "node:assert/strict";
import { readFileSync } from "node:fs";
import vm from "node:vm";

function control() {
    return {
        addEventListener(name, callback) { this[name] = callback; },
        style: {}, clientWidth: 200, clientHeight: 200,
        scrollLeft: 0, scrollTop: 0
    };
}
const elements = Object.fromEntries(["frame", "in", "out", "center", "scale", "controls"].map(key => ["scene-" + key, control()]));
const image = control();
elements["result-preview"] = image;
const frame = elements["scene-frame"];
const zoomIn = elements["scene-in"];
const zoomOut = elements["scene-out"];
vm.runInNewContext(readFileSync("src/DarkVessels.Web/wwwroot/js/scene-viewer.js", "utf8"), {
    document: { getElementById: id => elements[id] }
});
assert.equal(zoomOut.disabled, true);
zoomIn.click();
assert.equal(image.style.width, "200%");
assert.equal(frame.scrollLeft, 100);
zoomIn.click();
assert.equal(zoomIn.disabled, true);
frame.scrollLeft = 18;
frame.scrollTop = 42;
elements["scene-center"].click();
assert.equal(frame.scrollLeft, 300);
assert.equal(frame.scrollTop, 300);
assert.equal(image.style.width, "400%");
zoomOut.click();
zoomOut.click();
assert.equal(image.style.width, "100%");
assert.equal(zoomOut.disabled, true);
