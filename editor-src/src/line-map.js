// Markdown line numbers for the formatted view (#10): the caret's line and column for
// the status bar, and where Go to Line puts the caret.
//
// An untouched document is numbered by the text it was loaded from (the file on open,
// the source box's text after Ctrl+E), read from Milkdown's own parse (lineCapture).
// Once edited, or saved (forgetLoad), it is numbered by the markdown the editor would
// save: the serialiser's own line tracking (recordingRoot, in conventions.js) for the blocks it writes, and the
// baseline's lines for the blocks kept as read (source-keep.js), each moved to the line it lands on.
// Either list of blocks is paired in order with the ProseMirror blocks, and a list that
// does not pair numbers nothing rather than something wrong. Between rebuilds lineMap
// keeps the positions on their blocks, so the column and the line inside a block stay
// live; block start lines catch up at the next markdownWithLines (main.js getMarkdown,
// which the host calls once typing pauses, not after every keystroke). An edit that can
// move lines (anything but typing inside one text block, or typing a line break) leaves
// the blocks from where it happened on without numbers until that read (staleFrom).
// Go to Line reaches every line: one with no place of its own reads as itself where the caret went, until it moves or is saved (pinLine).
// The view switch carries the selection by the same numbering, which keeps the text it numbers (sourcePlaces, sourceSelection).
import { $prose, $remark } from '@milkdown/kit/utils';
import { InitReady, remarkPluginsCtx } from '@milkdown/kit/core';
import { AllSelection, NodeSelection, Plugin, PluginKey, Selection, TextSelection } from '@milkdown/kit/prose/state';
import { ReplaceStep, AddMarkStep, RemoveMarkStep } from '@milkdown/kit/prose/transform';
import { Decoration, DecorationSet } from '@milkdown/kit/prose/view';
import { baseFrom, render } from './source-keep.js';
import { lineHash, lineText, toMarkdown, toRendered } from './line-align.js';

// The mdast blocks that hold blocks, and the ProseMirror block each mdast block becomes.
const CONTAINERS = new Set(['root', 'blockquote', 'list', 'listItem', 'footnoteDefinition']);
const BLOCK = {
  paragraph: 'paragraph', heading: 'heading', code: 'code_block', html: 'html', thematicBreak: 'hr', table: 'table',
  blockquote: 'blockquote', list: '_list', listItem: 'list_item', footnoteDefinition: 'footnote_definition', yaml: 'front_matter',
};
const PM_CONTAINERS = new Set(['blockquote', 'bullet_list', 'ordered_list', 'list_item', 'footnote_definition']);
const segmenter = new Intl.Segmenter();

let recording = null;   // blocks recorded while the serialiser runs
let capturing = false;  // a document is being loaded, and
let captured = null;    // the blocks its parse found
let current = null;     // { doc, entries: [{ pos, type, line, skip }], lines, text }: the numbering in force, and the text it numbers
let staleFrom = null;   // blocks starting here or later may have moved since it was built
let gutter = false;     // View ▸ Line Numbers: numbers in the margin (gutterNumbers)
let gutterView = null;  // the view they are drawn in
let drawn = {};         // the margin last built: { doc, current, staleFrom } it was built from, and its set
let pin = null;         // Go to Line's line for a caret on a line with no place of its own: { doc, head, line } (pinLine)
let settled = null;     // the document the last load installed (settledMarkdown)
let tops = null;        // while recording: each top-level block's markdown, in order (source-keep.js)
let definitions = null; // the link definitions the load's parse found (definitionCapture)
let baseline = null;    // the text blocks are kept from (source-keep.js): the load's, then each save's
let out = null;         // the last markdown read, with where its blocks lie: the next save's baseline (forgetLoad)

