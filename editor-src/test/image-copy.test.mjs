// Copy image, the editor's half (image-copy.js): which pictures it is offered for, the
// size a picture is drawn at, and what the canvas step hands the host. Nothing here
// draws: the image, the canvas and the reader are stand-ins shaped like the browser's,
// so each decision is pinned under node. The host's half is ImageCopyTests.

import { test } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import {
  canCopy, pictureKind, drawSize, fitsCanvas, copyPicture, postCopy, remember, pictureFor, MAX_SIDE, MAX_AREA,
} from '../src/image-copy.js';

const PAGE = 'https://markdownmidget.invalid';
const DOC = 'https://mdm-doc.invalid';
const PNG_URI = 'data:image/png;base64,iVBORw0KGgo=';
const SVG_URI = 'data:image/svg+xml;base64,PHN2Zy8+';

/** An <img> as the browser leaves it once loaded: `src` resolved, natural and displayed size. */
const img = (src, over = {}) => ({
  currentSrc: src, src, complete: true, naturalWidth: 120, naturalHeight: 60, width: 120, height: 60, isConnected: true, ...over,
});

/** A canvas stand-in recording what was drawn and how it was encoded; `blob` is what toBlob hands back. */
function fakeCanvas(blob, log) {
  return (width, height) => {
    log.canvas = { width, height };
    return {
      getContext: (kind) => ({ drawImage: (...args) => { log.drawn = { kind, args }; } }),
      toBlob: (done, type) => { log.type = type; setTimeout(() => done(blob)); },
    };
  };
}

// A FileReader stand-in: asynchronous, as real readers are.
const reader = () => ({
  readAsDataURL(blob) { setTimeout(() => { this.result = `data:image/png;base64,${blob.payload}`; this.onload(); }); },
});

const options = (log, blob = { size: 10, payload: 'UE5H' }, over = {}) => ({
  pageOrigin: PAGE, docOrigin: DOC, ceiling: 1000, makeCanvas: fakeCanvas(blob, log), makeReader: reader,
  loadImage: (src) => { log.loaded = src; return Promise.resolve({ fresh: src, naturalWidth: 120, naturalHeight: 60 }); }, ...over,
});

test('embedded and linked pictures that have loaded are offered Copy image; remote ones never are', () => {
  assert.equal(pictureKind(PNG_URI, PAGE, DOC), 'embedded');
  assert.equal(pictureKind(`${DOC}/images/x.png`, PAGE, DOC), 'linked');
  assert.equal(pictureKind(`${PAGE}/logo.png`, PAGE, DOC), 'linked');   // a relative picture in an untitled document
  for (const src of [PNG_URI, SVG_URI, `${DOC}/images/x.png`, `${PAGE}/logo.png`]) assert.equal(canCopy(img(src), PAGE, DOC), true, src);
  for (const src of ['https://example.com/x.png', 'http://example.com/x.png', `${DOC}/x.png`.replace('mdm-doc', 'mdm-doc2'), 'file:///C:/x.png', 'not a url']) {
    assert.equal(pictureKind(src, PAGE, DOC), 'remote', src);
    assert.equal(canCopy(img(src), PAGE, DOC), false, src);
  }
  assert.equal(canCopy(img(`${DOC}/images/x.png`), PAGE, null), false, 'no document folder: the document host is nobody\'s');
});

test('a picture still loading, one that failed to load, or one gone from the document is not offered Copy image', () => {
  assert.equal(canCopy(img(PNG_URI, { complete: false }), PAGE, DOC), false);
  assert.equal(canCopy(img(PNG_URI, { naturalWidth: 0, naturalHeight: 0 }), PAGE, DOC), false);   // broken: complete, no size
  assert.equal(canCopy(img(PNG_URI, { isConnected: false }), PAGE, DOC), false);
  assert.equal(canCopy(null, PAGE, DOC), false);
});

test('a raster picture is drawn at its natural size, whatever size it is shown at', () => {
  assert.deepEqual(drawSize(img(PNG_URI, { width: 600, height: 300 })), { width: 120, height: 60 });
});

