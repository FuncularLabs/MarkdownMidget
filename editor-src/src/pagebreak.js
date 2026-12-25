// Page breaks: a paragraph holding only `<!-- pagebreak -->` (or an alias other editors write) starts a new page when the formatted view
// prints. Midget writes only PAGE_BREAK. On screen the paragraph is drawn as a dashed "Page break" line (structure.css, base.css), which
// print hides (print.css). The text is never touched: the marker is the html atom's own value, as html-render.js keeps it.
import { $command, $prose } from '@milkdown/kit/utils';
import { Plugin, PluginKey, NodeSelection, Selection, TextSelection } from '@milkdown/kit/prose/state';
import { Decoration, DecorationSet } from '@milkdown/kit/prose/view';
import { closeHistory } from '@milkdown/kit/prose/history';

export const PAGE_BREAK = '<!-- pagebreak -->';

const COMMENT = /^\s*<!--\s*(?:pagebreak|newpage)\s*-->\s*$/i;
const EMPTY_DIV = /^\s*<div\b([^>]*?)\s*(?:\/>|>\s*<\/div\s*>)\s*$/i;
const BREAK_STYLE = /(?:^|[;\s])(?:page-break-(?:before|after)\s*:\s*always|break-(?:before|after)\s*:\s*page)\s*(?:!important\s*)?(?:;|$)/i;
const BREAK_CLASSES = new Set(['page', 'page-break', 'pagebreak']);
const COMMENTS_ONLY = /^\s*(?:<!--[\s\S]*?-->\s*)+$/;

const attr = (attrs, name) => {
  const m = new RegExp(`(?:^|\\s)${name}\\s*=\\s*(?:"([^"]*)"|'([^']*)'|([^\\s"'>/]+))`, 'i').exec(attrs);
  return m ? (m[1] ?? m[2] ?? m[3]) : null;
};

/** An html value that is a page break: the comment, or an empty div styled or classed as one (Typora, Markdown Monster, HackMD, VS Code). */
export function isPageBreakHtml(value) {
  const text = String(value ?? '');
  if (COMMENT.test(text)) return true;
  const div = EMPTY_DIV.exec(text);
  if (!div) return false;
  const style = attr(div[1], 'style'), cls = attr(div[1], 'class');
  return (style !== null && BREAK_STYLE.test(style.trim()))
    || (cls !== null && cls.split(/\s+/).some((c) => BREAK_CLASSES.has(c.toLowerCase())));
}

/** A paragraph of its own holding only a page break. Code holds no html node, so nothing in code is one. */
export function isPageBreakParagraph(node) {
  return !!node && node.type.name === 'paragraph' && node.childCount === 1
    && node.firstChild.type.name === 'html' && isPageBreakHtml(node.firstChild.attrs.value);
}

// Prints nothing: an empty paragraph, or one holding only comments (a marker, an ignore comment).
const printsNothing = (node) => node.type.name === 'paragraph'
  && node.content.content.every((c) => c.type.name === 'html' && (COMMENTS_ONLY.test(String(c.attrs.value)) || isPageBreakHtml(c.attrs.value)));

const IN_TABLE = new Set(['table', 'table_row', 'table_header_row', 'table_cell', 'table_header']);
const inside = ($pos, test) => { for (let d = $pos.depth; d >= 0; d--) if (test($pos.node(d))) return true; return false; };

/**
 * The block each print break goes before, as positions. The block after a marker, past anything that prints nothing; none for a marker
 * with no printed block before it or after it (no blank first or last page), and none for a marker in a table, where a page can't break.
 */
export function pageBreakTargets(doc) {
  const targets = new Set();
  let printedBefore = false;
  doc.descendants((node, pos) => {
    if (IN_TABLE.has(node.type.name)) { printedBefore = true; return false; }
    if (!node.isTextblock && !(node.isAtom && node.isBlock)) return true;
    if (isPageBreakParagraph(node)) {
      const next = printedBefore ? nextPrinted(doc.resolve(pos)) : null;
      if (next !== null) targets.add(next);
    } else if (!printsNothing(node)) {
      printedBefore = true;
    }
    return false;
  });
  return [...targets].sort((a, b) => a - b);
}

function nextPrinted($at) {
  for (let d = $at.depth, i = $at.index(d) + 1; d >= 0; i = d > 0 ? $at.index(d - 1) + 1 : 0, d--) {
    const parent = $at.node(d);
    for (; i < parent.childCount; i++) if (!printsNothing(parent.child(i))) return $at.posAtIndex(i, d);
  }
  return null;
}

const blocked = ($pos) => inside($pos, (n) => n.type.spec.code || IN_TABLE.has(n.type.name));

/** Whether the selection is somewhere the insert may go: not in code, not in a table. The host greys the menu item out otherwise. */
export const canInsertPageBreak = (state) => !blocked(state.selection.$from) && !blocked(state.selection.$to);

