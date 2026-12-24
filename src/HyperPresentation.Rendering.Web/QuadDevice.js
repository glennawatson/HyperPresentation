// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

// Passes each call of a quad device to the module that made its state. The WebGL 2 and WebGPU modules each put their own functions
// in the state they return, so the program has one set of calls for both.

/** The floats of one edge of an outline: where it starts and where it ends, each as x then y. */
const edgeFloats = 4;

/** Where an edge's end is among its floats, as x; its y follows. */
const edgeEndAt = 2;

/** The bytes of a float, which is also the boundary floats must sit on to be read in place. */
const floatBytes = 4;

/** The bytes of one pixel a canvas gives back: red, green, blue, then alpha. */
const pixelBytes = 4;

/** Where alpha is in a pixel a canvas gives back. */
const alphaAt = 3;

/**
 * The least width and height of the outline filler's canvas. A glyph is seldom larger, so the canvas is made once and
 * seldom grown.
 */
const fillerFirstEdge = 64;

/**
 * Says whether a device's context is lost.
 * @param {object} state The device's state.
 * @returns {boolean} Whether the browser took the context away.
 */
export function isLost(state) {
    return state.api.isLost(state);
}

/**
 * Sizes a device's canvas.
 * @param {object} state The device's state.
 * @param {number} width The width in pixels.
 * @param {number} height The height in pixels.
 */
export function resize(state, width, height) {
    state.api.resize(state, width, height);
}

/**
 * Makes a texture.
 * @param {object} state The device's state.
 * @param {number} width The width in pixels.
 * @param {number} height The height in pixels.
 * @returns {number} The texture's number.
 */
export function createTexture(state, width, height) {
    return state.api.createTexture(state, width, height);
}

/**
 * Reads the program's memory where it is, with no copy. Such a view is only good until the program next runs, and both GPU
 * interfaces copy what they are handed before they return, so it is never kept. A runtime that gives no view gives a copy.
 * @param {object} memory The program's memory.
 * @returns {Uint8Array} The bytes.
 */
function viewOf(memory) {
    return memory._unsafe_create_view ? memory._unsafe_create_view() : memory.slice();
}

/**
 * Fills a texture with pixels.
 * @param {object} state The device's state.
 * @param {number} id The texture's number.
 * @param {number} width The width in pixels.
 * @param {number} height The height in pixels.
 * @param {number} stride The bytes from one row to the next.
 * @param {object} pixels The pixels, in the program's memory.
 */
export function uploadTexture(state, id, width, height, stride, pixels) {
    state.api.uploadTexture(state, id, width, height, stride, viewOf(pixels));
}

/**
 * Lets a texture go.
 * @param {object} state The device's state.
 * @param {number} id The texture's number.
 */
export function deleteTexture(state, id) {
    state.api.deleteTexture(state, id);
}

/**
 * Starts a frame with the corners of every quad it draws.
 * @param {object} state The device's state.
 * @param {object} vertices The corners, in the program's memory.
 */
export function beginFrame(state, vertices) {
    state.api.beginFrame(state, viewOf(vertices));
}

/**
 * Clears what is being drawn into.
 * @param {object} state The device's state.
 * @param {number} argb The colour, as alpha, red, green and blue in one number.
 */
export function clear(state, argb) {
    state.api.clear(state, argb);
}

/**
 * Starts drawing into the layer, a picture kept apart from the frame.
 * @param {object} state The device's state.
 */
export function beginLayer(state) {
    state.api.beginLayer(state);
}

/**
 * Ends the layer and goes back to drawing into the frame.
 * @param {object} state The device's state.
 */
export function endLayer(state) {
    state.api.endLayer(state);
}

/**
 * Keeps drawing inside a rectangle.
 * @param {object} state The device's state.
 * @param {number} left The left edge in pixels.
 * @param {number} top The top edge in pixels.
 * @param {number} width The width in pixels, or a negative number to draw anywhere.
 * @param {number} height The height in pixels.
 */
export function setScissor(state, left, top, width, height) {
    state.api.setScissor(state, left, top, width, height);
}

/**
 * Draws quads with a texture.
 * @param {object} state The device's state.
 * @param {number} texture The texture's number.
 * @param {boolean} smooth Whether the texture is smoothed when it is scaled.
 * @param {number} first The first corner to draw.
 * @param {number} count The number of corners.
 */
export function draw(state, texture, smooth, first, count) {
    state.api.draw(state, texture, smooth, first, count);
}

