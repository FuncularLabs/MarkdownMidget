// Copy Picture, on a picture's right-click menu: the picture drawn to a canvas and
// handed to the host as PNG bytes, which the host puts on the clipboard as a PNG and,
// up to 25 megapixels, a bitmap (ImageCopy.cs). Drawing it is what makes every format
// the view can show, SVG included, come out as one PNG.
//
// A canvas a cross-origin picture was drawn on can't be read back (toBlob throws
// SecurityError). Embedded pictures (data: URIs) and pictures on the page's own
// origin are drawn as shown. A linked picture on the document host (mdm-doc.invalid,
// served by MainWindow.ServeDocumentAsset) was loaded without CORS, so it is loaded
// again with crossOrigin="anonymous", from a URL of its own (?mdm-copy=<token>, which
// the host ignores): Blink reuses an earlier CORS load of the same URL without asking
// the host. That fresh load is drawn, at its own size, so a file changed on disk since
// it was shown copies as it is now. The host already answers with
// Access-Control-Allow-Origin, so nothing on the host changes and how pictures are
// shown doesn't either. Remote pictures are not copied: the menu item is disabled for
// them, as for a picture still loading or one that failed to load.
//
// Chromium draws an animated picture's first frame on a canvas (the default frame,
// as the HTML spec says), not the one on screen: an animated GIF copies its first
// frame. Measured in headless Edge 155.
//
// Pure apart from the seams (loadImage, makeCanvas, makeReader), so each decision is
// tested under node (image-copy.test.mjs).

import { readBase64 } from './file-drop.js';

// Chromium's canvas limits, measured in Edge 155: 16384 x 16384 draws and 16385 x 16385
// doesn't. A side up to 65535 draws there; 32767 is the limit older engines had, kept
// so the answer doesn't depend on the WebView2 version.
export const MAX_SIDE = 32767;
export const MAX_AREA = 16384 * 16384;

const MESSAGE = 'imageCopy';
const srcOf = (img) => img.currentSrc || img.src || '';
const originOf = (src) => { try { return new URL(src).origin; } catch { return null; } };
// Tested on the text, so a picture embedded as a data: URI of many megabytes is never parsed as a URL.
const isEmbedded = (src) => /^(data|blob):/i.test(src);

/** 'embedded' (data: or blob:), 'linked' (the page's origin or the document host's), or 'remote'. */
export function pictureKind(src, pageOrigin, docOrigin) {
  if (isEmbedded(src)) return 'embedded';
  const origin = originOf(src);
  return origin !== null && (origin === pageOrigin || (!!docOrigin && origin === docOrigin)) ? 'linked' : 'remote';
}

/** Whether Copy Picture is offered for `img`: embedded or linked, loaded, and still in the document. */
export function canCopy(img, pageOrigin, docOrigin) {
  return !!img && img.isConnected !== false && img.complete === true && img.naturalWidth > 0
    && pictureKind(srcOf(img), pageOrigin, docOrigin) !== 'remote';
}

// An SVG by its data: type, or by its file's extension, which is how the host picks
// the type it serves (DocAsset.ContentTypeFor).
const isVector = (src) => {
  try { return /^data:image\/svg\+xml[;,]/i.test(src) || /\.svg$/i.test(new URL(src).pathname); } catch { return false; }
};

/**
 * The size a picture is drawn at: the natural size of `source`, what is drawn. An SVG
 * with no size of its own has none, and Chromium reports its default 300 x 150 box
 * fitted to the viewBox's shape (viewBox 100 x 50 gives 300 x 150, 100 x 100 gives
 * 150 x 150). So an SVG reporting 300 wide and at most 150 high, or 150 high and at most
 * 300 wide, is drawn at the size `shown` is shown at: one with no size, and also one
 * whose own size is such a box, which Chromium's numbers can't tell apart.
 */
export function drawSize(source, shown = source) {
  const width = source.naturalWidth, height = source.naturalHeight;
  const defaultBox = (width === 300 && height <= 150) || (height === 150 && width <= 300);
  if (defaultBox && isVector(srcOf(shown)) && shown.width > 0 && shown.height > 0) {
    return { width: Math.round(shown.width), height: Math.round(shown.height) };
  }
  return { width, height };
}

// The picture the newest image menu opened on, by the token that menu was handed. The
// host asks for a copy by that token, so a click never copies another picture.
let menu = { token: 0, img: null };

/** A new token for `img`, the picture an image menu is opening on. */
export function remember(img) {
  menu = { token: menu.token + 1, img };
  return menu.token;
}

/** The picture `token` was handed out for, or null once a later menu has opened. */
export const pictureFor = (token) => (token === menu.token ? menu.img : null);

export const fitsCanvas = ({ width, height }) =>
  width > 0 && height > 0 && width <= MAX_SIDE && height <= MAX_SIDE && width * height <= MAX_AREA;

function loadWithCors(src) {
  return new Promise((resolve, reject) => {
    const image = new Image();
    image.crossOrigin = 'anonymous';
    image.onload = () => resolve(image);
    image.onerror = () => reject(new Error('the picture did not load'));
    image.src = src;
  });
}

function newCanvas(width, height) {
  const canvas = document.createElement('canvas');
  canvas.width = width;
  canvas.height = height;
  return canvas;
}

/**
 * The message for the host: `{type, token, png}` with the PNG's bytes as base64, or
 * `{type, token, refused}` with why not ('canvas' also carries the size). `token` is
 * the one the right-click handed out, echoed so the host can drop a late answer.
 * Never throws: a load that fails or has no size, a canvas that can't be read, a toBlob
 * that gives nothing and a reader that fails are all 'unreadable'. A PNG over `ceiling`
 * bytes (the host's picture ceiling) is 'tooLarge'.
 */
export async function copyPicture(img, token, { pageOrigin, docOrigin, ceiling, loadImage = loadWithCors, makeCanvas = newCanvas, makeReader }) {
  const refuse = (refused, size) => ({ type: MESSAGE, token, refused, ...size });
  if (!canCopy(img, pageOrigin, docOrigin)) return refuse('unreadable');
  try {
    const src = srcOf(img);
    let source = img;
    if (!isEmbedded(src) && originOf(src) === docOrigin) {
      const fresh = new URL(src);
      fresh.searchParams.set('mdm-copy', String(token));
      source = await loadImage(fresh.href);
    }
    const size = drawSize(source, img);
    if (!(size.width > 0 && size.height > 0)) return refuse('unreadable');
    if (!fitsCanvas(size)) return refuse('canvas', size);
    const canvas = makeCanvas(size.width, size.height);
    canvas.getContext('2d').drawImage(source, 0, 0, size.width, size.height);
    const blob = await new Promise((resolve) => canvas.toBlob(resolve, 'image/png'));   // null if it can't encode: then blob.size throws
    if (blob.size > (Number.isSafeInteger(ceiling) ? ceiling : Infinity)) return refuse('tooLarge');
    const png = await readBase64(blob, makeReader);
    return png ? { type: MESSAGE, token, png } : refuse('unreadable');
  } catch (_) {
    return refuse('unreadable');
  }
}

/** Post `message`; if the bridge refuses it (a PNG near the ceiling is a very large
 *  message), post a small refusal instead, so the host always hears back. */
export function postCopy(post, message) {
  const send = (m) => { try { return post(m) !== false; } catch (_) { return false; } };
  return send(message) || send({ type: MESSAGE, token: message.token, refused: 'unreadable' });
}
