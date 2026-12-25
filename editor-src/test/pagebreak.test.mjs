// Page breaks (src/pagebreak.js): the `<!-- pagebreak -->` marker and the aliases other editors write, through the shipped editor in
// jsdom. Insert, the formatted view's marker, what is and is not a marker, where printing breaks the page, and the saved bytes.
// Real printing (WebView2's print preview and PrintToPdfAsync) is not run here: these tests pin the DOM and the CSS it prints from.
import test, { before, describe } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { fileURLToPath } from 'node:url';
import { dirname, join } from 'node:path';
import { replaceAll, getMarkdown, callCommand } from '@milkdown/kit/utils';
import { serializerCtx, parserCtx } from '@milkdown/kit/core';
import { NodeSelection, TextSelection } from '@milkdown/kit/prose/state';
import { undo } from '@milkdown/kit/prose/history';
import { mountEditor } from './jsdom-editor.mjs';
import { declarations } from './css-declarations.mjs';
import { settleDocument } from '../src/settle.js';
import { beginLoad, endLoad, forgetLoad, markdownWithLines } from '../src/line-map.js';
import {
  PAGE_BREAK, isPageBreakHtml, isPageBreakParagraph, pageBreakTargets, insertPageBreakCommand, canInsertPageBreak, pageBreakKey, beforePrint, afterPrint,
} from '../src/pagebreak.js';

const here = dirname(fileURLToPath(import.meta.url));
const css = (name) => declarations(readFileSync(join(here, '..', 'styles', name), 'utf8'));

let ed;
before(async () => { ed = await mountEditor(); });

const v = () => ed.view();
const doc = () => v().state.doc;
const serialize = (d) => ed.editor.action(d ? (ctx) => ctx.get(serializerCtx)(d) : getMarkdown());
const parse = (md) => ed.editor.action((ctx) => ctx.get(parserCtx)(md));
/** Open `md` as the host does (MDM.setMarkdown): the trailing paragraph is settled in. */
const load = (md) => { beginLoad(); ed.editor.action(replaceAll(md, true)); settleDocument(v()); endLoad(doc(), md); return doc(); };
const read = () => markdownWithLines(doc(), serialize, parse).markdown;
const save = () => { const markdown = read(); forgetLoad(); read(); return markdown; };
const markers = (d = doc()) => { const out = []; d.descendants((n) => { if (isPageBreakParagraph(n)) out.push(n); }); return out; };
const textAt = (text) => { let at = -1; doc().descendants((n, pos) => { if (at < 0 && n.isText && n.text.includes(text)) at = pos + n.text.indexOf(text); }); assert.ok(at >= 0, text); return at; };
const caret = (pos) => v().dispatch(v().state.tr.setSelection(TextSelection.create(doc(), pos)));
const insert = () => ed.editor.action(callCommand(insertPageBreakCommand.key));
const plugin = () => pageBreakKey.get(v().state);
const key = (name) => plugin().props.handleKeyDown(v(), { key: name });
/** What each print break lands on: the block's type and its text. */
const describeTargets = (md) => { load(md); return pageBreakTargets(doc()).map((pos) => `${doc().nodeAt(pos).type.name}:${doc().nodeAt(pos).textContent}`); };
const domAt = (pos) => v().nodeDOM(pos);
const paragraphWith = (text) => { let at = -1; doc().descendants((n, pos) => { if (at < 0 && n.type.name === 'paragraph' && n.textContent === text) at = pos; }); assert.ok(at >= 0, text); return at; };

