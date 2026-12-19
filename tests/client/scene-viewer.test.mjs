import assert from "node:assert/strict";
import { readFileSync } from "node:fs";
import { resolve } from "node:path";
import vm from "node:vm";

function control() {
    return {
        addEventListener(name, callback) { this[name] = callback; },
        style: {}, dataset: {}, clientWidth: 200, clientHeight: 200,
        scrollLeft: 0, scrollTop: 0,
        setPointerCapture(id) { this.captured = id; },
        releasePointerCapture(id) { assert.equal(this.captured, id); this.captured = null; }
    };
}

const filename = resolve("src/DarkVessels.Web/wwwroot/js/scene-viewer.js");
const script = readFileSync(filename, "utf8");

function viewer(queued) {
    const elements = Object.fromEntries(["frame", "in", "out", "center", "reset", "scale", "controls"]
        .map(key => ["scene-" + key, control()]));
    const image = control();
    elements["result-preview"] = image;
    const frame = elements["scene-frame"];
    Object.defineProperties(frame, {
        scrollWidth: { get: () => frame.clientWidth * parseFloat(image.style.width || "100%") / 100 },
        scrollHeight: { get: () => frame.clientHeight * parseFloat(image.style.width || "100%") / 100 }
    });
    const document = control();
    document.getElementById = id => queued ? null : elements[id];
    let resized;
    class ResizeObserver {
        constructor(callback) { resized = callback; }
        observe(target) { assert.equal(target, frame); }
    }
    vm.runInNewContext(script, { document, ResizeObserver }, { filename });
    if (queued) {
        assert.equal(typeof document["order-updated"], "function");
        queued = false;
        document["order-updated"]();
    }
    assert.equal(elements["scene-controls"].hidden, false);
    return { frame, image, zoomIn: elements["scene-in"], zoomOut: elements["scene-out"],
        center: elements["scene-center"], reset: elements["scene-reset"], scale: elements["scene-scale"],
        resize(size) { frame.clientWidth = frame.clientHeight = size; resized(); } };
}

for (const queued of [true, false]) {
    const { frame, image, zoomIn, zoomOut, center, reset, scale, resize } = viewer(queued);
    assert.equal(zoomOut.disabled, true);
    assert.equal(center.disabled, true);
    assert.equal(reset.disabled, true);
    zoomIn.click();
    assert.equal(image.style.width, "200%");
    assert.equal(frame.scrollLeft, 100);
    frame.scrollLeft = 100.5;
    frame.scroll();
    assert.equal(center.disabled, true);
    assert.equal(center.disabled, true);
    assert.equal(reset.disabled, false);
    resize(160);
    assert.deepEqual([frame.scrollLeft, frame.scrollTop], [80, 80]);
    assert.equal(center.disabled, true);
    resize(200);
    zoomIn.click();
    assert.equal(zoomIn.disabled, true);
    frame.scrollLeft = 18;
    frame.scrollTop = 42;
    frame.scroll();
    assert.equal(center.disabled, false);
    center.click();
    assert.deepEqual([frame.scrollLeft, frame.scrollTop], [300, 300]);
    assert.equal(image.style.width, "400%");
    assert.equal(center.disabled, true);
    zoomOut.click();
    zoomOut.click();
    assert.equal(image.style.width, "100%");
    assert.equal(zoomOut.disabled, true);

    const down = { pointerId: 7, pointerType: "mouse", button: 0, clientX: 100, clientY: 100, preventDefault() {} };
    const move = { ...down, clientX: 70, clientY: 50 };
    frame.pointerdown(down);
    assert.ok(!frame.captured);
    zoomIn.click();
    frame.pointerdown({ ...down, pointerType: "touch" });
    frame.pointerdown({ ...down, button: 2 });
    assert.ok(!frame.captured);
    frame.pointerdown(down);
    assert.equal(frame.captured, 7);
    frame.pointermove({ ...move, pointerId: 8 });
    assert.equal(frame.scrollLeft, 100);
    frame.pointermove(move);
    assert.deepEqual([frame.scrollLeft, frame.scrollTop], [130, 150]);
    frame.scroll();
    assert.equal(center.disabled, false);
    frame.pointerup(move);
    assert.ok(!frame.captured);
    frame.pointermove(down);
    assert.equal(frame.scrollLeft, 130);
    resize(100);
    assert.ok(Math.abs(frame.scrollLeft - 65) < 0.001);
    assert.equal(frame.scrollTop, 75);
    const beforeCancel = frame.scrollLeft;
    assert.equal(center.disabled, false);
    frame.pointerdown(down);
    frame.pointercancel(down);
    frame.pointermove(move);
    assert.equal(frame.scrollLeft, beforeCancel);
    frame.pointerdown(down);
    frame.lostpointercapture({ ...down, type: "lostpointercapture" });
    frame.pointermove(move);
    assert.equal(frame.scrollTop, 75);
    zoomIn.click();
    assert.ok(Math.abs(frame.scrollLeft - 180) < 0.001);
    assert.equal(frame.scrollTop, 200);
    reset.click();
    assert.equal(scale.textContent, "1×");
    assert.deepEqual([frame.scrollLeft, frame.scrollTop], [0, 0]);
    assert.equal(image.style.width, "100%");
    assert.ok(center.disabled && reset.disabled && zoomOut.disabled && !zoomIn.disabled);
}

// Browser scroll positions may be rounded after each resize. Keep the original focus.
const resized = viewer(false);
resized.resize(492);
resized.zoomIn.click();
resized.zoomIn.click();
resized.frame.scrollLeft += 111;
resized.frame.scroll();
for (const width of [475, 421, 384, 361, 414, 441, 492, 402, 367, 364, 361, 421, 482, 489, 492]) {
    resized.resize(width);
    resized.frame.scrollLeft = Math.round(resized.frame.scrollLeft);
    resized.frame.scroll();
    const offset = resized.frame.scrollLeft - 1.5 * width;
    assert.ok(Math.abs(offset - 111 * width / 492) <= 1, "Repeated resize shifted the focus");
}