const linesIn = (text) => text.split(/\r\n|\r|\n/).length;
const chars = (s) => (/^[\x00-\x7f]*$/.test(s) ? s.length : [...segmenter.segment(s)].length);
// An inline item's text for counting lines: a break's newline; raw HTML from its first line
// break on, so its lines count and the line it ends on counts its characters (one line: none).
const leafText = (n) => (n.type.name === 'html' ? n.attrs.value.slice(n.attrs.value.search(/\n|$/)) : n.type.spec.leafText?.(n) ?? '');

/** The serialiser's root handler, wrapped: while recording, each block is recorded with the line it is written on. */
export const recordingRoot = (base) => (node, parent, state, info) => {
  if (!recording) return base(node, parent, state, info);
  const handlers = { ...state.handlers };
  for (const [type, handle] of Object.entries(handlers)) {
    if (type === 'root' || typeof handle !== 'function') continue;
    const wrapped = (n, p, s, i) => {
      if (p && CONTAINERS.has(p.type)) recording.push({ type: n.type, line: i.now.line, skip: n.type === 'code' ? 1 : 0, top: p === node });
      const md = handle(n, p, s, i);
      if (p === node) tops.push(md);
      return md;
    };
    wrapped.peek = handle.peek;
    state.handlers[type] = wrapped;
  }
  try { return base(node, parent, state, info); } finally { Object.assign(state.handlers, handlers); }
};

/** Milkdown's parse of a document being loaded: each block with the line it starts on. */
/** The link definitions of a document being loaded, which the parse drops (remark-inline-links, in the commonmark preset) before any plugin
 *  registered after it sees the tree: each with mdast's normalised label, whether it stands at the top level, and where its text is. First of all. */
export const definitionCapture = (ctx) => async () => {
  await ctx.wait(InitReady);
  const plugin = { options: {}, plugin: () => (tree) => {
    if (!capturing) return;
    definitions = [];
    const walk = (node) => node.children?.forEach((c) => {
      if (c.type === 'definition') definitions.push({ label: c.identifier, root: node === tree, from: c.position?.start.offset, to: c.position?.end.offset });
      else if (CONTAINERS.has(c.type)) walk(c);
    });
    walk(tree);
  } };
  ctx.update(remarkPluginsCtx, (rp) => [plugin, ...rp]);
  return () => ctx.update(remarkPluginsCtx, (rp) => rp.filter((x) => x !== plugin));
};

export const lineCapture = $remark('mdmLineCapture', () => () => (tree) => {
  if (!capturing) return;
  captured = [];
  const walk = (node) => {
    for (const c of node.children || []) {
      const { start, end } = c.position || {};
      if (!BLOCK[c.type]) continue;   // a link definition, say: no block of its own
      const fenced = c.type === 'code' && start && end.line - start.line + 1 > c.value.split('\n').length;
      captured.push({ type: c.type, line: start?.line, skip: fenced ? 1 : 0, top: node === tree, from: start?.offset, to: end?.offset });
      // The schema fills in an empty paragraph, no block of the text's, first in an item that opens with none (list_item is `paragraph block*`) and in
      // an empty quote or footnote (`block+`): on the line of what follows it, or its own.
      const first = c.children?.[0];
      if (c.type === 'listItem' ? first?.type !== 'paragraph' : !first && (c.type === 'blockquote' || c.type === 'footnoteDefinition'))
        captured.push({ type: 'paragraph', line: first?.position?.start.line ?? start?.line, skip: 0, top: false });
      if (CONTAINERS.has(c.type)) walk(c);
    }
  };
  walk(tree);
});

export function beginLoad() { capturing = true; captured = null; definitions = null; }

/** The document is installed: number it by the text it was loaded from. */
export function endLoad(doc, text) {
  settled = doc; capturing = false; staleFrom = null; pin = null; out = null; current = pair(doc, captured, text);
  baseline = current && baseFrom(doc, text, captured, definitions);
  if (gutter) redraw();
}

/** View ▸ Line Numbers: show or hide the numbers in the margin. The setting it already has redraws nothing. */
export function showLineNumbers(on) { if (gutter === !!on) return; gutter = !!on; redraw(); }