describe('PageBreakAliasesAreRecognised', () => {
  for (const value of [
    '<!-- pagebreak -->', '<!-- newpage -->', '<!--pagebreak-->', '<!--  PageBreak  -->', '<!-- NEWPAGE -->', '  <!-- pagebreak -->\n',
    '<div style="page-break-after: always;"></div>', '<div style="page-break-before: always"></div>',
    '<div style="break-after: page;"></div>', '<div style="break-before: page"></div>',
    '<div style="page-break-after:always"></div>', '<div style="color: red; page-break-after: always; break-after: page;"></div>',
    "<div style='break-before:page'></div>", '<div class="page"></div>', '<div class="page-break"></div>', '<div class="pagebreak"></div>',
    '<div class="page"/>', '<div class="x page"></div>', '<DIV CLASS="page"></DIV>', '<div class="page"> </div>',
  ]) {
    test(`recognised: ${JSON.stringify(value)}`, () => assert.equal(isPageBreakHtml(value), true));
  }
  for (const value of [
    '<!-- pagebreak here -->', '<!-- page break -->', '<!-- cspell:ignore pagebreak -->', '<!-- pagebreak --> text', '<!-- pagebreak',
    '<div style="page-break-after: auto"></div>', '<div style="break-after: column"></div>', '<div class="pages"></div>',
    '<div class="page">text</div>', '<span class="page"></span>', '<hr>', '<div data-style="page-break-after: always"></div>', '',
  ]) {
    test(`not recognised: ${JSON.stringify(value)}`, () => assert.equal(isPageBreakHtml(value), false));
  }
  test('Midget writes exactly <!-- pagebreak -->', () => assert.equal(PAGE_BREAK, '<!-- pagebreak -->'));
  test('each alias on its own paragraph opens as a marker', () => {
    for (const md of ['a\n\n<!-- newpage -->\n\nb\n', 'a\n<!--PageBreak-->\nb\n', 'a\n\n<div style="page-break-after: always;"></div>\n\nb\n',
      'a\n\n<div class="page"/>\n\nb\n', 'a\n\n<div class="page-break"></div>\n\nb\n']) {
      assert.equal(markers(load(md)).length, 1, JSON.stringify(md));
    }
  });
});

describe('PageBreakNonMarkersAreIgnored', () => {
  for (const md of [
    'a\n\n\\newpage\n\nb\n', 'a\n\n\\pagebreak\n\nb\n', 'a\n\n+++\n\nb\n', 'a\n\n{{pagebreak}}\n\nb\n', 'a\n\n---\n\nb\n',
    'a\n\n<!-- pagebreak here -->\n\nb\n', 'a\n\n\\<!-- pagebreak -->\n\nb\n', 'text <!-- pagebreak --> text\n',
    '```\n<!-- pagebreak -->\n```\n', '    <!-- pagebreak -->\n', '`<!-- pagebreak -->`\n', 'a\n\n<!-- cspell:ignore Wordz -->\n',
  ]) {
    test(`no marker in ${JSON.stringify(md)}`, () => {
      load(md);
      assert.equal(markers().length, 0);
      assert.deepEqual(pageBreakTargets(doc()), []);
      assert.equal(v().dom.querySelectorAll('.mdm-pagebreak').length, 0);
    });
  }
  test('text typed after the marker in its own paragraph makes it no longer a marker', () => {
    load('a\n\n<!-- pagebreak -->\n\nb\n');
    let end = -1; doc().forEach((n, pos) => { if (isPageBreakParagraph(n)) end = pos + n.nodeSize - 1; });
    v().dispatch(v().state.tr.insertText('x', end));
    assert.equal(markers().length, 0);
    assert.equal(v().dom.querySelectorAll('.mdm-pagebreak').length, 0);
  });
});

