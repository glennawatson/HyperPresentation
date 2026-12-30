// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

// The benchmark page's half of the harness.

/** What a size is reported as when the browser does not tell it. */
const unknown = -1;

/**
 * Reads a value from the page's address.
 * @param {string} name The value's name.
 * @returns {string} The value, or an empty text when the address has none.
 */
export function query(name) {
    return new URLSearchParams(location.search).get(name) ?? '';
}

/**
 * Sends a text to the server that started the page.
 * @param {string} path Where to send it.
 * @param {string} text The text.
 * @returns {Promise<void>} A promise that settles when the server has the text.
 */
export async function send(path, text) {
    await fetch(path, { method: 'POST', body: text });
}

/**
 * Adds a canvas to the page, shown at one pixel of the page for each of its own.
 * @param {string} id The canvas's id.
 * @param {number} width The width in pixels.
 * @param {number} height The height in pixels.
 */
export function addCanvas(id, width, height) {
    const canvas = document.createElement('canvas');
    canvas.id = id;
    canvas.width = width;
    canvas.height = height;
    canvas.style.width = `${width}px`;
    canvas.style.height = `${height}px`;
    document.body.append(canvas);
}

/**
 * Takes a canvas off the page.
 * @param {string} id The canvas's id.
 */
export function removeCanvas(id) {
    document.getElementById(id)?.remove();
}

/**
 * Gathers what the page knows of itself: the browser, its memory, and its start-up. The start-up marks are the page's own: when
 * the script began, and when the runtime was ready to run the program.
 * @returns {string} The facts, as JSON.
 */
export function pageFacts() {
    const marks = {};
    for (const mark of performance.getEntriesByType('mark')) {
        marks[mark.name] = mark.startTime;
    }

    let transferred = 0;
    let decoded = 0;
    for (const resource of performance.getEntriesByType('resource')) {
        transferred += resource.transferSize;
        decoded += resource.decodedBodySize;
    }

    return JSON.stringify({
        userAgent: navigator.userAgent,
        scriptHeapBytes: performance.memory?.usedJSHeapSize ?? unknown,
        programMemoryBytes: globalThis.hyperPresentationRuntime?.Module?.HEAPU8?.buffer.byteLength ?? unknown,
        crossOriginIsolated: globalThis.crossOriginIsolated === true,
        devicePixelRatio: globalThis.devicePixelRatio,
        now: performance.now(),
        marks,
        transferredBytes: transferred,
        decodedBytes: decoded,
    });
}

/**
 * Does nothing, which measures what a call into the page costs by itself.
 */
export function nothing() {
}

/**
 * Gives a value back, which measures what a value costs on its way in and out.
 * @param {number} value The value.
 * @returns {number} The same value.
 */
export function echo(value) {
    return value;
}

/**
 * Measures what a text costs on its way into the page.
 * @param {string} text The text.
 * @returns {number} The text's length.
 */
export function lengthOf(text) {
    return text.length;
}

/**
 * Measures what a view of the program's memory costs when it is only looked at.
 * @param {object} bytes The program's memory.
 * @returns {number} The number of bytes.
 */
export function viewLength(bytes) {
    return bytes.length;
}

/**
 * Measures what a view of the program's memory costs when it is copied.
 * @param {object} bytes The program's memory.
 * @returns {number} The number of bytes copied.
 */
export function viewCopy(bytes) {
    return bytes.slice().length;
}