// The margin follows a new numbering at once: a transaction with no steps is no edit, no history and no change for the host.
const redraw = () => gutterView?.dispatch(gutterView.state.tr);

/** A save has made the file the saved markdown, the last read: number by that from the next read, and keep blocks from it (MDM.lineBaseSaved). */
export function forgetLoad() { if (out) baseline = out.tops ? out : null; out = null; current = null; pin = null; }

function pair(doc, records, text) {
  if (!records) return null;
  const lines = linesIn(text);
  const entries = [];
  let ok = true;
  const walk = (node, start) => node.forEach((child, offset) => {
    const r = records[entries.length], type = child.type.name;
    ok &&= r ? r.line >= 1 && type.endsWith(BLOCK[r.type]) : type === 'paragraph' && !child.content.size;
    entries.push({ pos: start + offset, type, line: Math.min(r?.line ?? lines, lines), skip: r?.skip ?? 0 });
    if (PM_CONTAINERS.has(type)) walk(child, start + offset + 1);
  });
  walk(doc, 0);
  return ok && entries.length >= records.length ? { doc, entries, lines, text } : null;
}

// The same blocks at the same positions on the same lines: the margin drawn from one is the margin drawn from the other.
const sameNumbers = (a, b) => a === b || (!!a && !!b && a.lines === b.lines && a.entries.length === b.entries.length
  && a.entries.every((e, i) => e.pos === b.entries[i].pos && e.type === b.entries[i].type && e.line === b.entries[i].line));

/** The markdown the editor would save, rebuilding the numbering from it when the document has changed since; the margin is
 *  redrawn only when that changed what it shows: blocks that were waiting for their numbers (staleFrom), or other numbers. */
/** `parse` (markdown to a document) keeps the blocks an edit left alone as their baseline text (source-keep.js); without it the document is serialised whole. */
export function markdownWithLines(doc, serialize, parse) {
  if (current?.doc === doc && out?.doc === doc) return { markdown: out.markdown, rebuilt: false };
  const before = current, waiting = staleFrom !== null;
  out = render(doc, recorded(serialize), parse && baseline, parse);
  if (current?.doc === doc) return { markdown: out.markdown, rebuilt: false };
  current = pair(doc, out.recs, out.markdown); staleFrom = null;
  if (gutter && (waiting || !sameNumbers(before, current))) redraw();
  return { markdown: out.markdown, rebuilt: true };
}

// The serialiser's markdown of `doc` (the live document's without), with the blocks' lines and each top-level block's markdown.
const recorded = (serialize, doc) => () => {
  recording = []; tops = [];
  try { return { markdown: serialize(doc), recs: recording, tops }; } finally { recording = tops = null; }
};

/** The markdown of the document the last load installed (MDM.getSettledMarkdown, the host's clean baseline, read after the first paint):
 *  while untouched, the read above; once edited, that document's own markdown, leaving the live numbering to the next read. */
export const settledMarkdown = (doc, serialize, parse) => (settled && settled !== doc
  ? { markdown: render(settled, recorded(serialize, settled), parse && baseline, parse).markdown, rebuilt: false } : markdownWithLines(doc, serialize, parse));

/** Whether `doc` differs, node for node, from the document the last load installed (MDM.changedSinceLoad, the host's dirty check): a selection,
 *  a decoration or a transaction with no steps makes no new document, and an edit undone makes an equal one. Nodes an edit left alone are shared,
 *  so the comparison stops at them: no serialising, and far less than the whole document. */
export const changedSinceLoad = (doc) => settled !== doc && !settled?.eq(doc);

/** The numbering for `doc`, rebuilt first when it is stale (Go to Line), or null. */
export function ensureLines(doc, serialize, parse) {
  if (current?.doc !== doc) markdownWithLines(doc, serialize, parse);
  return current;
}