describe('PageBreakMarkerRenders', () => {
  test('a marker paragraph is drawn as the page-break marker; an ignore comment and a rule are not', () => {
    load('a\n\n<!-- pagebreak -->\n\n<!-- cspell:ignore Wordz -->\n\n---\n\nb\n');
    const drawn = [...v().dom.querySelectorAll('.mdm-pagebreak')];
    assert.equal(drawn.length, 1);
    assert.equal(drawn[0].tagName, 'P');
    assert.equal(drawn[0].querySelector('[data-type="html"]').dataset.value, '<!-- pagebreak -->');
    assert.equal(v().dom.querySelector('hr').classList.contains('mdm-pagebreak'), false);
  });
  test('a marker in a table cell is still drawn', () => {
    load('| a |\n| - |\n| <!-- pagebreak --> |\n');
    assert.equal(v().dom.querySelectorAll('td .mdm-pagebreak').length, 1);
  });
  test('drawing the marker leaves the saved text as it was', () => {
    const md = 'a\n\n<!-- pagebreak -->\n\nb\n';
    load(md);
    assert.equal(save(), md);
  });
  test('the marker is a dashed line labelled "Page break", in the muted colour; a rule stays a solid line', () => {
    const structure = css('structure.css'), base = css('base.css');
    const get = (list, where, prop) => list.find((d) => d.where === where && d.prop === prop)?.value;
    assert.equal(get(structure, '.mdm-prosemirror p.mdm-pagebreak::after', 'content'), '"Page break"');
    assert.match(get(structure, '.mdm-prosemirror p.mdm-pagebreak::before', 'border-top'), /dashed/);
    assert.equal(get(base, '.mdm-prosemirror p.mdm-pagebreak::before', 'border-top-color'), 'var(--mdm-mark)');
    assert.equal(get(base, '.mdm-prosemirror p.mdm-pagebreak::after', 'color'), 'var(--mdm-mark)');
    assert.match(get(base, '.mdm-prosemirror hr', 'border-top'), /solid/);
  });
  test('a click on the marker selects the whole marker', () => {
    load('a\n\n<!-- pagebreak -->\n\nb\n');
    const [at] = (() => { const out = []; doc().forEach((n, pos) => { if (isPageBreakParagraph(n)) out.push(pos); }); return out; })();
    assert.equal(plugin().props.handleClickOn(v(), at + 1, doc().nodeAt(at + 1), at + 1, {}, true), true);
    const sel = v().state.selection;
    assert.deepEqual([sel instanceof NodeSelection, sel.from, isPageBreakParagraph(sel.node)], [true, at, true]);
  });
  test('Backspace with the marker selected deletes it as one unit, and nothing else', () => {
    load('a\n\n<!-- pagebreak -->\n\nb\n');
    let at = -1; doc().forEach((n, pos) => { if (isPageBreakParagraph(n)) at = pos; });
    v().dispatch(v().state.tr.setSelection(NodeSelection.create(doc(), at)));
    assert.equal(key('Backspace'), true);
    assert.equal(serialize(), 'a\n\nb\n');
  });
  test('Backspace at the start of the block after the marker deletes the marker', () => {
    load('a\n\n<!-- pagebreak -->\n\nb\n');
    caret(textAt('b'));
    assert.equal(key('Backspace'), true);
    assert.equal(serialize(), 'a\n\nb\n');
  });
  test('Delete at the end of the block before the marker deletes the marker', () => {
    load('a\n\n<!-- pagebreak -->\n\nb\n');
    caret(textAt('a') + 1);
    assert.equal(key('Delete'), true);
    assert.equal(serialize(), 'a\n\nb\n');
  });
  test('guard: Backspace and Delete elsewhere are left to the editor', () => {
    load('a\n\nbc\n\n<!-- pagebreak -->\n');
    caret(textAt('bc') + 1);
    assert.equal(key('Backspace'), false);
    assert.equal(key('Delete'), false);
    caret(textAt('bc'));
    assert.equal(key('Backspace'), false);
  });
});

