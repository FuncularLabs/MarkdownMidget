// Words to ignore kept in the document, the editor's half, through the shipped editor in jsdom: the raw comments it hands the host
// (spell-extract.js) and the one transaction Ignore in This Document makes (spell-ignore.js). The host's half, which reads the comments
// and says what to write, is IgnoreCommentsTests (C#); both read fixtures/ignore-comments.json. The menu and the bridge are IGN rows.
import test, { before } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { replaceAll, getMarkdown } from '@milkdown/kit/utils';
import { serializerCtx, parserCtx } from '@milkdown/kit/core';
import { undo } from '@milkdown/kit/prose/history';
import { mountEditor } from './jsdom-editor.mjs';
import { settleDocument } from '../src/settle.js';
import { beginLoad, endLoad, forgetLoad, markdownWithLines, changedSinceLoad } from '../src/line-map.js';
import { extractSpellText } from '../src/spell-extract.js';
import { ignoreTransaction } from '../src/spell-ignore.js';

const { cases } = JSON.parse(readFileSync(new URL('./fixtures/ignore-comments.json', import.meta.url), 'utf8'));

let ed;
before(async () => { ed = await mountEditor(); });

const v = () => ed.view();
const doc = () => v().state.doc;
const serialize = (d) => ed.editor.action(d ? (ctx) => ctx.get(serializerCtx)(d) : getMarkdown());   // as main.js
const parse = (md) => ed.editor.action((ctx) => ctx.get(parserCtx)(md));
const load = (md) => { beginLoad(); ed.editor.action(replaceAll(md, true)); settleDocument(v()); endLoad(doc(), md); };
const read = () => markdownWithLines(doc(), serialize, parse).markdown;   // MDM.getMarkdown: a save, or the switch to the source view
const save = () => { const md = read(); forgetLoad(); read(); return md; };   // Save, then MDM.lineBaseSaved
const ignore = (expected, value) => { const tr = ignoreTransaction(v().state, expected, value); if (tr) v().dispatch(tr); return !!tr; };
const undoOnce = () => undo(v().state, v().dispatch);

test('the editor hands the host each comment as written, and none from code, with code checked or not (AC1)', () => {
  for (const c of cases) {
    load(c.md);
    assert.deepEqual(extractSpellText(doc(), false).html, c.html, c.name);
    assert.deepEqual(extractSpellText(doc(), true).html, c.html, `${c.name}, code checked`);
  }
});

test('the word goes into the last comment as one undo step, the document is changed, and the save changes nothing else (AC2, AC4)', () => {
  const last = '<!--\n  cspell:ignore  kubectl,\n  helm\n-->';
  const md = `Intro zork\n\n<!-- cspell:ignore Hamill -->\n\nMiddle\n\n${last}\n\nEnd\n`;
  load(md);
  assert.equal(changedSinceLoad(doc()), false);
  assert.ok(ignore(last, last.replace('helm', 'helm zork')));
  assert.equal(changedSinceLoad(doc()), true);
  assert.deepEqual(extractSpellText(doc(), false).html.at(-1), last.replace('helm', 'helm zork'), 'read at the next check, before any save');
  assert.equal(save(), md.replace('helm', 'helm zork'));
  assert.ok(undoOnce());
  assert.equal(read(), md, 'one undo step takes it out');
});

test('with no comment, the word goes in a new one at the end after a blank line, in place of the trailing empty paragraph (AC2)', () => {
  const comment = '<!-- cspell:ignore zork -->';
  for (const md of ['Para zork\n', '- item zork\n', '| a |\n| - |\n| zork |\n', '```js\nx\n```\n', '> quoted\n> zork\n', '',
    '> ```\n> <!-- cspell:ignore x -->\n> ```\n', '    <!-- cspell:ignore x -->\n']) {   // code: no comment to read or write into
    load(md);
    assert.ok(ignore(null, comment));
    const out = save();
    assert.equal(out, (md ? md + '\n' : '') + comment + '\n', JSON.stringify(md));
    load(out);
    assert.equal(doc().lastChild.type.name, 'paragraph', `${JSON.stringify(md)}: its own block, joined to nothing`);
    assert.deepEqual(extractSpellText(doc(), false).html, [comment], JSON.stringify(md));
    load(md);
    ignore(null, comment);
    assert.ok(undoOnce());
    assert.equal(read(), md, `${JSON.stringify(md)}: one undo step`);
  }
});

test('after a fence left open at the end, the new comment and the next word stay outside the code (AC2)', () => {
  load('Text\n\n```js\nx\n');
  assert.ok(ignore(null, '<!-- cspell:ignore zork -->'));
  load(save());
  assert.ok(ignore('<!-- cspell:ignore zork -->', '<!-- cspell:ignore zork blorp -->'));
  const out = save();
  load(out);
  assert.deepEqual(extractSpellText(doc(), false).html, ['<!-- cspell:ignore zork blorp -->'], out);
});

test('typing just before, right beside the comment, stays a separate undo step (AC2)', () => {
  const comment = '<!-- cspell:ignore Hamill -->';
  load(`Text ${comment}\n`);
  v().dispatch(v().state.tr.insertText('X', 7));   // just after the comment's atom
  ignore(comment, comment.replace('Hamill', 'Hamill zork'));
  undoOnce();
  assert.equal(read(), `Text ${comment}X\n`);
  load('- item zork\n');
  v().dispatch(v().state.tr.insertText('X', doc().content.size - 1));   // into the trailing paragraph, where a new comment goes after
  ignore(null, '<!-- cspell:ignore zork -->');
  undoOnce();
  assert.equal(read(), '- item zork\n\nX\n');
});

test('a new comment at the end is its own undo step after an edit that touches the end (C6)', () => {
  const comment = '<!-- cspell:ignore zork -->';
  load('Text zork\n\nX\n');
  v().dispatch(v().state.tr.delete(doc().content.size - 2, doc().content.size - 1));   // the last paragraph emptied: the comment takes its place
  assert.ok(ignore(null, comment));
  undoOnce();
  assert.equal(read(), 'Text zork\n');
  load('Text zork\n');
  const para = v().state.schema.nodes.paragraph.create(null, v().state.schema.text('Y'));
  v().dispatch(v().state.tr.insert(doc().content.size, para));   // a block added at the very end: the comment goes after it
  assert.ok(ignore(null, comment));
  undoOnce();
  assert.equal(read(), 'Text zork\n\nY\n');
});

test('a comment that changed or went since the host read it makes no edit (AC2)', () => {
  load('Text\n\n<!-- cspell:ignore Hamill -->\n');
  assert.equal(ignore('<!-- cspell:ignore Hamil -->', '<!-- cspell:ignore Hamil zork -->'), false);
  assert.equal(changedSinceLoad(doc()), false);
});

test('a directive comment survives an edit elsewhere and the save or switch after it, byte for byte (AC4)', () => {
  const comments = ['<!--cspell:ignore  Hamill,kubectl-->', '<!--\n\tspell-checker:ignore one\n  two ,three\n-->', '<!-- cspell:ignore never closed'];
  const md = `Edit here\n\n${comments[0]}\n\n- item <!-- CSpell:Words  inl -->\n\n${comments[1]}\n\nLast\n\n${comments[2]}\n`;
  load(md);
  v().dispatch(v().state.tr.insertText('X', 1));
  assert.equal(save(), 'X' + md);
});