/** Where `step` may move lines, in the doc before it: its start; its text block's end for typing with a line break; null for none. */
function moved(step, doc) {
  const { slice } = step, n = doc.nodeAt(step.from ?? 0), $from = doc.resolve(step.from ?? 0);
  if (step instanceof AddMarkStep || step instanceof RemoveMarkStep) return null;
  if (n?.isTextblock && step.gapFrom - step.from === 1 && step.to - step.gapTo === 1 && n.nodeSize === step.to - step.from
    && step.insert === 1 && slice.size === 2 && slice.content.firstChild.type === n.type) return null;   // attributes only: a code block's language, say
  if (!(step instanceof ReplaceStep)) return step.from ?? step.pos ?? 0;
  let f = slice.content, depth = 0;   // a slice open at both ends around one text block (a paste) is inline too
  while (depth < slice.openStart && f.childCount === 1) { f = f.firstChild.content; depth++; }
  if (depth !== slice.openStart || depth !== slice.openEnd || f.firstChild?.isBlock
    || !$from.parent.isTextblock || !$from.sameParent(doc.resolve(step.to))) return step.from;
  const text = doc.textBetween(step.from, step.to, '', leafText) + f.textBetween(0, f.size, '', leafText);
  return text.includes('\n') ? $from.end() : null;
}

/** Keeps the numbering's positions on their blocks through each edit, until the next rebuild. */
export const lineMap = $prose(() => new Plugin({
  key: new PluginKey('mdmLineMap'),
  state: {
    init: () => null,
    apply(tr) {
      if (tr.docChanged && current) for (const e of current.entries) e.pos = tr.mapping.map(e.pos);
      if (current) tr.steps.forEach((step, i) => {
        const at = moved(step, tr.docs[i]), map = step.getMap();
        if (staleFrom !== null) staleFrom = map.map(staleFrom, -1);
        if (at !== null) staleFrom = Math.min(staleFrom ?? Infinity, map.map(at, -1));
      });
      if (pin && (tr.docChanged || tr.selection.head !== pin.head)) pin = null;
      return null;
    },
  },
  view: (v) => { gutterView = v; return { destroy: () => { if (gutterView === v) gutterView = null; } }; },
  props: {
    attributes: () => (gutter ? { class: 'mdm-line-numbers' } : {}),   // list items give up the vendor's position (structure.css)
    decorations: (state) => gutterNumbers(state.doc),
  },
}));

/** The last entry `test` accepts: entries are in document order, so positions and lines only grow. */
function last(test) {
  let lo = 0, hi = current.entries.length - 1, found = null;
  while (lo <= hi) {
    const mid = (lo + hi) >> 1;
    if (test(current.entries[mid])) { found = current.entries[mid]; lo = mid + 1; } else hi = mid - 1;
  }
  return found;
}

/** The caret's markdown line and column, or {} when the document or the caret's block has no numbering. */
export function lineStatus(state) {
  const $head = state.selection.$head;
  if (pin?.doc === state.doc && pin.head === $head.pos) return { line: pin.line, col: 1 };
  const at = lineAt($head);
  return at ? { line: at.line, col: chars(at.text) + 1 } : {};
}

/** The numbered block `$p` is in, its markdown line there, and the text before `$p` on that line (in a table, on its row); null when unnumbered. */
function lineAt($p) {
  const e = current && last((en) => en.pos <= $p.pos);
  // The text block, or its table, numbered only by its own entry (a merged-away block's entry maps
  // into the block that took its text) and only when no edit since the rebuild could have moved it (staleFrom).
  let d = $p.depth;
  if (e?.type === 'table') while (d > 0 && $p.node(d).type.name !== 'table') d--;
  if (!e || !d || $p.before(d) !== e.pos || $p.before(d) >= (staleFrom ?? Infinity)) return null;
  let text = $p.parent.isTextblock ? $p.parent.textBetween(0, $p.parentOffset, undefined, leafText) : '';
  let line = e.line;
  if (e.type === 'table') {   // a table row is a line; the delimiter row follows the header
    for (let d = $p.depth; d > 0; d--) {
      if ($p.node(d).type.name.endsWith('_row')) { line += $p.index(d - 1) && $p.index(d - 1) + 1; break; }
    }
  } else {
    const rows = text.split('\n');   // a break, soft or hard, or a code line
    line += rows.length - 1 + (e.type === 'code_block' ? e.skip : 0);
    text = rows[rows.length - 1];
  }
  return { e, line: Math.min(line, current.lines), text };
}

