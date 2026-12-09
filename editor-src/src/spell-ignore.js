// Ignore in This Document, the editor's half: the host reads the comments (MDM.htmlComments) and says what to write (IgnoreComments.cs).
import { closeHistory } from '@milkdown/kit/prose/history';

/**
 * The one transaction, its own undo step: the last html node whose value is `expected` takes `value`, or with no `expected` a paragraph
 * holding `value` goes at the end, in place of a trailing empty paragraph, which would save as a stray line. Null when `expected` is gone.
 */
export function ignoreTransaction(state, expected, value) {
  const { doc, schema, tr } = state;
  if (expected) {
    let at = -1;
    doc.descendants((node, pos) => { if (node.type.name === 'html' && node.attrs.value === expected) at = pos; });
    return at < 0 ? null : closeHistory(tr.setNodeMarkup(at, undefined, { ...doc.nodeAt(at).attrs, value }));
  }
  const para = schema.nodes.paragraph.create(null, schema.nodes.html.create({ value }));
  const last = doc.lastChild, end = doc.content.size;
  const empty = last && last.type.name === 'paragraph' && last.content.size === 0;
  return closeHistory(empty ? tr.replaceWith(end - last.nodeSize, end, para) : tr.insert(end, para));
}
