(function () {
  function segment(node) {
    const element = node.nodeType === Node.ELEMENT_NODE ? node : node.parentElement;
    if (!element || element.closest("[data-annotation-extra]")) {
      return null;
    }

    const holder = element.closest("[data-block-index]");
    if (!holder) {
      return null;
    }

    const block = Number(holder.getAttribute("data-block-index"));
    const start = Number(holder.getAttribute("data-seg-start"));
    const end = Number(holder.getAttribute("data-seg-end"));
    if (!Number.isInteger(block) || !Number.isInteger(start) || !Number.isInteger(end)) {
      return null;
    }

    return { holder, block, start };
  }

  function localOffset(holder, container, offset) {
    const range = holder.ownerDocument.createRange();
    range.setStart(holder, 0);
    range.setEnd(container, offset);
    return sourceText(range).length;
  }

  function sourceText(range) {
    const fragment = range.cloneContents();
    fragment.querySelectorAll("[data-annotation-extra]").forEach((element) => element.remove());
    return fragment.textContent ?? "";
  }

  function elementOf(node) {
    return node.nodeType === Node.ELEMENT_NODE ? node : node.parentElement;
  }

  function blockIndexes(element) {
    return new Set([...(element?.querySelectorAll("[data-block-index]") ?? [])]
      .filter((holder) => !holder.closest("[data-annotation-extra]"))
      .map((holder) => holder.getAttribute("data-block-index")));
  }

  // The block a range starts in, and how to move a start that is not on source text.
  // A start on an extra inside a holder: when the holder hides source (a citation number, a caption label) the
  // range starts at the holder, so the marker is quoted; otherwise (suggested text) it starts right after the extra.
  // A start on the block element itself, or on a label beside a block's holders (a reference number), starts at the
  // first holder, and counts only when every holder there shares one block.
  function startOf(range) {
    const start = segment(range.startContainer);
    if (start) {
      return { block: start.block, move: () => {} };
    }

    const element = elementOf(range.startContainer);
    const extra = element?.closest("[data-annotation-extra]");
    const holder = extra?.parentElement?.closest("[data-block-index]");
    if (holder) {
      const owner = segment(holder);
      if (!owner) {
        return null;
      }

      const standsIn = holder.querySelector("[data-hidden-source]") !== null;
      if (!standsIn && extra.contains(range.endContainer)) {
        return null;
      }

      return { block: owner.block, move: (result) => standsIn ? result.setStart(holder, 0) : result.setStartAfter(extra) };
    }

    let scope = extra ? extra.parentElement : element;
    while (extra && scope && blockIndexes(scope).size === 0) {
      scope = scope.parentElement;
    }

    const indexes = blockIndexes(scope);
    if (indexes.size !== 1) {
      return null;
    }

    return { block: Number([...indexes][0]), move: (result, own) => result.setStart(own[0], 0) };
  }

  // A triple click ends at the start of the next block, and a drag past the line end lands on the block
  // element itself. Keep the part of the range that lies in the block where the selection starts.
  function trimmed(range) {
    const start = startOf(range);
    if (!start) {
      return null;
    }

    const block = start.block;
    const own = [...document.querySelectorAll("[data-block-index]")]
      .filter((holder) => range.intersectsNode(holder) && !holder.closest("[data-annotation-extra]"))
      .filter((holder) => Number(holder.getAttribute("data-block-index")) === block);
    if (own.length === 0) {
      return null;
    }

    const result = range.cloneRange();
    start.move(result, own);

    if (segment(range.endContainer)?.block !== block) {
      const last = own[own.length - 1];
      result.setEnd(last, last.childNodes.length);
    }

    return result;
  }

  function read() {
    const selection = window.getSelection();
    if (!selection || selection.rangeCount === 0 || selection.isCollapsed) {
      return null;
    }

    const range = trimmed(selection.getRangeAt(0));
    if (!range) {
      return null;
    }

    const startSegment = segment(range.startContainer);
    const endSegment = segment(range.endContainer);
    if (!startSegment || !endSegment || startSegment.block !== endSegment.block) {
      return null;
    }

    const text = sourceText(range);
    if (!text) {
      return null;
    }

    const rect = range.getBoundingClientRect();
    return {
      blockOrdinal: startSegment.block,
      start: startSegment.start + localOffset(startSegment.holder, range.startContainer, range.startOffset),
      end: endSegment.start + localOffset(endSegment.holder, range.endContainer, range.endOffset),
      text: text,
      box: { top: rect.top, left: rect.left, bottom: rect.bottom, width: rect.width }
    };
  }

  function place(element) {
    const top = element.getAttribute("data-top");
    const left = element.getAttribute("data-left");
    if (top === null || left === null) {
      return;
    }

    const rect = element.getBoundingClientRect();
    element.style.top = Math.max(8, Math.min(Number(top), window.innerHeight - rect.height - 8)) + "px";
    element.style.left = Math.max(8, Math.min(Number(left), document.documentElement.clientWidth - rect.width - 8)) + "px";
  }

  function renderDiagrams() {
    window.annotateDiagrams.render();
  }

  const desktopPanels = window.matchMedia("(min-width: 1100px)");

  function initializePanels() {
    document.querySelectorAll("[data-side-panel]").forEach((panel) => {
      if (desktopPanels.matches) {
        if (panel.matches(":popover-open")) panel.hidePopover();
        panel.removeAttribute("popover");
        panel.setAttribute("role", "region");
      } else {
        panel.setAttribute("popover", "auto");
        panel.setAttribute("role", "dialog");
      }
      document.querySelectorAll(`[data-panel-trigger="${panel.dataset.sidePanel}"]`).forEach((button) => {
        button.setAttribute("aria-expanded", String(expanded(panel, button)));
      });
    });
  }

  // At 1100px and up a desktop toggle shows or collapses the panel column; below it every trigger opens a flyout.
  function expanded(panel, button) {
    if (desktopPanels.matches && button.hasAttribute("data-desktop-toggle")) {
      return !panel.closest('[data-panels="collapsed"]');
    }
    return panel.matches(":popover-open");
  }
  document.addEventListener("toggle", (event) => {
    const panel = event.target;
    if (!(panel instanceof Element) || !panel.matches("[data-side-panel]")) return;
    document.querySelectorAll(`[data-panel-trigger="${panel.dataset.sidePanel}"]`).forEach((button) => {
      button.setAttribute("aria-expanded", String(event.newState === "open"));
    });
  }, true);

  // Measure the scrolling main area so the sticky side panels fit inside it.
  let observedMain = null;
  function measureMain() {
    const shell = document.querySelector(".shell");
    const main = shell?.querySelector(":scope > main");
    if (!main) return;
    const value = main.clientHeight + "px";
    if (shell.style.getPropertyValue("--panel-scroll-height") !== value) shell.style.setProperty("--panel-scroll-height", value);
  }
  const layoutObserver = new ResizeObserver(measureMain);
  function observeMain() {
    const main = document.querySelector(".shell > main");
    if (main !== observedMain) {
      layoutObserver.disconnect();
      if (main) layoutObserver.observe(main);
      observedMain = main;
    }
    measureMain();
  }

  desktopPanels.addEventListener("change", () => {
    initializePanels();
    measureMain();
  });

  document.addEventListener("click", (event) => {
    const target = event.target instanceof Element ? event.target : null;
    const action = target?.closest("[data-contents] a, [data-prompt], [data-ref-link]");
    const panel = action?.closest("[data-side-panel]");
    if (panel?.matches(":popover-open")) panel.hidePopover();
    // Contents, citation, and cross-reference links scroll the main column, which is the scroll container.
    if (action?.matches("[data-contents] a, [data-ref-link]") && !event.ctrlKey && !event.metaKey && !event.shiftKey && !event.altKey) {
      const url = new URL(action.href);
      const heading = document.getElementById(decodeURIComponent(url.hash.slice(1)));
      const main = heading?.closest(".shell > main");
      if (main && url.pathname === location.pathname && url.search === location.search) {
        event.preventDefault();
        const padding = parseFloat(getComputedStyle(main).scrollPaddingTop) || 0;
        main.scrollTop += heading.getBoundingClientRect().top - main.getBoundingClientRect().top - padding;
        history.replaceState(history.state, "", url);
      }
    }
  }, true);

  new MutationObserver(() => {
    initializePanels();
    observeMain();
    document.querySelectorAll("[data-top]").forEach(place);
    renderDiagrams();
  }).observe(document.documentElement, {
    subtree: true,
    childList: true,
    attributes: true,
    attributeFilter: ["data-top", "data-left", "class", "data-panels"]
  });

  initializePanels();
  observeMain();
  renderDiagrams();

  window.addEventListener("resize", () => document.querySelectorAll("[data-top]").forEach(place));

  window.annotateSelection = { read: read };
})();