/** The rest of the line `$p` is on, in its text block: its text and each character's position (an atom's text, a break's or raw HTML's, at the atom's), then the line's end. */
function restOfLine($p) {
  let text = '', end = null;
  const at = [];
  $p.parent.forEach((child, offset) => {
    const pos = $p.start() + offset, skip = Math.max(0, $p.pos - pos);
    if (end !== null || pos + child.nodeSize <= $p.pos) return;
    const t = child.isText ? child.text.slice(skip) : leafText(child), cut = t.indexOf('\n'), n = cut < 0 ? t.length : cut;
    for (let i = 0; i < n; i++) at.push(child.isText ? pos + skip + i : pos);
    text += t.slice(0, n);
    if (cut >= 0) end = child.isText ? pos + skip + cut : pos;
  });
  at.push(end ?? $p.end());
  return { text, at };
}

// The view switch (MDM.selectionForSource, MDM.selectFromSource). Each end of a selection is a place in the text the numbering is of:
// its line, its column there (UTF-16, line-align.js) and that line's check (its length and lineHash), never its text, which can be an
// 85 MB picture. Each side checks a place against the line it holds itself, so a numbering of another text places nothing where its
// lines read differently. Best effort, a caret at the nearest numbered place: a table cell (its row's line),
// a selected node (a rule, a picture, a diagram: its line), and a line with no text of its own (a fence, a blank line: where Go to
// Line puts it). Code and front matter show their text as written and map exactly; raw HTML maps through its text where it has any.

/** The selection as places in the markdown, with the numbering's line count, for the source view about to show that markdown: null
 *  unless the numbering is of this very document (the read just made on the way there numbers it), and then the switch is as it was. */
export function sourcePlaces(state) {
  const { doc, selection: sel } = state;
  if (current?.doc !== doc) return null;
  const caret = sel.empty || !(sel instanceof TextSelection || sel instanceof AllSelection), head = sel instanceof NodeSelection ? sel.from : sel.head;
  const on = (line, col, md = lineText(current.text, line)) => (md === null ? null : { line, col, len: md.length, hash: lineHash(md) });
  const place = (pos, side) => {   // side: 1 a range's start, -1 its end, 0 a caret
    if (caret && pin?.doc === doc && pin.head === pos) return on(pin.line, 0);   // Go to Line's line with no place of its own
    const e = last((en) => en.pos <= pos);
    if (e?.pos === pos && !doc.nodeAt(pos)?.isTextblock) return on(e.line, 0);   // a block selected whole: its first line
    let $p = doc.resolve(pos);
    if (!$p.parent.inlineContent) $p = Selection.near($p, side < 0 ? -1 : 1).$head;   // between blocks (Select All): the nearest text
    const l = lineAt($p), md = l && lineText(current.text, l.line);
    if (md == null) return null;
    return on(l.line, l.e.type === 'table' ? 0 : toMarkdown(l.text + restOfLine($p).text, md, l.text.length, side > 0), md);
  };
  const h = place(head, caret ? 0 : head < sel.anchor ? 1 : -1), a = caret ? h : place(sel.anchor, sel.anchor < head ? 1 : -1);
  return a || h ? { lines: current.lines, anchor: a ?? h, head: h ?? a } : null;
}

/** The source view's selection in `doc`, which was loaded from the text that view showed: `places` as the host hands them over
 *  ({ anchor, head }, each { line, col, len, hash } as sourcePlaces gives them), an end on markup moved to the nearest rendered place
 *  before it, a range that collapses a caret. As ViewSelection.FromEditor: a head whose line reads differently in the numbering is a
 *  caret where Go to Line would put it, and an anchor whose line does is a caret at the head. Null with no numbering, and the
 *  selection stays where the install left it. */
