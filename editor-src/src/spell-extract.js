// Extracts the checkable text of the document as one plain string plus a segment
// map back to ProseMirror positions. The HOST does the actual spell checking
// (Windows Spell Checking API) — this is the editor's half of the round-trip,
// proven in the de-risk spike: positions round-trip exactly across headings,
// lists, tables, links, blockquotes, and mark-split words.
//
// Code is skipped structurally (code blocks, front matter and inlineCode marks), which is
// what makes "Skip Spell Check in Code" exact rather than heuristic. A "\n" gap
// is inserted between blocks and around skipped runs so the checker never sees
// two unrelated fragments glued into one fake word.
//
// `html` is the raw text of each html node holding a comment, for the host to read the document's words to ignore from
// (IgnoreComments.cs). Code holds no html node, so none comes from code.

/**
 * @param {Node} doc ProseMirror document
 * @param {boolean} includeCode when true, code text is checked too
 * @returns {{plain: string, segs: {plainStart:number, pmPos:number, len:number}[], html: string[]}}
 */
export function extractSpellText(doc, includeCode) {
  let plain = '';
  const segs = [];
  const html = [];
  let needGap = false;

  const pushText = (text, pos) => {
    if (needGap) { plain += '\n'; needGap = false; }
    segs.push({ plainStart: plain.length, pmPos: pos, len: text.length });
    plain += text;
  };

  doc.descendants((node, pos) => {
    if (node.type.spec.code) {
      if (!includeCode) { needGap = true; return false; }
      // Code block text is one text child; positions inside it are pos+1 based.
      node.forEach((child, offset) => {
        if (child.isText) { needGap = true; pushText(child.text, pos + 1 + offset); }
      });
      needGap = true;
      return false;
    }
    if (node.isBlock) {
      if (plain.length) needGap = true;
      return undefined;
    }
    if (node.isText) {
      const isCode = node.marks.some((m) => m.type.name === 'inlineCode');
      if (isCode && !includeCode) { needGap = true; return undefined; }
      pushText(node.text, pos);
    } else if (node.type.name === 'html' && String(node.attrs.value).includes('<!--')) {
      html.push(String(node.attrs.value));
    }
    return undefined;
  });

  return { plain, segs, html };
}
