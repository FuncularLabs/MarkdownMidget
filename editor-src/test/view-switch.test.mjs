// The selection carried across the view switch, the editor's half (line-map.js sourcePlaces and sourceSelection), through the
// shipped editor in jsdom. A load goes through beginLoad/endLoad and the switch's read through markdownWithLines, the calls main.js
// makes around setMarkdown and getMarkdown. The host's half, a TextBox index to and from these places, is ViewSelectionTests (C#),
// and the MDM wiring and the window's (selectionForSource, selectFromSource, SetSourceModeAsync) are on the manual-check list (SEL rows).
import test, { before } from 'node:test';
import assert from 'node:assert/strict';
import { replaceAll, getMarkdown } from '@milkdown/kit/utils';
import { AllSelection, NodeSelection, Selection, TextSelection } from '@milkdown/kit/prose/state';
import { serializerCtx } from '@milkdown/kit/core';
import { mountEditor } from './jsdom-editor.mjs';
import { settleDocument } from '../src/settle.js';
import { lineText, lineHash } from '../src/line-align.js';
import { beginLoad, endLoad, forgetLoad, markdownWithLines, sourcePlaces, sourceSelection, lineTarget, pinLine } from '../src/line-map.js';

let ed;
before(async () => { ed = await mountEditor(); });

const doc = () => ed.view().state.doc;
const serialize = (d) => ed.editor.action(d ? (ctx) => ctx.get(serializerCtx)(d) : getMarkdown());   // as main.js
const read = () => markdownWithLines(doc(), serialize).markdown;   // MDM.getMarkdown, the switch's read on the way to the source view
const load = (md) => { beginLoad(); ed.editor.action(replaceAll(md, true)); settleDocument(ed.view()); endLoad(doc(), md); };
const select = (anchor, head = anchor) => ed.view().dispatch(ed.view().state.tr.setSelection(TextSelection.create(doc(), anchor, head)));
/** The positions of `text` in the first text block holding it (blocks of text alone, so a block's text offsets are its positions). */
const pm = (text) => {
  let at = -1;
  doc().descendants((n, pos) => { if (at < 0 && n.isTextblock && n.textContent.includes(text)) at = pos + 1 + n.textContent.indexOf(text); return at < 0; });
  return [at, at + text.length];
};

// The host's side of a place, as ViewSelection does it: the line's check is compared, then line and column become an index, and back.
const lineStart = (text, line) => { const eol = /\r\n|\r|\n/g; let s = 0; for (let i = 1; i < line; i++) { eol.lastIndex = s; const m = eol.exec(text); s = m.index + m[0].length; } return s; };
const check = (text) => ({ len: text.length, hash: lineHash(text) });
const index = (shown, { line, col, len, hash }) => { assert.deepEqual({ len, hash }, check(lineText(shown, line)), `line ${line} reads the same`); return lineStart(shown, line) + col; };
const place = (shown, i) => { const rows = shown.slice(0, i).split(/\r\n|\r|\n/); return { line: rows.length, col: rows[rows.length - 1].length, ...check(lineText(shown, rows.length)) }; };

/** Ctrl+E: the formatted selection as the source view showing `shown` would select it. */
const toSource = (shown) => {
  const p = sourcePlaces(ed.view().state), anchor = index(shown, p.anchor), head = index(shown, p.head);
  assert.equal(p.lines, shown.split(/\r\n|\r|\n/).length, 'numbered lines');
  return { anchor, head, at: Math.min(anchor, head), md: shown.slice(Math.min(anchor, head), Math.max(anchor, head)) };
};
/** Back: the source selection [anchor, head) of `shown`, the text the formatted view was loaded from, as the formatted view selects it. */
const toFormatted = (shown, anchor, head = anchor) => sourceSelection(doc(), { anchor: place(shown, anchor), head: place(shown, head) });
const covered = (sel) => doc().textBetween(sel.from, sel.to);
const sourceRange = (shown, md) => { const i = shown.indexOf(md); return toFormatted(shown, i, i + md.length); };

const DOC = [
  'Intro with **bold words** and [link text](https://example.com/link-text) here.', '',
  '## A heading', '',
  '- item *one*', '- 1st item', '',
  '> quoted &amp; escaped \\* text', '',
  '```js', 'const x = 1;', '```', '',
  '| a | b |', '| - | - |', '| cee | dee |', '',
  '---', '',
  'last line', '',
].join('\n');