/** The insert's one transaction (its own undo step), or null inside code, in a table, or where no paragraph can go. */
export function pageBreakTransaction(state) {
  const { schema, selection } = state;
  const paragraph = schema.nodes.paragraph, html = schema.nodes.html;
  if (!paragraph || !html || !canInsertPageBreak(state)) return null;
  const marker = () => paragraph.create(null, html.create({ value: PAGE_BREAK }));
  const tr = state.tr;
  let at;   // where the marker goes
  if (selection instanceof NodeSelection && selection.node.isBlock) {
    at = selection.to;
    if (!selection.$to.parent.canReplaceWith(selection.$to.index(), selection.$to.index(), paragraph)) return null;
    tr.insert(at, marker());
  } else {
    if (!selection.empty) tr.deleteSelection();
    const $pos = tr.selection.$from;
    if (!$pos.parent.isTextblock || !$pos.node($pos.depth - 1).canReplaceWith($pos.index($pos.depth - 1), $pos.index($pos.depth - 1), paragraph)) return null;
    const block = $pos.parent, start = $pos.before(), end = $pos.after();
    if (block.type === paragraph && block.content.size === 0) tr.replaceWith(at = start, end, marker());
    else if ($pos.parentOffset === block.content.size) tr.insert(at = end, marker());
    else if ($pos.parentOffset === 0) tr.insert(at = start, marker());
    else tr.split($pos.pos).insert(at = $pos.pos + 1, marker());
  }
  // The caret goes to the start of what follows. An empty paragraph saves as `<br />` unless it ends the document, so one is added only there.
  let caret = Selection.findFrom(tr.doc.resolve(at + marker().nodeSize), 1, true);
  while (caret && isPageBreakParagraph(caret.$from.parent)) caret = Selection.findFrom(tr.doc.resolve(caret.$from.after()), 1, true);   // typing there would unmake it
  if (!caret) caret = TextSelection.create(tr.insert(tr.doc.content.size, paragraph.create()).doc, tr.doc.content.size - 1);
  return closeHistory(tr.setSelection(caret));
}

/** Format ▸ Page Break and Ctrl+Shift+Enter (the host's binding): refused in a read-only view, as by pageBreakTransaction. */
export const insertPageBreakCommand = $command('InsertPageBreak', () => () => (state, dispatch, view) => {
  if (view && !view.editable) return false;
  const tr = pageBreakTransaction(state);
  if (!tr) return false;
  if (dispatch) dispatch(tr.scrollIntoView());
  return true;
});

export const pageBreakKey = new PluginKey('MDM_PAGE_BREAK');

function decorate(doc, printing) {
  const decos = [];
  doc.descendants((node, pos) => {
    if (!node.isTextblock) return true;
    if (isPageBreakParagraph(node)) decos.push(Decoration.node(pos, pos + node.nodeSize, { class: 'mdm-pagebreak' }));
    return false;
  });
  if (printing) for (const pos of pageBreakTargets(doc)) decos.push(Decoration.node(pos, pos + doc.nodeAt(pos).nodeSize, { class: 'mdm-break-before' }));
  return DecorationSet.create(doc, decos);
}

// The marker paragraph Backspace or Delete takes out whole: the one selected or holding the caret, or the one beside the caret.
function markerRange(state, key) {
  const sel = state.selection;
  if (sel instanceof NodeSelection && isPageBreakParagraph(sel.node)) return [sel.from, sel.to];
  const $c = sel.$from;
  if (isPageBreakParagraph($c.parent)) return [$c.before(), $c.after()];
  if (!sel.empty || $c.depth < 1) return null;
  const parent = $c.node($c.depth - 1), i = $c.index($c.depth - 1);
  if (key === 'Backspace' && $c.parentOffset === 0 && i > 0 && isPageBreakParagraph(parent.child(i - 1))) {
    return [$c.before() - parent.child(i - 1).nodeSize, $c.before()];
  }
  if (key === 'Delete' && $c.parentOffset === $c.parent.content.size && i + 1 < parent.childCount && isPageBreakParagraph(parent.child(i + 1))) {
    return [$c.after(), $c.after() + parent.child(i + 1).nodeSize];
  }
  return null;
}

/** The formatted view's marker, its keys and click, and the print breaks while printing. */
export const pageBreak = $prose(() => new Plugin({
  key: pageBreakKey,
  state: {
    init: (_, state) => ({ printing: false, decos: decorate(state.doc, false) }),
    apply: (tr, value, _old, state) => {
      const printing = tr.getMeta(pageBreakKey) ?? value.printing;
      return tr.docChanged || printing !== value.printing ? { printing, decos: decorate(state.doc, printing) } : value;
    },
  },
  props: {
    decorations: (state) => pageBreakKey.getState(state).decos,
    handleKeyDown(view, event) {
      if ((event.key !== 'Backspace' && event.key !== 'Delete') || !view.editable) return false;
      const range = markerRange(view.state, event.key);
      if (!range) return false;
      view.dispatch(view.state.tr.delete(range[0], range[1]).scrollIntoView());
      return true;
    },
    handleClickOn(view, _pos, node, nodePos) {
      const $at = view.state.doc.resolve(nodePos);
      const at = isPageBreakParagraph(node) ? nodePos : node.type.name === 'html' && isPageBreakParagraph($at.parent) ? $at.before() : -1;
      if (at < 0) return false;
      view.dispatch(view.state.tr.setSelection(NodeSelection.create(view.state.doc, at)));
      return true;
    },
  },
}));

// A transaction that changes no text and stays out of the undo history.
const setPrinting = (view, on) => view.dispatch(view.state.tr.setMeta(pageBreakKey, on).setMeta('addToHistory', false));

/** On `beforeprint`: the breaks go on, unless the source view is printing its own text. */
export function beforePrint(view, prefs) { if (view) setPrinting(view, !prefs?.sourceMode); }

/** On `afterprint`. */
export function afterPrint(view) { if (view) setPrinting(view, false); }
