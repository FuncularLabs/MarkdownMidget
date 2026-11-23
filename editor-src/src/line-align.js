// A line as the formatted view shows it against the markdown line it came from, for the selection the view switch carries
// (line-map.js sourcePlaces and sourceSelection): which markdown characters each rendered character came from, both ways, in UTF-16
// offsets. An in-order greedy match: markup (`**`, `[`, a link's address, a list marker, `> `) is whatever it passes over; a `\*`
// escape or an `&amp;` entity matches the one character it stands for, unless its own characters go on matching, as they do in code,
// which shows them as written: so code maps exactly. The container markup that leads a line (quote, list and heading markers,
// indentation) is passed first, as far as the whole line still matches after it, so text that starts with one of its characters
// (`1. 1st`, `# #tag`, a code line indented inside a list) is not matched inside it.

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

/** Each rendered character's markdown [from, to) when matching starts at md[s]; one not found sits where the last match ended. A
 *  character not found from an offset is not found from any later one, so it is looked for once: the line stays linear. */
function greedy(rendered, md, s) {
  const from = [], to = [], missing = new Map();
  let k = s, all = true;
  for (let i = 0; i < rendered.length; i++) {
    let j = k, len = 0;
    if (!(missing.get(rendered[i]) <= k)) {
      for (; j < md.length && !(len = take(rendered, i, md, j)); j++);
      if (!len) missing.set(rendered[i], k);
    }
    if (len) { from.push(j); to.push(k = j + len); } else { from.push(k); to.push(k); all = false; }
  }
  return { from, to, all };
}

/** The match from the furthest point in the leading markup the whole line still matches from (each point back matches if it does). */
function align(rendered, md) {
  let lo = 0, hi = LEAD.exec(md)[0].length, best = null;
  while (lo <= hi) {
    const mid = (lo + hi) >> 1, g = greedy(rendered, md, mid);
    if (g.all) { best = g; lo = mid + 1; } else hi = mid - 1;
  }
  return best ?? greedy(rendered, md, 0);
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