describe('PageBreakInsert', () => {
  test('at the end of the document: saved as the marker line alone, the empty paragraph below being the trailing one', () => {
    load('a\n');
    caret(textAt('a') + 1);
    assert.equal(insert(), true);
    assert.equal(save(), 'a\n\n<!-- pagebreak -->\n');
  });
  // Each saves the marker line and its blank lines and nothing else (no empty paragraph's `<br />`), the caret at the start of what follows.
  for (const [where, md, after, saved, next] of [
    ['a paragraph', 'a\n\nnext\n', 'a', 'a\n\n<!-- pagebreak -->\n\nnext\n', 'next'],
    ['a list item', '- one\n- two\n', 'one', '- one\n\n  <!-- pagebreak -->\n- two\n', 'two'],
    ['a quote', '> q\n\nafter\n', 'q', '> q\n>\n> <!-- pagebreak -->\n\nafter\n', 'after'],
  ]) {
    test(`at the end of ${where} with text after it: saves only the marker, the caret at the start of the next block`, () => {
      load(md);
      caret(textAt(after) + after.length);
      assert.equal(insert(), true);
      assert.equal(save(), saved);
      const $c = v().state.selection.$from;
      assert.deepEqual([$c.parent.textContent, $c.parentOffset], [next, 0]);
    });
  }
  // Typing after the insert must not land in a marker that already follows, which would turn it into text and lose its break.
  for (const [where, md, after, saved] of [
    ['a paragraph before a marker', 'a\n\n<!-- pagebreak -->\n\nb\n', 'a', 'a\n\n<!-- pagebreak -->\n\n<!-- pagebreak -->\n\nXb\n'],
    ['a paragraph before two markers', 'a\n\n<!-- pagebreak -->\n\n<!-- newpage -->\n\nb\n', 'a',
      'a\n\n<!-- pagebreak -->\n\n<!-- pagebreak -->\n\n<!-- newpage -->\n\nXb\n'],
    ['a heading before a marker', '# H\n\n<!-- pagebreak -->\n\nb\n', 'H', '# H\n\n<!-- pagebreak -->\n\n<!-- pagebreak -->\n\nXb\n'],
    ['a paragraph before a marker that ends the document', 'a\n\n<!-- pagebreak -->\n', 'a', 'a\n\n<!-- pagebreak -->\n\n<!-- pagebreak -->\n\nX\n'],
  ]) {
    test(`at the end of ${where}: typing goes past the markers, and every marker survives`, () => {
      load(md);
      const before = markers().length;
      caret(textAt(after) + after.length);
      assert.equal(insert(), true);
      v().dispatch(v().state.tr.insertText('X'));
      assert.equal(markers().length, before + 1);
      assert.equal(save(), saved);
    });
  }
  test('at the end of a quote that ends the document: saves only the marker', () => {
    load('> q\n');
    caret(textAt('q') + 1);
    assert.equal(insert(), true);
    assert.equal(save(), '> q\n>\n> <!-- pagebreak -->\n');
    assert.equal(v().state.selection.$from.parent.content.size, 0);
  });
  test('in the middle of a paragraph: split as Enter would, the marker between, the caret before the second half', () => {
    load('abcd\n');
    caret(textAt('abcd') + 2);
    assert.equal(insert(), true);
    assert.equal(serialize(), 'ab\n\n<!-- pagebreak -->\n\ncd\n');
    assert.equal(v().state.selection.$from.parent.textContent, 'cd');
    assert.equal(v().state.selection.$from.parentOffset, 0);
  });
  test('at the start of a paragraph: the marker before it, so the paragraph starts the next page', () => {
    load('a\n\nbc\n');
    caret(textAt('bc'));
    assert.equal(insert(), true);
    assert.equal(serialize(), 'a\n\n<!-- pagebreak -->\n\nbc\n');
  });
  test('in an empty paragraph: that paragraph becomes the marker, the caret at the start of the next block', () => {
    load('a\n\nb\n');
    const at = doc().child(0).nodeSize;
    v().dispatch(v().state.tr.insert(at, v().state.schema.nodes.paragraph.create()));
    caret(at + 1);
    assert.equal(insert(), true);
    assert.equal(markers().length, 1);
    assert.equal(doc().childCount, 3);
    assert.equal(serialize(), 'a\n\n<!-- pagebreak -->\n\nb\n');
    assert.equal(v().state.selection.$from.parent.textContent, 'b');
  });
  test('at the end of a heading: heading, marker, then a paragraph', () => {
    load('# Title\n');
    caret(textAt('Title') + 5);
    assert.equal(insert(), true);
    assert.deepEqual([doc().child(0).type.name, isPageBreakParagraph(doc().child(1)), doc().child(2).type.name], ['heading', true, 'paragraph']);
  });
  test('a selection is replaced, as Enter would replace it', () => {
    load('abXYcd\n');
    ed.selectText(textAt('XY'), textAt('XY') + 2);
    assert.equal(insert(), true);
    assert.equal(serialize(), 'ab\n\n<!-- pagebreak -->\n\ncd\n');
  });
  test('one undo step, even straight after typing at the same place', () => {
    load('abcd\n');
    caret(textAt('abcd') + 2);
    v().dispatch(v().state.tr.insertText('X'));
    insert();
    assert.equal(serialize(), 'abX\n\n<!-- pagebreak -->\n\ncd\n');
    undo(v().state, v().dispatch);
    assert.equal(serialize(), 'abXcd\n');
  });
  test('refused inside a code block: nothing changes', () => {
    load('```js\nconst a = 1;\n```\n');
    caret(textAt('const') + 2);
    const before = doc();
    assert.equal(insert(), false);
    assert.equal(doc(), before);
  });
  test('refused inside a table cell, where a second paragraph would break the table', () => {
    load('| a |\n| - |\n| b |\n');
    caret(textAt('b'));
    const before = doc();
    assert.equal(insert(), false);
    assert.equal(doc(), before);
  });
  test('what the host greys the item out by: in code or a table, not in text, a heading, a list or a quote', () => {
    const at = (md, text) => { load(md); caret(textAt(text)); return canInsertPageBreak(v().state); };
    assert.deepEqual(
      [at('```\ncode\n```\n', 'code'), at('| a |\n| - |\n| b |\n', 'b'), at('para\n', 'para'), at('# h\n', 'h'), at('- li\n', 'li'), at('> q\n', 'q')],
      [false, false, true, true, true, true]);
  });
  test('refused in a read-only view', () => {
    load('a\n');
    caret(textAt('a') + 1);
    v().setProps({ editable: () => false });
    try {
      const before = doc();
      assert.equal(insert(), false);
      assert.equal(doc(), before);
    } finally {
      v().setProps({ editable: () => true });
    }
  });
});