export function sourceSelection(doc, places) {
  if (!current) return null;
  const place = ({ line, col, len, hash }) => {   // null: the line reads differently
    const pos = lineTarget(doc, line), $p = doc.resolve(pos), l = lineAt($p), md = lineText(current.text, line);
    if (md?.length !== len || lineHash(md) !== hash) return null;
    if (!l || l.line !== line || l.text || l.e.type === 'table' || !$p.parent.inlineContent) return pos;   // no text of its own
    const rest = restOfLine($p);
    return rest.at[toRendered(rest.text, md, col)];
  };
  const { anchor: a, head: h } = places, at = place(h), head = at ?? lineTarget(doc, h.line);
  const anchor = at === null || (a.line === h.line && a.col === h.col) ? head : place(a) ?? head;
  return anchor === head ? Selection.near(doc.resolve(head)) : TextSelection.between(doc.resolve(anchor), doc.resolve(head));
}

/** After Go to Line `want`: a line with no place of its own (a blank line, a fence, a rule) reads as itself until the caret or the document moves, or a save or load renumbers it. */
export function pinLine(state, want) {
  pin = null;
  const line = current && Math.max(1, Math.min(Math.trunc(want) || 1, current.lines));
  if (line && lineStatus(state).line !== line) pin = { doc: state.doc, head: state.selection.head, line };
}

/** Where Go to Line puts the caret for `want`, clamped to the document: in the deepest block starting on or before it. */
export function lineTarget(doc, want) {
  if (!current) return null;
  const line = Math.max(1, Math.min(Math.trunc(want) || 1, current.lines));
  const e = last((en) => en.line <= line) || current.entries[0];
  const node = doc.nodeAt(e.pos);
  let left = line - e.line;
  if (e.type === 'table') {
    const row = Math.min(Math.max(left - 1, 0), node.childCount - 1);
    let p = e.pos + 1;
    for (let i = 0; i < row; i++) p += node.child(i).nodeSize;
    return Selection.near(doc.resolve(p + 1)).head;
  }
  if (node.isLeaf) return e.pos;   // a rule: Selection.near selects it
  if (!node.isTextblock) return Selection.near(doc.resolve(e.pos + 1)).head;
  left -= e.type === 'code_block' ? e.skip : 0;
  let p = left > 0 ? e.pos + node.nodeSize - 1 : e.pos + 1;   // past its last line: the end of the block
  node.forEach((child, offset) => {
    const text = child.isText ? child.text : leafText(child);
    for (let i = text.indexOf('\n'); left > 0 && i >= 0; i = text.indexOf('\n', i + 1)) {
      if (--left === 0) p = e.pos + 1 + offset + Math.min(i + 1, child.nodeSize);   // a line inside raw HTML: right after it
    }
  });
  return p;
}

const run = (from, to) => (to - from > 1 ? `${from}–${to}` : from < to ? `${from} ${to}` : `${from}`);   // 2, 2 3, 2–4
const range = (from, to) => (from < to ? `${from}–${to}` : `${from}`);   // 7, 7–8
// A gap's label stands in the 16px margin under the block above it, clear of that block's numbers (structure.css). Under anything
// else (a rule, a table, a mermaid diagram, a list item in its list) there is no room: its lines lead the next block's range.
const roomy = (n) => !n || (/^(paragraph|heading|blockquote|bullet_list|ordered_list|code_block|front_matter)$/.test(n.type.name) && !/^mermaid$/i.test(n.attrs.language ?? ''));

/** Once per numbering, while shown, for each block numbered (a top-level block, a list item, or the first block after a numbered item nested
 *  deeper in its container; not one on a line already numbered, nor the empty last paragraph of a file with no final newline):
 *  its lines, led by a gap with no room of its own; that gap's label when it has room (null: after the last block); its first line
 *  alone, for while an edit inside it waits for the read; and the entry numbered next. Every line is in one label, in order. */