test('formatted to source: the characters selected are selected in the markdown, inside the markup around them (AC1)', () => {
  load(DOC);
  for (const [text, md, before] of [
    ['bold', 'bold', '**'], ['link text', 'link text', '['], ['words and link', 'words** and [link', 'bold '],
    ['A heading', 'A heading', '## '], ['1st', '1st', '- '], ['quoted & escaped * text', 'quoted &amp; escaped \\* text', '> '],
    ['x = 1', 'x = 1', 'const '], ['last line', 'last line', '\n'],
  ]) {
    select(...pm(text));
    const s = toSource(DOC);
    assert.deepEqual([s.md, DOC.slice(s.at - before.length, s.at)], [md, before], text);
  }
});

test('source to formatted: the same characters; an end on markup moves to the nearest text; a range that collapses is a caret (AC2)', () => {
  load(DOC);
  assert.equal(covered(sourceRange(DOC, 'bold words')), 'bold words');
  assert.equal(covered(sourceRange(DOC, '**bold words**')), 'bold words');
  assert.equal(covered(sourceRange(DOC, 'words** and [link')), 'words and link');
  assert.equal(covered(sourceRange(DOC, '[link text](https://example.com/link-text)')), 'link text');
  assert.equal(covered(sourceRange(DOC, '&amp; escaped \\*')), '& escaped *');
  const url = sourceRange(DOC, 'https://example.com/link-text');   // all markup: the end of the link's text
  assert.deepEqual([url.empty, url.head], [true, pm('link text')[1]]);
  const marks = sourceRange(DOC, '## ');
  assert.deepEqual([marks.empty, marks.head], [true, pm('A heading')[0]]);
  assert.ok(sourceRange(DOC, '**').empty);
});

test('a caret holds both ways (AC3)', () => {
  load(DOC);
  const [b] = pm('bold');
  select(b + 2);   // bo|ld
  const s = toSource(DOC);
  assert.deepEqual([s.anchor === s.head, DOC.slice(s.head - 2, s.head + 2)], [true, 'bold']);
  const back = toFormatted(DOC, s.head);
  assert.deepEqual([back.empty, back.head], [true, b + 2]);
  const i = DOC.indexOf('heading') + 3;   // hea|ding, in the source
  const there = toFormatted(DOC, i);
  assert.deepEqual([there.empty, there.head], [true, pm('heading')[0] + 3]);
  select(there.head);
  assert.equal(toSource(DOC).head, i);
});

test('switching away and back with no edit and no movement returns the same selection (AC4)', () => {
  load(DOC);
  for (const text of ['bold', 'link text', 'words and link', 'A heading', 'item one', '1st item', 'quoted & escaped * text', 'const x = 1;', 'cee', 'last line']) {
    for (const [a, h] of [pm(text), pm(text).reverse()]) {
      select(a, h);
      const s = toSource(DOC), back = toFormatted(DOC, s.anchor, s.head);
      if (text === 'cee') assert.ok(back.empty, 'a table cell comes back a caret (AC7)');
      else assert.deepEqual([back.anchor, back.head], [a, h], text);
    }
  }
  for (const md of ['bold words', 'link text', 'A heading', 'quoted &amp; escaped', 'const x = 1;', 'item *one']) {   // not `one*`: an end on markup moves (AC2)
    const i = DOC.indexOf(md);
    ed.view().dispatch(ed.view().state.tr.setSelection(toFormatted(DOC, i, i + md.length)));
    const s = toSource(DOC);
    assert.deepEqual([s.anchor, s.head], [i, i + md.length], md);
  }
});

test('edits made before the switch map by the numbering of the text the source view shows (AC5)', () => {
  load(DOC);   // in the formatted view, a paragraph above every line
  const { state } = ed.view();
  ed.view().dispatch(state.tr.insert(0, state.schema.nodes.paragraph.create(null, state.schema.text('New first line'))));
  select(...pm('bold'));
  assert.equal(sourcePlaces(ed.view().state), null, 'not read since the edit: no numbering of this document');
  const shown = read();
  const s = toSource(shown);
  assert.deepEqual([s.md, place(shown, s.at).line], ['bold', 3]);
  ed.view().dispatch(ed.view().state.tr.insertText('!', pm('Intro')[0]));   // typed inside a line after the read: it moves no line,
  assert.equal(sourcePlaces(ed.view().state), null, 'but the text read no longer has it');   // so the line numbers alone can't tell

  const edited = `Added\n\n${DOC.replace('bold words', 'bolder words')}`;   // in the source view: the formatted view is loaded from the edit
  load(edited);
  assert.equal(covered(sourceRange(edited, 'bolder')), 'bolder');

  load(DOC.replace(/\n/g, '\r\n'));   // an untouched CRLF file is numbered by its own text; the source view shows it folded, line for line the same
  select(...pm('A heading'));
  assert.equal(toSource(DOC).md, 'A heading');
});

