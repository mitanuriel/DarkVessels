import assert from "node:assert/strict";
import { readFileSync } from "node:fs";
import vm from "node:vm";

const script = readFileSync("src/DarkVessels.Web/wwwroot/js/order-progress.js", "utf8");

function openOrder(responses) {
    const status = { textContent: "Queued" };
    const message = {};
    const panel = { replaceChildren: (...nodes) => { panel.nodes = nodes; } };
    const timers = [];
    let reloads = 0;
    vm.runInNewContext(script, {
        document: { getElementById: id => id === "order-progress" ? panel : id === "progress-message" ? message : status },
        location: { pathname: "/orders/one", reload: () => reloads++ },
        AbortSignal,
        DOMParser: class {
            parseFromString(text) {
                return { getElementById: () => ({ textContent: text, childNodes: [text] }) };
            }
        },
        fetch: async () => {
            const response = responses.shift();
            return { status: response, ok: typeof response === "string", text: async () => response };
        },
        setTimeout: callback => timers.push(callback)
    });
    return { status, message, panel, timers, reloads: () => reloads };
}

for (const terminal of ["Succeeded", "NoData", "Failed"]) {
    const order = openOrder([503, "Acquiring", "Processing", terminal]);
    await order.timers.shift()();
    assert.match(order.message.textContent, /interrupted/);
    for (const stage of ["Acquiring", "Processing"]) {
        assert.equal(order.timers.length, 1);
        await order.timers.shift()();
        assert.equal(order.status.textContent, stage);
    }
    await order.timers.shift()();
    assert.equal(order.reloads(), 0);
    assert.deepEqual(order.panel.nodes, [terminal]);
    assert.equal(order.status.textContent, terminal);
    assert.equal(order.timers.length, 0);
}

for (const code of [401, 403, 404]) {
    const order = openOrder([code]);
    await order.timers.shift()();
    assert.equal(order.timers.length, 0);
    assert.equal(order.reloads(), 0);
}
