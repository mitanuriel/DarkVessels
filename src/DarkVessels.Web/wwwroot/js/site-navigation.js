(() => {
    "use strict";

    const trigger = document.getElementById("site-navigation-trigger");
    const navigation = document.getElementById("site-navigation");
    const closeButton = document.getElementById("site-navigation-close");

    if (!trigger || !navigation) {
        return;
    }

    const setNavigationOpen = (isOpen, shouldRestoreFocus) => {
        navigation.hidden = !isOpen;
        trigger.setAttribute("aria-expanded", String(isOpen));

        if (isOpen) {
            closeButton?.focus();
        } else if (shouldRestoreFocus) {
            trigger.focus();
        }
    };

    if (closeButton) {
        closeButton.hidden = false;
        closeButton.addEventListener("click", () => setNavigationOpen(false, true));
    }

    trigger.addEventListener("click", () => setNavigationOpen(navigation.hidden, false));

    document.addEventListener("keydown", event => {
        if (event.key !== "Escape" || navigation.hidden) {
            return;
        }

        event.preventDefault?.();
        setNavigationOpen(false, true);
    });
})();
