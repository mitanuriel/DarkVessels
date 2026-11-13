import assert from "node:assert/strict";
import { readFileSync } from "node:fs";
import { resolve } from "node:path";
import vm from "node:vm";

const siteNavigationPath = resolve("src/DarkVessels.Web/wwwroot/js/site-navigation.js");
const siteNavigationScript = readFileSync(siteNavigationPath, "utf8");

function createElement({ hidden = false, attributes = {} } = {}) {
    const listeners = new Map();
    const element = {
        hidden,
        focusCalls: 0,
        addEventListener(type, listener) {
            listeners.set(type, listener);
        },
        dispatch(type, event = {}) {
            const listener = listeners.get(type);
            if (listener) {
                listener(event);
            }
        },
        focus() {
            element.focusCalls++;
        },
        getAttribute(name) {
            return attributes[name] ?? null;
        },
        setAttribute(name, value) {
            attributes[name] = String(value);
        }
    };

    return element;
}

function renderNavigation({ triggerAvailable = true, navigationAvailable = true, closeAvailable = true } = {}) {
    const trigger = triggerAvailable
        ? createElement({ attributes: { "aria-expanded": "false" } })
        : null;
    const navigation = navigationAvailable ? createElement({ hidden: true }) : null;
    const close = closeAvailable ? createElement() : null;
    const documentListeners = new Map();
    const document = {
        addEventListener(type, listener) {
            documentListeners.set(type, listener);
        },
        getElementById(id) {
            return id === "site-navigation-trigger"
                ? trigger
                : id === "site-navigation"
                    ? navigation
                    : id === "site-navigation-close"
                        ? close
                        : null;
        },
        dispatch(type, event = {}) {
            const listener = documentListeners.get(type);
            if (listener) {
                listener(event);
            }
        }
    };

    vm.runInNewContext(siteNavigationScript, { document }, { filename: siteNavigationPath });

    return { close, document, navigation, trigger };
}

{
    const { close, document, navigation, trigger } = renderNavigation();

    assert.equal(navigation.hidden, true);
    assert.equal(trigger.getAttribute("aria-expanded"), "false");

    document.dispatch("keydown", { key: "ArrowDown" });
    document.dispatch("keydown", { key: "Escape" });

    assert.equal(navigation.hidden, true);
    assert.equal(trigger.focusCalls, 0);

    trigger.dispatch("click");

    assert.equal(navigation.hidden, false);
    assert.equal(trigger.getAttribute("aria-expanded"), "true");

    let escapePrevented = false;
    document.dispatch("keydown", {
        key: "Escape",
        preventDefault() {
            escapePrevented = true;
        }
    });

    assert.equal(escapePrevented, true);
    assert.equal(navigation.hidden, true);
    assert.equal(trigger.getAttribute("aria-expanded"), "false");
    assert.equal(trigger.focusCalls, 1);

    trigger.dispatch("click");
    close.dispatch("click");

    assert.equal(navigation.hidden, true);
    assert.equal(trigger.getAttribute("aria-expanded"), "false");
    assert.equal(trigger.focusCalls, 2);
}

{
    assert.doesNotThrow(() => renderNavigation({ triggerAvailable: false }));
    assert.doesNotThrow(() => renderNavigation({ navigationAvailable: false }));
    assert.doesNotThrow(() => renderNavigation({ closeAvailable: false }));
}
