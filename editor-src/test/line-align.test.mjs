// The view switch's character alignment (src/line-align.js): a line as the formatted view shows it against the markdown line it
// came from, both ways. The editor's half of the switch (sourcePlaces, sourceSelection in line-map.js) is view-switch.test.mjs.
import test from 'node:test';
import assert from 'node:assert/strict';
import { toMarkdown, toRendered, lineText, lineHash } from '../src/line-align.js';

/** The markdown offsets rendered [from, to) covers: from as a range's start, to as its end. */
const span = (rendered, md, from, to) => [toMarkdown(rendered, md, from, true), toMarkdown(rendered, md, to, false)];
/** Where `word` of the rendered line lies in the markdown line, and the markdown there. */
const find = (rendered, md, word) => {
  const i = rendered.indexOf(word), [a, b] = span(rendered, md, i, i + word.length);
  return [a, md.slice(a, b)];
};
/** The regex calls `f` makes: the line scanners' steps, which a loaded machine doesn't change. */
const steps = (f) => {
  const exec = RegExp.prototype.exec;
  let n = 0;
  RegExp.prototype.exec = function counted(s) { n++; return exec.call(this, s); };
  try { f(); } finally { RegExp.prototype.exec = exec; }
  return n;
};

// [rendered, markdown, word, where the word's markdown starts, the markdown it covers]
const INLINE = [
  ['a bold c', 'a **bold** c', 'bold', 4, 'bold'],
  ['see the docs now', 'see [the docs](http://x.org/docs) now', 'docs', 9, 'docs'],       // the link's text, not its address
  ['see the docs now', 'see [the docs](http://x.org/docs) now', 'docs now', 9, 'docs](http://x.org/docs) now'],
  ['Title', '## Title ##', 'Title', 3, 'Title'],
  ['1st place', '1. 1st place', '1st', 3, '1st'],                                         // text that starts with its list marker's character
  ['#tag', '# #tag', '#tag', 2, '#tag'],
  ['quote', '> > quote', 'quote', 4, 'quote'],
  ['task', '- [ ] task', 'task', 6, 'task'],
  ['a *b* c', 'a \\*b\\* c', '*b*', 2, '\\*b\\*'],                                           // an escape is the character it stands for
  ['a\\b', 'a\\\\b', '\\', 1, '\\\\'],
  ['Tom & Jerry', 'Tom &amp; Jerry', '&', 4, '&amp;'],                                     // and so is an entity
  ['x < y', 'x &lt; y', '< y', 2, '&lt; y'],
  ['a\u00a0b', 'a&#160;b', '\u00a0', 1, '&#160;'],
  ['a\\*b', '`a\\*b`', 'a\\*b', 1, 'a\\*b'],                                                // inline code keeps its backslash
  ['&amp;', '`&amp;`', '&amp;', 1, '&amp;'],                                               // and its entity text
  ['it', '_it_', 'it', 1, 'it'],
  ['gone', '~~gone~~', 'gone', 2, 'gone'],
  ['http://x.org', '<http://x.org>', 'http://x.org', 1, 'http://x.org'],
  ['a 😀 b', 'a **😀** b', '😀', 4, '😀'],                                                  // UTF-16 offsets, a surrogate pair whole
  ['line', 'line  ', 'line', 0, 'line'],                                                   // a hard break's spaces after it
  // A link's or picture's destination, title included, a reference label and a picture's alt text are markup through and
  // through, even where they hold the character after them (F1, round 1).
  ['See the docs.', 'See [the docs](https://example.com/docs.html).', 'the docs.', 5, 'the docs](https://example.com/docs.html).'],
  ['APIs', '[API](https://example.com/api)s', 's', 30, 's'],
  ['a b.', '[a](u "b.") b.', 'b.', 12, 'b.'],
  ['a b', '[a](u "x) b") b', 'b', 14, 'b'],                                               // a title's ) doesn't close it
  ['a b', '[a](<u) b>) b', 'b', 12, 'b'],                                                 // nor does an <address>'s
  ['![x] see a. ok', '![x] see [a](u.v). ok', 'a.', 10, 'a](u.v).'],                   // `![x]` with no address: text, not a picture
  // A code span closes only on a backtick run of its own length, shorter or longer (C3).
  ['Call a`b[i](j) then read the guide.', 'Call ``a`b[i](j)`` then read [the guide](https://x.org/g.html).', 'the guide.', 30, 'the guide](https://x.org/g.html).'],
  ['Call a``b[i](j) then read the guide.', 'Call `a``b[i](j)` then read [the guide](https://x.org/g.html).', 'the guide.', 29, 'the guide](https://x.org/g.html).'],
  // A `](` in inline code or after an escaped bracket is no link, and leaves the real one on its line markup (N1, round 2).
  ['Call a[i](j) then read the guide.', 'Call `a[i](j)` then read [the guide](https://x.org/g.html).', 'the guide.', 26, 'the guide](https://x.org/g.html).'],
  ['Use [x](y) literally, see docs.', 'Use \\[x\\](y) literally, see [docs](https://d.org/x.html).', 'docs.', 29, 'docs](https://d.org/x.html).'],
  ['[text](url) and see the spec.', '`[text](url)` and see [the spec](https://s.org/a.b).', 'the spec.', 23, 'the spec](https://s.org/a.b).'],
  ['the docs.', '[the docs][v1.2].', '.', 16, '.'],
  [': note', '![pic: a](x:y.png): note', ': note', 18, ': note'],
];