describe('PageBreakPrintBreaks', () => {
  test('between top-level blocks: the next block starts a new page', () => {
    assert.deepEqual(describeTargets('a\n\n<!-- pagebreak -->\n\nb\n'), ['paragraph:b']);
  });
  test('a marker typed by hand in the source view, with no blank lines', () => {
    assert.deepEqual(describeTargets('a\n<!--PageBreak-->\nb\n'), ['paragraph:b']);
  });
  test('at the very start: no break, so no blank first page', () => {
    assert.deepEqual(describeTargets('<!-- pagebreak -->\n\nb\n'), []);
    assert.deepEqual(describeTargets('<!-- cspell:ignore Wordz -->\n\n<!-- pagebreak -->\n\nb\n'), []);
  });
  test('at the very end: no break, so no blank last page', () => {
    assert.deepEqual(describeTargets('a\n\n<!-- pagebreak -->\n'), []);
    assert.deepEqual(describeTargets('a\n\n<!-- pagebreak -->\n\n\n\n'), []);
  });
  test('followed only by ignore comments: no break', () => {
    assert.deepEqual(describeTargets('a\n\n<!-- pagebreak -->\n\n<!-- cspell:ignore Wordz -->\n'), []);
  });
  test('two or more in a row: one break', () => {
    assert.deepEqual(describeTargets('a\n\n<!-- pagebreak -->\n\n<!-- newpage -->\n\n<div class="page"></div>\n\nb\n'), ['paragraph:b']);
  });
  test('inside a list item, last in it: the next item starts the page', () => {
    assert.deepEqual(describeTargets('- one\n\n  <!-- pagebreak -->\n- two\n'), ['list_item:two']);
  });
  test('inside a list item, before more of it: the next block in the item', () => {
    assert.deepEqual(describeTargets('- one\n\n  <!-- pagebreak -->\n\n  more\n- two\n'), ['paragraph:more']);
  });
  test('inside a nested list', () => {
    assert.deepEqual(describeTargets('- one\n  - inner\n\n    <!-- pagebreak -->\n  - deeper\n'), ['list_item:deeper']);
  });
  test('inside a blockquote: the next block in the quote', () => {
    assert.deepEqual(describeTargets('> q1\n>\n> <!-- pagebreak -->\n>\n> q2\n'), ['paragraph:q2']);
  });
  test('last in a blockquote: the block after the quote', () => {
    assert.deepEqual(describeTargets('> q1\n>\n> <!-- pagebreak -->\n\nafter\n'), ['paragraph:after']);
  });
  test('inside a table cell: no effect', () => {
    assert.deepEqual(describeTargets('a\n\n| h |\n| - |\n| <!-- pagebreak --> |\n\nb\n'), []);
  });
  test('before a table, a list or a code block: that block', () => {
    assert.deepEqual(describeTargets('a\n\n<!-- pagebreak -->\n\n| h |\n| - |\n| c |\n'), ['table:hc']);
    assert.deepEqual(describeTargets('a\n\n<!-- pagebreak -->\n\n- x\n'), ['bullet_list:x']);
    assert.deepEqual(describeTargets('a\n\n<!-- pagebreak -->\n\n```\ncode\n```\n'), ['code_block:code']);
  });
  test('the divs other editors write break the page too', () => {
    assert.deepEqual(describeTargets('a\n\n<div style="page-break-after: always;"></div>\n\nb\n'), ['paragraph:b']);
    assert.deepEqual(describeTargets('a\n\n<div class="page-break"></div>\n\nb\n'), ['paragraph:b']);
  });
  test('beforeprint puts the break on the next block\'s element, changes no text and leaves no undo step; afterprint takes it off', () => {
    load('a\n\n<!-- pagebreak -->\n\nb\n');
    const before = doc();
    beforePrint(v(), {});
    assert.equal(doc(), before);
    assert.equal(undo(v().state), false);
    const target = domAt(paragraphWith('b'));
    assert.equal(target.classList.contains('mdm-break-before'), true);
    assert.equal(v().dom.querySelectorAll('.mdm-break-before').length, 1);
    afterPrint(v());
    assert.equal(v().dom.querySelectorAll('.mdm-break-before').length, 0);
  });
  test('printing from the source view sets no breaks: the source prints as text, marker included', () => {
    load('a\n\n<!-- pagebreak -->\n\nb\n');
    beforePrint(v(), { sourceMode: true });
    assert.equal(v().dom.querySelectorAll('.mdm-break-before').length, 0);
  });
  test('an edit while printing moves the break with the text', () => {
    load('a\n\n<!-- pagebreak -->\n\nb\n');
    beforePrint(v(), {});
    v().dispatch(v().state.tr.insertText('X', 1));
    assert.equal(domAt(paragraphWith('b')).classList.contains('mdm-break-before'), true);
    afterPrint(v());
  });
  test('print hides the marker and breaks before the marked block, a mermaid diagram included', () => {
    const print = css('print.css');
    const selectors = (where) => where.startsWith('@media print > ') ? where.slice('@media print > '.length).split(', ') : [];
    const has = (sel, prop, value) => print.some((d) => selectors(d.where).includes(sel) && d.prop === prop && d.value === value && d.important);
    assert.ok(has('.mdm-prosemirror .mdm-pagebreak', 'display', 'none'));
    assert.ok(has('.mdm-prosemirror .mdm-break-before', 'break-before', 'page'));
    assert.ok(has('.mdm-prosemirror .mdm-break-before', 'page-break-before', 'always'));
    const mermaid = '.mdm-prosemirror pre.mdm-break-before[data-language="mermaid"] + .mdm-mermaid';
    assert.ok(has(mermaid, 'break-before', 'page') && has(mermaid, 'page-break-before', 'always'));
    for (const file of ['structure.css', 'base.css', 'chrome.css']) {
      assert.ok(!css(file).some((d) => d.where.includes('mdm-break-before')), `${file} styles the print break on screen`);
    }
  });
});

