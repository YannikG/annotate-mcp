import assert from "node:assert/strict";
import { readFileSync } from "node:fs";
import { test } from "node:test";

import { JSDOM } from "jsdom";

const script = readFileSync(new URL("../../src/Annotate.Web/wwwroot/js/selection.js", import.meta.url), "utf8");

// Two paragraphs as InlineView renders them: text lives in spans that carry the block and source offsets.
const markup = `
  <div data-plan>
    <p><span data-block-index="0" data-seg-start="0" data-seg-end="12">First block.</span></p>
    <p><span data-block-index="1" data-seg-start="14" data-seg-end="27">Second block.</span></p>
  </div>`;

function page() {
  const dom = new JSDOM(markup, { runScripts: "outside-only" });
  const { window } = dom;
  window.matchMedia = () => ({ matches: true, addEventListener() {} });
  window.ResizeObserver = class { observe() {} disconnect() {} };
  window.annotateDiagrams = { render() {} };
  window.Range.prototype.getBoundingClientRect = () => ({ top: 0, left: 0, bottom: 0, width: 0 });
  window.eval(script);
  return window;
}

function select(window, start, startOffset, end, endOffset) {
  const range = window.document.createRange();
  range.setStart(start, startOffset);
  range.setEnd(end, endOffset);
  const selection = window.getSelection();
  selection.removeAllRanges();
  selection.addRange(range);
  return window.annotateSelection.read();
}

function blocks(window) {
  return [...window.document.querySelectorAll("p")];
}

test("a selection inside one block keeps its offsets", () => {
  const window = page();
  const text = blocks(window)[0].querySelector("span").firstChild;

  const read = select(window, text, 6, text, 11);

  assert.deepEqual(
    { block: read.blockOrdinal, start: read.start, end: read.end, text: read.text },
    { block: 0, start: 6, end: 11, text: "block" });
});

test("a triple click that ends at the start of the next block selects the whole first block", () => {
  const window = page();
  const [first, second] = blocks(window);

  const read = select(window, first.querySelector("span").firstChild, 0, second.querySelector("span").firstChild, 0);

  assert.deepEqual(
    { block: read.blockOrdinal, start: read.start, end: read.end, text: read.text },
    { block: 0, start: 0, end: 12, text: "First block." });
});

test("a range on the block element itself selects the whole block", () => {
  const window = page();
  const second = blocks(window)[1];

  const read = select(window, second, 0, second, second.childNodes.length);

  assert.deepEqual(
    { block: read.blockOrdinal, start: read.start, end: read.end, text: read.text },
    { block: 1, start: 14, end: 27, text: "Second block." });
});

test("a drag across two blocks keeps the part in the block where it started", () => {
  const window = page();
  const [first, second] = blocks(window);

  const read = select(window, first.querySelector("span").firstChild, 6, second.querySelector("span").firstChild, 3);

  assert.deepEqual(
    { block: read.blockOrdinal, start: read.start, end: read.end, text: read.text },
    { block: 0, start: 6, end: 12, text: "block." });
});
