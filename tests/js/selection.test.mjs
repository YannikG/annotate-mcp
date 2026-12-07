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

function page(html = markup) {
  const dom = new JSDOM(html, { runScripts: "outside-only" });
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

test("a range that starts in the header outside the plan selects nothing", () => {
  const window = page(`<header><h1>Storage</h1></header>${markup}`);
  const second = blocks(window)[1].querySelector("span").firstChild;

  const read = select(window, window.document.querySelector("h1").firstChild, 0, second, 6);

  assert.equal(read, null);
});

test("select-all over the page selects nothing", () => {
  const window = page();
  const body = window.document.body;

  const read = select(window, body, 0, body, body.childNodes.length);

  assert.equal(read, null);
});

// A suggested insertion as AnnotationText renders it: the <ins> sits inside the text holder, after the piece it
// follows, and is not source text.
const insertionMarkup = `
  <div data-plan>
    <p><span data-block-index="0" data-seg-start="0" data-seg-end="12"><span data-block-index="0" data-seg-start="0" data-seg-end="6">Hello </span><mark><span data-block-index="0" data-seg-start="6" data-seg-end="11">world</span></mark><ins data-annotation-extra>there</ins><span data-block-index="0" data-seg-start="11" data-seg-end="12">!</span></span></p>
  </div>`;

test("a drag that starts in suggested text starts right after it", () => {
  const window = page(insertionMarkup);
  const suggested = window.document.querySelector("ins").firstChild;
  const after = window.document.querySelector("[data-seg-start='11']").firstChild;

  const read = select(window, suggested, 2, after, 1);

  assert.deepEqual(
    { block: read.blockOrdinal, start: read.start, end: read.end, text: read.text },
    { block: 0, start: 11, end: 12, text: "!" });
});

// Inline code as InlineView renders it: the backticks stay in the DOM, visually hidden, so text
// measured from the code element still counts them and offsets stay source offsets.
const codeMarkup = `
  <div data-plan>
    <p><span data-block-index="0" data-seg-start="0" data-seg-end="4">Use </span><code data-block-index="0" data-seg-start="4" data-seg-end="9"><span class="visually-hidden" aria-hidden="true" data-code-tick>\`</span>foo<span class="visually-hidden" aria-hidden="true" data-code-tick>\`</span></code><span data-block-index="0" data-seg-start="9" data-seg-end="15"> here.</span></p>
  </div>`;

function codePage() {
  const dom = new JSDOM(codeMarkup, { runScripts: "outside-only" });
  const { window } = dom;
  window.matchMedia = () => ({ matches: true, addEventListener() {} });
  window.ResizeObserver = class { observe() {} disconnect() {} };
  window.annotateDiagrams = { render() {} };
  window.Range.prototype.getBoundingClientRect = () => ({ top: 0, left: 0, bottom: 0, width: 0 });
  window.eval(script);
  return window;
}

test("a selection of the visible code text keeps source offsets past the hidden backtick", () => {
  const window = codePage();
  const visible = window.document.querySelector("code").childNodes[1];

  const read = select(window, visible, 0, visible, 3);

  assert.deepEqual(
    { block: read.blockOrdinal, start: read.start, end: read.end, text: read.text },
    { block: 0, start: 5, end: 8, text: "foo" });
});

test("a selection across code and the text after it quotes the source with its backtick", () => {
  const window = codePage();
  const visible = window.document.querySelector("code").childNodes[1];
  const after = window.document.querySelector("[data-seg-start='9']").firstChild;

  const read = select(window, visible, 1, after, 5);

  assert.deepEqual(
    { block: read.blockOrdinal, start: read.start, end: read.end, text: read.text },
    { block: 0, start: 6, end: 14, text: "oo` here" });
});

// A citation as InlineView renders it: one holder over the [^cache] source, which stays in the DOM visually
// hidden, and the visible [1] link marked as an extra that is not source text.
const citationMarkup = `
  <div data-plan>
    <p><span data-block-index="0" data-seg-start="0" data-seg-end="5">Fast </span><span data-citation data-block-index="0" data-seg-start="5" data-seg-end="13"><span class="visually-hidden" aria-hidden="true" data-hidden-source>[^cache]</span><a href="/#ref-1" data-ref-link data-annotation-extra>[1]</a></span><span data-block-index="0" data-seg-start="13" data-seg-end="19"> cache</span></p>
  </div>`;

function citationPage() {
  const dom = new JSDOM(citationMarkup, { runScripts: "outside-only" });
  const { window } = dom;
  window.matchMedia = () => ({ matches: true, addEventListener() {} });
  window.ResizeObserver = class { observe() {} disconnect() {} };
  window.annotateDiagrams = { render() {} };
  window.Range.prototype.getBoundingClientRect = () => ({ top: 0, left: 0, bottom: 0, width: 0 });
  window.eval(script);
  return window;
}

test("a selection across a citation quotes its source marker, not its number", () => {
  const window = citationPage();
  const before = window.document.querySelector("[data-seg-start='0']").firstChild;
  const after = window.document.querySelector("[data-seg-start='13']").firstChild;

  const read = select(window, before, 1, after, 6);

  assert.deepEqual(
    { block: read.blockOrdinal, start: read.start, end: read.end, text: read.text },
    { block: 0, start: 1, end: 19, text: "ast [^cache] cache" });
});

test("a selection of only the citation number selects the whole marker", () => {
  const window = citationPage();
  const number = window.document.querySelector("[data-ref-link]").firstChild;

  const read = select(window, number, 0, number, 3);

  assert.deepEqual(
    { block: read.blockOrdinal, start: read.start, end: read.end, text: read.text },
    { block: 0, start: 5, end: 13, text: "[^cache]" });
});

// A References entry as ReferenceList renders it: the visible number sits beside the entry's holders, not inside one.
const referenceMarkup = `
  <div data-plan>
    <ol><li data-reference="a"><span data-reference-label data-annotation-extra>[1]</span><span class="reference-text"><span data-block-index="3" data-seg-start="20" data-seg-end="26"><span class="visually-hidden" aria-hidden="true" data-hidden-source>[^a]: </span></span><span data-block-index="3" data-seg-start="26" data-seg-end="32">Entry.</span></span></li></ol>
  </div>`;

test("a drag from a reference number into its entry quotes the entry from its marker", () => {
  const window = page(referenceMarkup);
  const number = window.document.querySelector("[data-reference-label]").firstChild;
  const entry = window.document.querySelector("[data-seg-start='26']").firstChild;

  const read = select(window, number, 0, entry, 5);

  assert.deepEqual(
    { block: read.blockOrdinal, start: read.start, end: read.end, text: read.text },
    { block: 3, start: 20, end: 31, text: "[^a]: Entry" });
});

test("a desktop Annotations toggle is expanded exactly while its column shows", async () => {
  const dom = new JSDOM(`
    <button data-panel-trigger="annotations" data-desktop-toggle="true"></button>
    <button data-panel-trigger="contents"></button>
    <div class="review-board" data-panels="collapsed">
      <aside data-side-panel="contents" popover="auto"></aside>
      <div class="panel-tools-right"><aside data-side-panel="annotations" popover="auto"></aside></div>
    </div>`, { runScripts: "outside-only" });
  const { window } = dom;
  window.matchMedia = () => ({ matches: true, addEventListener() {} });
  window.ResizeObserver = class { observe() {} disconnect() {} };
  window.annotateDiagrams = { render() {} };
  window.eval(script);
  const annotations = window.document.querySelector('[data-panel-trigger="annotations"]');
  const contents = window.document.querySelector('[data-panel-trigger="contents"]');
  const settle = () => new Promise((resolve) => window.setTimeout(resolve, 0));

  assert.equal(annotations.getAttribute("aria-expanded"), "false");

  window.document.querySelector(".review-board").removeAttribute("data-panels");
  await settle();
  assert.equal(annotations.getAttribute("aria-expanded"), "true");
  assert.equal(contents.getAttribute("aria-expanded"), "false");

  window.document.querySelector(".review-board").setAttribute("data-panels", "collapsed");
  await settle();
  assert.equal(annotations.getAttribute("aria-expanded"), "false");
});