describe('PageBreakRoundTrip', () => {
  const DOC = [
    '<!-- pagebreak -->', '', '# Title', '<!-- pagebreak -->', 'Para one.', '', '<!--  NewPage  -->', '',
    '- tight one', '- tight two', '', '  <!-- pagebreak -->', '- tight three', '',
    '> quote', '>', '> <!-- pagebreak -->', '>', '> more quote', '',
    '| a | b |', '| - | - |', '| <!-- pagebreak --> | x |', '',
    '<div style="page-break-after: always;"></div>', '', '<div class="page"/>', '',
    'text <!-- pagebreak --> inline', '', '```', '<!-- pagebreak -->', '```', '',
    'Last.', '', '<!-- pagebreak -->', '', '<!-- cspell:ignore Wordz -->', '',
  ].join('\n');

  test('opened and saved with no edits: byte for byte', () => {
    load(DOC);
    assert.equal(save(), DOC);
  });
  test('opened and saved with no edits, CRLF: byte for byte', () => {
    const crlf = DOC.replace(/\n/g, '\r\n');
    load(crlf);
    assert.equal(save(), crlf);
  });
  test('an edit elsewhere keeps every marker line as written', () => {
    load(DOC);
    v().dispatch(v().state.tr.insertText('X', textAt('Last.')));
    const out = save();
    assert.ok(out.includes('XLast.'), out);
    for (const line of DOC.split('\n').filter((l) => /pagebreak|newpage|page-break|class="page"/i.test(l))) {
      assert.ok(out.includes(line), `${JSON.stringify(line)} lost from ${JSON.stringify(out)}`);
    }
  });
  test('a marker inserted in the formatted view saves as its own line with blank lines around it', () => {
    load('one\n\ntwo\n');
    caret(textAt('one') + 3);
    insert();
    v().dispatch(v().state.tr.insertText('new '));
    assert.equal(save(), 'one\n\n<!-- pagebreak -->\n\nnew two\n');
  });
});
