// Opens the search dialog from the keyboard: Cmd+K on macOS, Ctrl+K elsewhere. Browsers bind that chord to the
// address bar search, so it is cancelled here. External file because the content security policy forbids inline scripts.
(function () {
  "use strict";
  const mac = /Mac|iPhone|iPad/.test(navigator.platform);
  document.addEventListener("keydown", (event) => {
    const modifier = mac ? event.metaKey : event.ctrlKey;
    if (!modifier || event.altKey || event.shiftKey || event.key.toLowerCase() !== "k") {
      return;
    }
    event.preventDefault();
    if (!document.querySelector("[data-search-dialog]")) {
      document.querySelector("[data-search-trigger]")?.click();
    }
  });
})();