test('an SVG with a size of its own is drawn at it; one with none (Chromium\'s 300x150 default box) at its displayed size', () => {
  assert.deepEqual(drawSize(img(SVG_URI, { naturalWidth: 200, naturalHeight: 100, width: 400, height: 200 })), { width: 200, height: 100 });
  assert.deepEqual(drawSize(img(SVG_URI, { naturalWidth: 300, naturalHeight: 150, width: 640, height: 320 })), { width: 640, height: 320 });
  assert.deepEqual(drawSize(img(`${DOC}/a/Pic.SVG`, { naturalWidth: 150, naturalHeight: 150, width: 90.4, height: 90.4 })), { width: 90, height: 90 });
  // The same default box on a raster picture is its real size.
  assert.deepEqual(drawSize(img(PNG_URI, { naturalWidth: 300, naturalHeight: 150, width: 640, height: 320 })), { width: 300, height: 150 });
});

test('the canvas limits: a side up to 32767 pixels and an area up to 16384 squared, as HELP states them', () => {
  const help = readFileSync(new URL('../../HELP.md', import.meta.url), 'utf8').replace(/\s+/g, ' ');
  const n = (v) => v.toLocaleString('en-US');
  assert.ok(help.includes(`wider or taller than ${n(MAX_SIDE)} pixels, or more than ${n(Math.sqrt(MAX_AREA))} × ${n(Math.sqrt(MAX_AREA))} pixels in all`));
  assert.equal(fitsCanvas({ width: MAX_SIDE, height: 1 }), true);
  assert.equal(fitsCanvas({ width: MAX_SIDE + 1, height: 1 }), false);
  assert.equal(fitsCanvas({ width: 1, height: MAX_SIDE + 1 }), false);
  assert.equal(fitsCanvas({ width: 16384, height: 16384 }), true);
  assert.equal(MAX_AREA, 16384 * 16384);
  assert.equal(fitsCanvas({ width: 16385, height: 16384 }), false);
  assert.equal(fitsCanvas({ width: 0, height: 10 }), false);
});

test('an embedded picture is drawn as shown, at its draw size, and handed over as PNG with the menu\'s token', async () => {
  const log = {};
  const shown = img(PNG_URI);
  const message = await copyPicture(shown, 7, options(log));
  assert.deepEqual(message, { type: 'imageCopy', token: 7, png: 'UE5H' });
  assert.equal(log.loaded, undefined, 'no second load for a picture that cannot taint the canvas');
  assert.deepEqual(log.canvas, { width: 120, height: 60 });
  assert.equal(log.drawn.kind, '2d');
  assert.deepEqual(log.drawn.args, [shown, 0, 0, 120, 60]);
  assert.equal(log.type, 'image/png');
});

test('a linked picture on the document host is loaded again with CORS and that copy is drawn, so the canvas stays readable', async () => {
  const log = {};
  const message = await copyPicture(img(`${DOC}/images/x.png`), 3, options(log));
  assert.equal(log.loaded, `${DOC}/images/x.png?mdm-copy=3`);   // a URL of its own: Blink reuses a repeat CORS load without asking the host
  assert.deepEqual(log.drawn.args[0], { fresh: `${DOC}/images/x.png?mdm-copy=3`, naturalWidth: 120, naturalHeight: 60 });
  assert.equal(message.png, 'UE5H');
});

test('a reloaded picture is drawn at the reload\'s own size, and the canvas limits are checked on it', async () => {
  const reload = (naturalWidth, naturalHeight) => ({ loadImage: (src) => Promise.resolve({ src, naturalWidth, naturalHeight }) });
  const log = {};
  await copyPicture(img(`${DOC}/x.png`), 4, options(log, undefined, reload(80, 40)));   // the file was cropped since it was shown
  assert.deepEqual(log.canvas, { width: 80, height: 40 });
  assert.deepEqual(log.drawn.args.slice(1), [0, 0, 80, 40]);
  const big = {};
  assert.deepEqual(await copyPicture(img(`${DOC}/x.png`), 4, options(big, undefined, reload(40000, 30))),
    { type: 'imageCopy', token: 4, refused: 'canvas', width: 40000, height: 30 });
  assert.equal(big.canvas, undefined);
  // The default-box rule still takes the size shown: an SVG with no size of its own.
  const svg = {};
  await copyPicture(img(`${DOC}/a.svg`, { naturalWidth: 300, naturalHeight: 150, width: 640, height: 320 }), 4, options(svg, undefined, reload(300, 150)));
  assert.deepEqual(svg.canvas, { width: 640, height: 320 });
  assert.deepEqual(await copyPicture(img(`${DOC}/x.png`), 4, options({}, undefined, reload(0, 0))), { type: 'imageCopy', token: 4, refused: 'unreadable' });
});

