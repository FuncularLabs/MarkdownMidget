// A line as the formatted view shows it against the markdown line it came from, for the selection the view switch carries
// (line-map.js sourcePlaces and sourceSelection): which markdown characters each rendered character came from, both ways, in UTF-16
// offsets. An in-order greedy match: markup (`**`, `[`, a list marker, `> `) is whatever it passes over; a `\*` escape or an `&amp;`
// entity matches the one character it stands for, unless its own characters go on matching, as they do in code, which shows them as
// written: so code maps exactly. A link's or picture's destination, a reference label and a picture's alt text are passed whole, so
// the text after them never matches inside them (`[API](https://x.com/api)s`), unless that leaves the line matching worse (code that
// reads as a link, `f[0](x)`). The container markup that leads a line (quote, list and heading markers, indentation) is passed first,
// as far as the whole line still matches after it, so text that starts with one of its characters (`1. 1st`, `# #tag`, a code line
// indented inside a list) is not matched inside it.

const LEAD = /^(?:[ \t]*(?:>[ \t]?|[-+*][ \t]+|\d{1,9}[.)][ \t]+|\[[ xX]\][ \t]+))*[ \t]*(?:#{1,6}(?:[ \t]+|$))?/;
const PUNCT = /^[!-/:-@[-`{-~]$/;   // what a backslash escapes: ASCII punctuation
const ENTITY = /&(?:#(\d{1,7})|#[xX]([0-9a-fA-F]{1,6})|([A-Za-z][A-Za-z0-9]{1,31}));/y;
const NAMED = {
  amp: '&', lt: '<', gt: '>', quot: '"', apos: "'", nbsp: '\u00a0', copy: '©', reg: '®', trade: '™', hellip: '…', mdash: '—', ndash: '–',
  lsquo: '‘', rsquo: '’', ldquo: '“', rdquo: '”', laquo: '«', raquo: '»', times: '×', deg: '°', middot: '·', bull: '•', sect: '§', para: '¶',
};

/** The one character an escape or an entity at md[k] stands for, with its length; null for neither, or for an entity it does not know. */
function decoded(md, k) {
  if (md[k] === '\\') return PUNCT.test(md[k + 1] ?? '') ? { ch: md[k + 1], len: 2 } : null;
  if (md[k] !== '&') return null;
  ENTITY.lastIndex = k;
  const m = ENTITY.exec(md), code = m && (m[1] ? +m[1] : m[2] ? parseInt(m[2], 16) : 0);
  const ch = !m ? null : code ? (code < 0x10000 ? String.fromCharCode(code) : null) : NAMED[m[3]];
  return ch ? { ch, len: m[0].length } : null;
}

/** How many markdown characters at md[j] stand for rendered[i]: an escape or entity that decodes to it, unless the raw text goes on
 *  matching (code: `` `&amp;` ``); the character itself; or none. */
function take(rendered, i, md, j) {
  const d = decoded(md, j);
  if (d && d.ch === rendered[i] && !(md[j] === rendered[i] && i + 1 < rendered.length && md[j + 1] === rendered[i + 1])) return d.len;
  return md[j] === rendered[i] ? 1 : 0;
}

const LINKISH = /[\\`!\]]/g;
/** Markup no rendered character comes from, as [start, end) in order: `](destination "title")` and `][label]`, from a picture's `![`;
 *  none inside inline code or at an escaped bracket. One pass forward, so a line full of them stays linear. */
function links(md) {
  const out = [], unclosed = new Set(), closes = new Map();   // backtick run lengths with no run as long after them; close()'s answers
  let pic = -1;
  LINKISH.lastIndex = 0;
  for (let m; (m = LINKISH.exec(md));) {
    const i = m.index;
    if (md[i] === '\\') LINKISH.lastIndex = i + 2;   // an escaped character is text
    else if (md[i] === '`') {   // a code span, passed whole where a run as long closes it
      let n = 1, k = -1;
      while (md[i + n] === '`') n++;
      for (let j = unclosed.has(n) ? -1 : md.indexOf('`', i + n); j >= 0 && k < 0; j = md.indexOf('`', j)) {
        const at = j;
        while (md[j] === '`') j++;
        if (j - at === n) k = j;
      }
      if (k < 0) unclosed.add(n);
      LINKISH.lastIndex = k < 0 ? i + n : k;
    } else if (md[i] === '!') { if (md[i + 1] === '[') pic = i; }   // a picture shows no text, so its alt text is markup too
    else {
      const end = md[i + 1] === '(' ? close(md, i + 2, closes) : md[i + 1] === '[' ? md.indexOf(']', i + 2) + 1 : 0;
      if (end > 0) { out.push([pic >= 0 ? pic : i, end]); LINKISH.lastIndex = end; }
      pic = -1;
    }
  }
  return out;
}

const SPECIAL = /[\\"'()]/g;
/** Just past the `)` that closes a destination opened before md[k]: an `<address>` and a title quoted after a space are passed whole,
 *  escapes too, and parentheses nest; 0 when nothing closes it (no link). A regex finds each candidate, so a picture's base64 is one step.
 *  `closes` keeps the answer for each `(` the scan passed, which a scan from just after it would reach the same way, so a line of `](`
 *  that never close is scanned once. */
function close(md, k, closes) {
  if (md[k] !== '<' && closes.has(k - 1)) return closes.get(k - 1);
  if (md[k] === '<' && !(k = md.indexOf('>', k) + 1)) return 0;
  const open = [];
  SPECIAL.lastIndex = k;
  for (let depth = 1, m; (m = SPECIAL.exec(md));) {
    const c = m[0], at = m.index;
    if (c === '\\') SPECIAL.lastIndex = at + 2;
    else if (c === '(') { depth++; open.push(at); }
    else if (c === ')') { if (!--depth) return at + 1; closes.set(open.pop(), at + 1); }
    else if (/\s/.test(md[at - 1])) { const e = md.indexOf(c, at + 1); if (e < 0) break; SPECIAL.lastIndex = e + 1; }
  }
  for (const at of open) closes.set(at, 0);
  return 0;
}

/** Each rendered character's markdown [from, to) when matching starts at md[s], `dead` ranges passed whole; one not found sits where the
 *  last match ended. A character not found from an offset is not found from any later one, so it is looked for once: the line stays linear. */
function greedy(rendered, md, s, dead) {
  const from = [], to = [], missing = new Map();
  let k = s, missed = 0, d = 0;
  for (let i = 0; i < rendered.length; i++) {
    while (d < dead.length && dead[d][1] <= k) d++;
    let j = k, len = 0;
    if (!(missing.get(rendered[i]) <= k)) {
      for (let e = d; j < md.length; j++) {
        if (e < dead.length && j >= dead[e][0]) { j = dead[e++][1] - 1; continue; }
        if ((len = take(rendered, i, md, j))) break;
      }
      if (!len) missing.set(rendered[i], k);
    }
    if (len) { from.push(j); to.push(k = j + len); } else { from.push(k); to.push(k); missed++; }
  }
  return { from, to, missed };
}

/** The match from the furthest point in the leading markup the whole line still matches from (each point back matches if it does),
 *  with link markup passed whole unless matching without that leaves fewer characters unmatched. */
function align(rendered, md) {
  const lead = LEAD.exec(md)[0].length, dead = links(md);
  let pick = null;
  for (const skip of dead.length ? [dead, []] : [[]]) {
    let lo = 0, hi = lead, best = null;
    while (lo <= hi) {
      const mid = (lo + hi) >> 1, g = greedy(rendered, md, mid, skip);
      if (g.missed) hi = mid - 1; else { best = g; lo = mid + 1; }
    }
    best ??= greedy(rendered, md, 0, skip);
    if (!pick || best.missed < pick.missed) pick = best;
    if (!pick.missed) break;
  }
  return pick;
}

/** Where rendered offset `col` lies in the markdown line: as a range's `start`, before the character there (inside any markup before
 *  it); otherwise after the character before it, as the formatted view types (a line's start: after its leading markup). An empty
 *  rendered line is the end of its markup. */
export function toMarkdown(rendered, md, col, start = false) {
  if (!rendered) return md.length;
  const { from, to } = align(rendered, md), c = Math.max(0, Math.min(col, rendered.length));
  return (start && c < rendered.length) || !c ? from[c] : to[c - 1];
}

/** The rendered offset markdown `offset` lies at: after every character it is past the end of, so a place on markup with no rendered
 *  character (`**`, a link's address, `## `) moves to the nearest rendered place before it, and the inverse of toMarkdown. */
export function toRendered(rendered, md, offset) {
  const { from, to } = align(rendered, md);
  let c = 0;
  while (c < rendered.length && from[c] < offset && to[c] <= offset) c++;
  return c;
}

/** A line's check, which crosses the bridge in place of its text (an embedded picture's line can be 85 MB): FNV-1a over its UTF-16
 *  code units, the same in ViewSelection.cs value for value. */
export function lineHash(s) {
  let h = 2166136261;
  for (let i = 0; i < s.length; i++) h = Math.imul(h ^ s.charCodeAt(i), 16777619) >>> 0;
  return h;
}

/** Line `n` of `text`, counted from 1 and split at \r\n, \r or \n as the line numbers count (line-map.js linesIn) and the source
 *  box does (ViewSelection.cs), without its break; null past either end. */
export function lineText(text, n) {
  if (!(n >= 1)) return null;
  const eol = /\r\n|\r|\n/g;
  let start = 0;
  for (let i = 1; i < n; i++) { if (!eol.exec(text)) return null; start = eol.lastIndex; }
  const m = eol.exec(text);
  return text.slice(start, m ? m.index : text.length);
}