/**
 * Ends a frame. The first frame a device ends leaves a mark in the page's timeline, so start-up is measured to what a person
 * sees.
 * @param {object} state The device's state.
 */
export function endFrame(state) {
    state.api.endFrame(state);
    if (!state.shown) {
        state.shown = true;
        performance.mark('hyperpresentation-first-frame');
    }
}

/**
 * Opens an outline filler: text hands the page a glyph's outline as straight edges, and the page fills it with a canvas kept
 * in memory and hands back how much of each pixel is covered. A browser fills a path in native code, which the program cannot.
 * @returns {object} The filler, which has no canvas until it first fills.
 */
export function coverageOpen() {
    return { context: null, width: 0, height: 0 };
}

/**
 * Makes the path of an outline from its edges.
 * @param {Float32Array} points The edges, each as four floats: its start and its end.
 * @param {number} shiftX How far to move the outline across.
 * @param {number} shiftY How far to move the outline down.
 * @returns {Path2D} The path.
 */
function pathOf(points, shiftX, shiftY) {
    const path = new Path2D();
    let endX = NaN;
    let endY = NaN;
    for (let at = 0; at < points.length; at += edgeFloats) {
        const startX = points[at] + shiftX;
        const startY = points[at + 1] + shiftY;

        // An edge that does not start where the last one ended starts a new outline.
        if (startX !== endX || startY !== endY) {
            path.moveTo(startX, startY);
        }

        endX = points[at + edgeEndAt] + shiftX;
        endY = points[at + edgeEndAt + 1] + shiftY;
        path.lineTo(endX, endY);
    }

    return path;
}

/**
 * Fills an outline and gives how much of each pixel it covers.
 * @param {object} filler The filler.
 * @param {object} edges The outline's edges, in the program's memory.
 * @param {number} shiftX How far to move the outline across.
 * @param {number} shiftY How far to move the outline down.
 * @param {number} width The width to fill, in pixels.
 * @param {number} height The height to fill, in pixels.
 * @param {object} coverage Receives a byte for each pixel, in the program's memory.
 * @returns {boolean} Whether the outline was filled, which it is not in a browser that gives no canvas in memory.
 */
export function coverageFill(filler, edges, shiftX, shiftY, width, height, coverage) {
    if (!filler.context || filler.width < width || filler.height < height) {
        filler.width = Math.max(filler.width, width, fillerFirstEdge);
        filler.height = Math.max(filler.height, height, fillerFirstEdge);

        // The pixels are read back after every fill, so the browser is told to keep the canvas in memory and not on the GPU.
        filler.context = new OffscreenCanvas(filler.width, filler.height).getContext('2d', { willReadFrequently: true });
        if (!filler.context) {
            return false;
        }
    }

    // The edges are read where the program keeps them. Floats are read in place when they sit on a boundary of four bytes.
    const bytes = viewOf(edges);
    const points = bytes.byteOffset % floatBytes === 0
        ? new Float32Array(bytes.buffer, bytes.byteOffset, Math.floor(bytes.length / floatBytes))
        : new Float32Array(bytes.slice().buffer);
    const context = filler.context;
    context.clearRect(0, 0, width, height);
    context.fill(pathOf(points, shiftX, shiftY), 'nonzero');

    // The fill is opaque black, so a pixel's alpha is how much of it the outline covers.
    const pixels = context.getImageData(0, 0, width, height).data;
    const direct = !!coverage._unsafe_create_view;
    const covered = direct ? coverage._unsafe_create_view() : new Uint8Array(width * height);
    for (let at = 0, alpha = alphaAt; at < covered.length; at++, alpha += pixelBytes) {
        covered[at] = pixels[alpha];
    }

    // A runtime that gives no view of its memory is handed the coverage to copy in.
    if (!direct) {
        coverage.set(covered);
    }

    return true;
}

/**
 * Waits for the GPU to finish what it was given.
 * @param {object} state The device's state.
 * @returns {Promise<void>} A promise that settles when the frame last drawn can be read back.
 */
export function settle(state) {
    return state.api.settle(state);
}

/**
 * Reads back the pixels of the last frame.
 * @param {object} state The device's state.
 * @param {object} destination Receives the pixels, in the program's memory.
 */
export function readPixels(state, destination) {
    state.api.readPixels(state, destination);
}

/**
 * Lets a device and everything it made go.
 * @param {object} state The device's state.
 */
export function dispose(state) {
    state.api.dispose(state);
}