test('a selection inside markup covers the same characters, inside the markup around them', () => {
  for (const [rendered, md, word, at, covers] of INLINE) assert.deepEqual(find(rendered, md, word), [at, covers], `${word} in ${md}`);
});

test('code maps exactly: its backslashes and entity text are its own characters, and its indentation inside a list is passed', () => {
  assert.deepEqual(find('   x = 1', '      x = 1', 'x = 1'), [6, 'x = 1']);
  assert.equal(toMarkdown('   x = 1', '      x = 1', 1), 4);
  assert.deepEqual(find('- item', '   - item', '- item'), [3, '- item']);
  for (const code of ['a\\*b &amp; \\\\ &lt;x&gt; \\', 'f[0](x).y + g[1][2]']) {   // the second reads as a link and a label, and isn't one
    for (let c = 0; c <= code.length; c++) assert.deepEqual([toMarkdown(code, code, c, true), toMarkdown(code, code, c)], [c, c], `${c} of ${code}`);
  }
});

test('a place in a link or picture destination is markup: it moves to the text before it, and a range inside it collapses', () => {
  const md = 'See [the docs](https://example.com/docs.html).', at = md.indexOf('example.com');
  assert.deepEqual([toRendered('See the docs.', md, at), toRendered('See the docs.', md, at + 'example.com'.length)], [12, 12]);
  assert.equal(toMarkdown('See the docs.', md, 13), md.length);   // the caret at the paragraph's end, not inside the address
  assert.equal(toRendered(': note', '![pic: a](x:y.png): note', 5), 0);   // in the alt text
  assert.deepEqual(find('[a](b c', '[a](b c', 'b c'), [4, 'b c']);       // nothing closes it: no link, all text
  for (const [rendered, md] of INLINE.slice(-5, -2)) {   // N1: the caret at the end, and a place in the address, beside code or escapes
    assert.deepEqual([toMarkdown(rendered, md, rendered.length), toRendered(rendered, md, md.indexOf('://') + 4)], [md.length, rendered.length - 1], md);
  }
});

test('the line check is the same FNV-1a over UTF-16 code units as ViewSelection.cs, value for value (ViewSelectionTests)', () => {
  const zwj = String.fromCodePoint(0x1F469, 0x200D, 0x1F4BB), lone = String.fromCharCode(0xD83D);
  assert.deepEqual(['', '# Title', lineText('a\r\nbc', 2), `a${zwj}`, `x${lone}y`].map(lineHash), [2166136261, 57478624, 1043048946, 2625711493, 1505793045]);
});

test('a caret goes after the character before it, or after the markup leading the line when it starts the line', () => {
  assert.equal(toMarkdown('a bold c', 'a **bold** c', 2), 2);            // after "a ", where typing is not bold, as in the formatted view
  assert.equal(toMarkdown('a bold c', 'a **bold** c', 4), 6);
  assert.equal(toMarkdown('a bold c', 'a **bold** c', 6), 8);            // inside the closing **
  assert.equal(toMarkdown('Title', '## Title', 0), 3);
  assert.equal(toMarkdown('Title', '## Title', 5), 8);
  assert.equal(toMarkdown('Title', '## Title', 99), 8);                  // clamped to the line
  assert.equal(toMarkdown('Title', '## Title', -1, true), 3);
  for (const [md, at] of [['## ', 3], ['', 0], ['- ', 2], ['> ', 2]]) assert.equal(toMarkdown('', md, 0), at, `empty line ${md}`);
});