test('a right-click\'s token names its picture until the next right-click; no other token names one', () => {
  const [a, b] = [img(PNG_URI), img(SVG_URI)];
  const first = remember(a);
  assert.equal(pictureFor(first), a);
  const second = remember(b);
  assert.notEqual(second, first);
  assert.equal(pictureFor(second), b);
  assert.equal(pictureFor(first), null);
  assert.equal(pictureFor(0), null);
});

test('past the canvas limits nothing is drawn and the size is reported', async () => {
  const log = {};
  const message = await copyPicture(img(PNG_URI, { naturalWidth: 40000, naturalHeight: 30 }), 1, options(log));
  assert.deepEqual(message, { type: 'imageCopy', token: 1, refused: 'canvas', width: 40000, height: 30 });
  assert.equal(log.canvas, undefined);
});

test('a PNG past the picture ceiling is refused; exactly the ceiling goes', async () => {
  assert.deepEqual(await copyPicture(img(PNG_URI), 2, options({}, { size: 1001, payload: 'x' })), { type: 'imageCopy', token: 2, refused: 'tooLarge' });
  assert.equal((await copyPicture(img(PNG_URI), 2, options({}, { size: 1000, payload: 'eA==' }))).png, 'eA==');
  // No ceiling from the host (the page started without one): nothing is refused for size.
  assert.equal((await copyPicture(img(PNG_URI), 2, options({}, { size: 1001, payload: 'eA==' }, { ceiling: null }))).png, 'eA==');
});

test('every failure on the way is a refusal the host can word, never a throw or a hang', async () => {
  const unreadable = { type: 'imageCopy', token: 5, refused: 'unreadable' };
  const fails = (over, blob) => copyPicture(img(`${DOC}/x.png`), 5, options({}, blob, over));
  assert.deepEqual(await fails({ loadImage: () => Promise.reject(new Error('404')) }), unreadable);
  assert.deepEqual(await fails({}, null), unreadable);   // toBlob gave nothing: out of memory, or a canvas too big for this engine
  assert.deepEqual(await fails({ makeCanvas: () => ({ getContext: () => null }) }), unreadable);
  assert.deepEqual(await fails({ makeCanvas: () => ({ getContext: () => ({ drawImage() {} }), toBlob() { throw new DOMException('tainted', 'SecurityError'); } }) }), unreadable);
  assert.deepEqual(await fails({ makeReader: () => ({ readAsDataURL() { this.onerror(); } }) }), unreadable);
  assert.deepEqual(await copyPicture(img('https://example.com/x.png'), 5, options({})), unreadable);
  assert.deepEqual(await copyPicture(null, 5, options({})), unreadable);
});

test('a PNG the bridge refuses is followed by a small refusal, so the host always hears back', () => {
  const sent = [];
  const refuseBig = (m) => { sent.push(m); return !m.png; };
  assert.equal(postCopy(refuseBig, { type: 'imageCopy', token: 4, png: 'big' }), true);
  assert.deepEqual(sent[1], { type: 'imageCopy', token: 4, refused: 'unreadable' });
  const thrown = [];
  assert.equal(postCopy((m) => { thrown.push(m); throw new Error('dead'); }, { type: 'imageCopy', token: 4, png: 'big' }), false);
  assert.equal(thrown.length, 2);
  const once = [];
  assert.equal(postCopy((m) => { once.push(m); return true; }, { type: 'imageCopy', token: 4, png: 'ok' }), true);
  assert.equal(once.length, 1);
});