function labelsOf(doc) {
  if (current.labels) return current.labels;
  const labels = new Map(), { entries, lines } = current;
  const lastLine = (e, n = doc.nodeAt(e.pos)) => e.line + (n?.type.name !== e.type ? 0 : e.type === 'table' ? n.childCount   // as lineStatus counts
    : n.isTextblock ? n.textBetween(0, n.content.size, undefined, leafText).split('\n').length - 1 + (e.type === 'code_block' ? e.skip + (n.content.size ? e.skip : 0) : 0) : 0);   // and a closing fence after any code
  let open = null, above = null;   // the label being built; the top-level block above
  entries.forEach((e, i) => {   // the entry before a block is the last block inside the one above it
    const depth = doc.resolve(e.pos).depth, top = !depth, after = i && lastLine(entries[i - 1]);
    if ((!top && e.type !== 'list_item' && !(depth < open?.depth)) || e.line === open?.line || (e.line <= after && !doc.nodeAt(e.pos)?.content.size)) return;
    const room = top && roomy(above);
    if (open) Object.assign(open, { text: range(open.from, Math.min(after, e.line - 1)), next: e });
    labels.set(e, open = { line: e.line, depth, from: room ? e.line : Math.min(after + 1, e.line), gap: room && e.line > after + 1 ? run(after + 1, e.line - 1) : null });
    open.cut = range(open.from, e.line);
    if (top) above = doc.nodeAt(e.pos);
  });
  const end = Math.min(lines, entries.length ? lastLine(entries[entries.length - 1]) : lines);
  if (end < lines && roomy(above)) labels.set(null, { gap: run(end + 1, lines) });
  if (open) open.text = range(open.from, roomy(above) ? end : lines);
  return (current.labels = labels);
}

/** The margin's numbers: the blocks labelsOf numbers, where lineStatus would number them (before staleFrom, by their
 *  own entry), none on a line already numbered, as a list's first item is, and none while a load is pairing. */
function gutterNumbers(doc) {
  if (!gutter || !current || capturing) return null;
  if (drawn.doc === doc && drawn.current === current && drawn.staleFrom === staleFrom) return drawn.set;   // nothing moved
  const decos = [], labels = labelsOf(doc);
  // A label is a widget of no height the margins collapse through, after any other widget there (a mermaid diagram's is side 1).
  const label = (pos, text) => Decoration.widget(pos, () => { const d = document.createElement('div'); d.dataset.gap = text; return d; }, { side: 2, key: `mdm-gap:${text}` });
  for (const e of current.entries) {
    const node = e.pos < Math.min(staleFrom ?? Infinity, doc.content.size) ? doc.nodeAt(e.pos) : null;
    if (node?.type.name !== e.type || !labels.has(e)) continue;
    // The next block's start mapped onto staleFrom (it was merged into this one) moved this one's end too: its first line alone.
    const end = e.pos + node.nodeSize, l = labels.get(e), text = staleFrom !== null && staleFrom <= (l.next?.pos ?? Infinity) ? l.cut : l.text;
    if (l.gap) decos.push(label(e.pos, l.gap));
    decos.push(Decoration.node(e.pos, end, { 'data-line': text }));
    // A mermaid block's code is hidden until the caret is in it, so its number also stands before its diagram.
    if (/^mermaid$/i.test(node.attrs.language ?? '')) decos.push(Decoration.widget(end, () => { const s = document.createElement('span'); s.dataset.line = text; return s; }, { side: -1, key: `mdm-line:${text}` }));
  }
  if (labels.has(null) && staleFrom === null) decos.push(label(doc.content.size, labels.get(null).gap));
  drawn = { doc, current, staleFrom, set: DecorationSet.create(doc, decos) };
  return drawn.set;
}