test('a markdown place in markup moves to the nearest rendered place before it; a range on markup alone collapses', () => {
  assert.deepEqual([...Array(13).keys()].map((o) => toRendered('a bold c', 'a **bold** c', o)), [0, 1, 2, 2, 2, 3, 4, 5, 6, 6, 6, 7, 8]);
  assert.equal(toRendered('see the docs now', 'see [the docs](http://x.org/docs) now', 22), 12);   // in the address: after the link's text
  assert.deepEqual([0, 1, 2, 3].map((o) => toRendered('Title', '## Title', o)), [0, 0, 0, 0]);
  assert.deepEqual([6, 9].map((o) => toRendered('Tom & Jerry', 'Tom &amp; Jerry', o)), [4, 5]);
  assert.equal(toRendered('a bold c', 'a **bold** c', 2), toRendered('a bold c', 'a **bold** c', 4));   // ** alone: one place
  assert.equal(toRendered('', '## ', 3), 0);
});

test('every rendered place comes back from the markdown to where it was, both as a range end and as a caret', () => {
  for (const [rendered, md] of [...INLINE, ['   x = 1', '      x = 1'], ['- item', '   - item']]) {
    for (let c = 0; c <= rendered.length; c++) {
      if (c < rendered.length) assert.equal(toRendered(rendered, md, toMarkdown(rendered, md, c, true)), c, `start ${c} of ${md}`);
      assert.equal(toRendered(rendered, md, toMarkdown(rendered, md, c)), c, `end ${c} of ${md}`);
    }
  }
});

test('a rendered character the markdown does not hold is passed over, and a long line stays linear', () => {
  assert.deepEqual(find('\u2665 x', '&hearts; x', 'x'), [9, 'x']);   // an entity it does not know
  assert.equal(toMarkdown('zzz', 'abc', 3), 0);
  // Each missing character is looked for once, not once per place: a few milliseconds here, where once per place is 800 million
  // steps. The loop runs synchronously, so the test runner's timeout can't stop it; the bound is a hundred times the expected time.
  const md = 'a'.repeat(200000), rendered = 'b'.repeat(4000) + 'a', t0 = performance.now();
  assert.equal(toMarkdown(rendered, md, rendered.length), 1);
  assert.equal(toRendered(rendered, md, 1), 4001);
  assert.ok(performance.now() - t0 < 2000, `${Math.round(performance.now() - t0)} ms`);
  // A minified-code line, a `](` every 200 characters and no `![` (N2, round 2): four times the line takes four times the steps, not
  // sixteen. Counted, not timed, so a loaded machine can't fail it.
  const code = (kb) => `${'x'.repeat(193)}f[0](y)`.repeat(kb * 5);
  const [small, large] = [64, 256].map((kb) => { const s = code(kb); return steps(() => toMarkdown(s, s, s.length)); });
  assert.ok(small > 0 && large / small < 5, `${small} then ${large} steps`);
});

test('a line of links that never close is read once, not once for each, and a link after one still is one', () => {
  const unclosed = (n) => '[a](b'.repeat(n);
  const [small, large] = [1000, 4000].map((n) => { const s = unclosed(n); return steps(() => toMarkdown(s, s, s.length)); });
  assert.ok(small > 0 && large / small < 5, `${small} then ${large} steps`);
  assert.deepEqual(find('[a](b ( cs', '[a](b ( [c](s)s', 'cs'), [9, 'c](s)s']);   // the first never closes; the second is a link
});

test('a line of the text, split as the line numbers split it', () => {
  const text = 'a\r\nb\rc\nd';
  assert.deepEqual([0, 1, 2, 3, 4, 5].map((n) => lineText(text, n)), [null, 'a', 'b', 'c', 'd', null]);
  assert.deepEqual([lineText('', 1), lineText('x\n', 2), lineText('x\n', 3)], ['', '', null]);
});
