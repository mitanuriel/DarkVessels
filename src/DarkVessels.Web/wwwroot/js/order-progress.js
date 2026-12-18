(() => {
    const status = document.getElementById("order-fulfilment-status");
    const message = document.getElementById("progress-message");
    let attempts = 0;
    async function refresh() {
        try {
            const response = await fetch(location.pathname, {
                cache: "no-store", mode: "same-origin", redirect: "manual",
                signal: AbortSignal.timeout(10000)
            });
            if (response.type === "opaqueredirect" || [401, 403, 404].includes(response.status)) {
                message.textContent = "Status unavailable. Sign in again or check My orders.";
                return;
            }
            if (!response.ok) throw new Error();
            const page = new DOMParser().parseFromString(await response.text(), "text/html");
            const state = page.getElementById("order-fulfilment-status")?.textContent.trim();
            if (["Succeeded", "Failed", "NoData"].includes(state)) {
                const result = page.getElementById("order-progress");
                if (!result) throw new Error();
                status.textContent = state;
                document.getElementById("order-progress").replaceChildren(...result.childNodes);
                document.dispatchEvent(new Event("order-updated"));
                return;
            }
            if (!["Queued", "Acquiring", "Processing"].includes(state)) throw new Error();
            status.textContent = state;
            message.textContent = state + ". Checking for updates automatically.";
        } catch {
            message.textContent = "Updates interrupted. Retrying automatically. You can also refresh status.";
        }
        if (++attempts < 120) {
            setTimeout(refresh, 3000);
        } else {
            message.textContent = "Automatic updates paused. Refresh status to check again.";
        }
    }
    if (status && message) setTimeout(refresh, 3000);
})();
