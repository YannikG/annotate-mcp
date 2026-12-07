// Enlarges a stored image. The picture moves into this viewer and back.
// Zoom and pan use a constructed stylesheet: the content security policy
// blocks style attributes.
(function () {
  const zoomFactor = 1.25;
  let viewer;
  let picture;
  let home;
  let returnFocus;
  let scale = 1;
  let fitScale = 1;
  let tx = 0;
  let ty = 0;
  let fitted = true;
  let intrinsic = { width: 0, height: 0 };
  let scaleSheet;
  let sheetApplied = false;
  let drag = null;

  function ensureViewer() {
    if (viewer) return viewer;
    viewer = document.createElement("div");
    viewer.setAttribute("data-image-viewer", "");
    viewer.hidden = true;
    viewer.innerHTML = `
      <button type="button" class="dialog-backdrop" data-image-close aria-label="Close"></button>
      <div class="dialog dialog-diagram" data-image-dialog role="dialog" aria-modal="true" aria-labelledby="image-viewer-title" tabindex="-1">
        <div class="diagram-viewer-bar">
          <h2 id="image-viewer-title">Image</h2>
          <div class="dialog-group">
            <button type="button" class="btn btn-secondary btn-sm" data-image-zoom="out">Zoom out</button>
            <button type="button" class="btn btn-secondary btn-sm" data-image-zoom="in">Zoom in</button>
            <button type="button" class="btn btn-secondary btn-sm" data-image-zoom="fit">Recenter</button>
            <button type="button" class="btn btn-quiet btn-sm" data-image-close>Close</button>
          </div>
        </div>
        <div class="diagram-stage" data-image-stage></div>
      </div>`;
    document.body.appendChild(viewer);
    bindStage(viewer.querySelector("[data-image-stage]"));
    return viewer;
  }

  function stageBox() {
    const stage = viewer?.querySelector("[data-image-stage]");
    if (!stage || stage.clientWidth < 2 || stage.clientHeight < 2) return null;
    return stage;
  }

  function apply() {
    if (!picture || intrinsic.width <= 0 || intrinsic.height <= 0) return;
    scaleSheet ??= new CSSStyleSheet();
    scaleSheet.replaceSync(`
      [data-image-viewer] .image-canvas {
        width: ${intrinsic.width}px;
        height: ${intrinsic.height}px;
        transform: translate(${tx}px, ${ty}px) scale(${scale});
      }
      [data-image-viewer] .image-canvas img {
        width: ${intrinsic.width}px;
        height: ${intrinsic.height}px;
        max-width: none;
        max-height: none;
      }
    `);
    if (!sheetApplied) {
      document.adoptedStyleSheets = [...document.adoptedStyleSheets, scaleSheet];
      sheetApplied = true;
    }
  }

  function clearScale() {
    if (!sheetApplied || !scaleSheet) return;
    document.adoptedStyleSheets = document.adoptedStyleSheets.filter((sheet) => sheet !== scaleSheet);
    sheetApplied = false;
  }

  function fit() {
    const stage = stageBox();
    if (!stage || !picture || picture.naturalWidth < 1) return false;
    intrinsic = { width: picture.naturalWidth, height: picture.naturalHeight };
    fitScale = Math.min(stage.clientWidth / intrinsic.width, stage.clientHeight / intrinsic.height);
    scale = fitScale;
    tx = (stage.clientWidth - intrinsic.width * scale) / 2;
    ty = (stage.clientHeight - intrinsic.height * scale) / 2;
    fitted = true;
    apply();
    return true;
  }

  function zoomAt(px, py, factor) {
    if (!intrinsic.width || !stageBox()) return;
    const next = Math.min(Math.max(fitScale * 12, 1), Math.max(fitScale * 0.25, scale * factor));
    const contentX = (px - tx) / scale;
    const contentY = (py - ty) / scale;
    scale = next;
    tx = px - contentX * scale;
    ty = py - contentY * scale;
    fitted = false;
    apply();
  }

  function zoomCenter(factor) {
    const stage = stageBox();
    if (!stage) return;
    zoomAt(stage.clientWidth / 2, stage.clientHeight / 2, factor);
  }

  function bindStage(stage) {
    stage.addEventListener("pointerdown", (event) => {
      if (event.button !== 0 || !picture) return;
      drag = { x: event.clientX, y: event.clientY, tx, ty, id: event.pointerId };
      stage.classList.add("is-panning");
      try {
        stage.setPointerCapture(event.pointerId);
      } catch {
        // A pointer id from a synthetic event cannot be captured. Drag still tracks pointermove.
      }
    });
    stage.addEventListener("pointermove", (event) => {
      if (!drag || drag.id !== event.pointerId) return;
      tx = drag.tx + event.clientX - drag.x;
      ty = drag.ty + event.clientY - drag.y;
      fitted = false;
      apply();
    });
    function endPan(event) {
      if (!drag || drag.id !== event.pointerId) return;
      drag = null;
      stage.classList.remove("is-panning");
    }
    stage.addEventListener("pointerup", endPan);
    stage.addEventListener("pointercancel", endPan);
    stage.addEventListener("wheel", (event) => {
      if (!picture) return;
      event.preventDefault();
      const rect = stage.getBoundingClientRect();
      zoomAt(event.clientX - rect.left, event.clientY - rect.top, event.deltaY < 0 ? zoomFactor : 1 / zoomFactor);
    }, { passive: false });
  }

  function close(restoreFocus) {
    clearScale();
    drag = null;
    viewer?.querySelector("[data-image-stage]")?.classList.remove("is-panning");
    if (picture) {
      const canvas = picture.parentElement;
      if (canvas?.classList.contains("image-canvas")) canvas.remove();
      picture.removeAttribute("data-image-home");
      if (home?.parent?.isConnected && !home.parent.querySelector("[data-image-picture]")) {
        home.parent.insertBefore(picture, home.next);
      }
    }
    picture = null;
    home = null;
    if (viewer) viewer.hidden = true;
    const focus = returnFocus;
    returnFocus = null;
    if (restoreFocus && focus?.isConnected) focus.focus();
  }

  function open(block) {
    const next = block.querySelector("[data-image-picture]");
    if (!next) return;
    if (picture === next && viewer && !viewer.hidden) {
      fit();
      return;
    }
    close(false);
    picture = next;
    const alt = next.getAttribute("alt");
    ensureViewer().querySelector("#image-viewer-title").textContent = alt && alt.trim() ? alt.trim() : "Image";
    home = { parent: next.parentNode, next: next.nextSibling };
    returnFocus = block.querySelector("[data-image-enlarge]");
    const canvas = document.createElement("div");
    canvas.className = "image-canvas";
    canvas.appendChild(next);
    viewer.querySelector("[data-image-stage]").appendChild(canvas);
    viewer.hidden = false;
    viewer.querySelector("[data-image-dialog]").focus();
    const draw = () => requestAnimationFrame(() => fit());
    if (next.complete && next.naturalWidth > 0) draw();
    else next.addEventListener("load", draw, { once: true });
  }

  document.addEventListener("click", (event) => {
    const target = event.target instanceof Element ? event.target : null;
    if (!target) return;
    const enlarge = target.closest("[data-image-enlarge]");
    if (enlarge) {
      const block = enlarge.closest("[data-image]");
      if (block) open(block);
      return;
    }
    const zoomButton = target.closest("[data-image-zoom]");
    if (zoomButton && viewer && !viewer.hidden) {
      const action = zoomButton.getAttribute("data-image-zoom");
      if (action === "fit") fit();
      else zoomCenter(action === "in" ? zoomFactor : 1 / zoomFactor);
      return;
    }
    if (target.closest("[data-image-close]")) close(true);
  });

  document.addEventListener("keydown", (event) => {
    if (!viewer || viewer.hidden) return;
    if (event.key === "Escape") {
      event.preventDefault();
      event.stopPropagation();
      close(true);
      return;
    }
    if (event.metaKey || event.ctrlKey || event.altKey) return;
    const typing = event.target instanceof Element
      && event.target.closest("input, textarea, select, [contenteditable='true']");
    if (typing) return;
    if (event.key === "+" || event.key === "=") {
      event.preventDefault();
      zoomCenter(zoomFactor);
    } else if (event.key === "-" || event.key === "_") {
      event.preventDefault();
      zoomCenter(1 / zoomFactor);
    } else if (event.key === "0") {
      event.preventDefault();
      fit();
    }
  }, true);

  window.addEventListener("resize", () => {
    if (viewer && !viewer.hidden && fitted) fit();
  });
})();