test('with no numbering of the document, or a line that reads differently, the switch falls back (AC6)', () => {
  load(DOC);
  select(...pm('bold'));
  forgetLoad();   // no numbering until the next read, as after a save
  assert.equal(sourcePlaces(ed.view().state), null);
  assert.equal(sourceSelection(doc(), { anchor: place(DOC, 0), head: place(DOC, 5) }), null);

  load(DOC);
  const other = { ...place(DOC, DOC.indexOf('bold')), hash: 0 };   // a line it does not have: line only, that line's start
  const s = sourceSelection(doc(), { anchor: other, head: other });
  assert.deepEqual([s.empty, s.head], [true, pm('Intro')[0]]);
  const i = DOC.indexOf('heading') + 3, only = sourceSelection(doc(), { anchor: other, head: place(DOC, i) });   // only the anchor's
  assert.deepEqual([only.empty, only.head], [true, pm('heading')[0] + 3]);   // line differs: a caret at the head, as ViewSelection does
  const far = { line: 999, col: 3, len: 1, hash: 0 };
  assert.ok(sourceSelection(doc(), { anchor: far, head: far }).empty);   // past the end: where Go to Line puts it

  ed.view().dispatch(ed.view().state.tr.setSelection(Selection.near(doc().resolve(lineTarget(doc(), 2)))));
  pinLine(ed.view().state, 2);   // Go to Line 2, a blank line, as main.js goToLine does
  assert.deepEqual(sourcePlaces(ed.view().state).head, { line: 2, col: 0, ...check('') });
});

test('a place carries its line\'s length and hash, not its text: the answer is the same size however long the line (F4)', () => {
  const long = `Big **${'x'.repeat(1000000)}** end\n`;
  load(long);
  select(pm('end')[0], pm('Big')[0]);
  assert.ok(JSON.stringify(sourcePlaces(ed.view().state)).length < 200);
  const s = toSource(long);
  assert.deepEqual([s.anchor, s.head], [long.indexOf('end'), 0]);
  const back = toFormatted(long, s.anchor, s.head);
  assert.deepEqual([back.anchor, back.head], [pm('end')[0], pm('Big')[0]]);
});

test('best effort: a table cell, a rule and a picture are a caret at their line; code and front matter map exactly (AC7)', () => {
  load(DOC);
  select(...pm('dee'));
  let s = toSource(DOC);
  assert.deepEqual([s.anchor, s.head], [DOC.indexOf('| cee'), DOC.indexOf('| cee')]);
  let hr = -1;
  doc().descendants((n, pos) => { if (n.type.name === 'hr') hr = pos; });
  ed.view().dispatch(ed.view().state.tr.setSelection(NodeSelection.create(doc(), hr)));
  s = toSource(DOC);
  assert.deepEqual([s.anchor, s.head], [DOC.indexOf('---\n'), DOC.indexOf('---\n')]);
  const row = sourceRange(DOC, 'cee | dee');
  assert.deepEqual([row.empty, row.head], [true, pm('cee')[0]]);
  const fence = sourceRange(DOC, '```js');
  assert.deepEqual([fence.empty, fence.head], [true, pm('const')[0]]);
  const rule = toFormatted(DOC, DOC.indexOf('---\n') + 1);   // a caret on a rule's line selects the rule, as Go to Line does
  assert.deepEqual([rule instanceof NodeSelection, rule.from], [true, hr]);
  ed.view().dispatch(ed.view().state.tr.setSelection(new AllSelection(doc())));
  assert.equal(toSource(DOC).md, DOC.slice(0, DOC.indexOf('last line') + 'last line'.length));

  const FM = '---\ntitle: Hi\n---\n\nSee ![pic](x.png) after\n';
  load(FM);
  select(...pm('title'));
  assert.equal(toSource(FM).md, 'title');
  assert.equal(covered(sourceRange(FM, 'Hi\n---')), 'Hi\n---');
  let img = -1;
  doc().descendants((n, pos) => { if (n.type.name === 'image') img = pos; });
  ed.view().dispatch(ed.view().state.tr.setSelection(NodeSelection.create(doc(), img)));
  s = toSource(FM);
  assert.deepEqual([s.anchor === s.head, place(FM, s.head).line], [true, 5]);
});
