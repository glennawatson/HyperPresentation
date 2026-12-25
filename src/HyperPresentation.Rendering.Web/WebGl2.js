// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

// The page's half of the WebGL 2 quad device. Every function takes the state that create returns, so the module keeps nothing itself.
// The program calls create here and reaches the rest through the state, by way of QuadDevice.js.

/** The bytes of one vertex: x, y, u and v as floats, then the colour as four bytes. */
const vertexBytes = 20;

/** The floats of a vertex's place, and of its place in the texture. */
const pairFloats = 2;

/** Where a vertex's place in the texture starts among its bytes, after the two floats of its place. */
const textureOffset = 8;

/** Where a vertex's colour starts among its bytes, after its four floats. */
const colourOffset = 16;

/** The bytes of a vertex's colour. */
const colourBytes = 4;

/** The numbers the shader's inputs are bound at: a vertex's place, its place in the texture, and its colour. */
const inputs = { position: 0, texture: 1, colour: 2 };

/** The texture number of a solid fill. */
const whiteTexture = 0;

/** The texture number of the layer that fades as one. */
const layerTexture = -1;

/** The bytes of one pixel. */
const pixelBytes = 4;

/** Where the red, blue and alpha of a pixel are, as the GPU hands a pixel back; green is at 1. */
const channels = { red: 0, blue: 2, alpha: 3 };

/** The most a channel of a colour holds. */
const channelMost = 255;

/** How far each channel of a colour given as 0xAARRGGBB is shifted. */
const shifts = { alpha: 24, red: 16, green: 8 };

/** The one pixel of the texture a solid fill draws with: opaque white. */
const whitePixel = [channelMost, channelMost, channelMost, channelMost];

/** The shader that places each corner in the frame and hands on its colour and its place in the texture. */
const vertexSource = `#version 300 es
layout(location = 0) in vec2 aPosition;
layout(location = 1) in vec2 aTexture;
layout(location = 2) in vec4 aColor;
uniform vec2 uFrame;
uniform float uFlip;
out vec2 vTexture;
out vec4 vColor;
void main() {
    vTexture = vec2(aTexture.x, mix(aTexture.y, 1.0 - aTexture.y, uFlip));
    vColor = aColor;
    gl_Position = vec4((aPosition.x * 2.0 / uFrame.x) - 1.0, 1.0 - (aPosition.y * 2.0 / uFrame.y), 0.0, 1.0);
}`;

/**
 * The shader that colours each pixel. Tiles are premultiplied BGRA uploaded as if they were RGBA, so red and blue change places
 * as they are sampled.
 */
const fragmentSource = `#version 300 es
precision mediump float;
in vec2 vTexture;
in vec4 vColor;
uniform sampler2D uTile;
uniform float uSwap;
out vec4 color;
void main() {
    vec4 tile = texture(uTile, vTexture);
    color = mix(tile, tile.bgra, uSwap) * vColor;
}`;

/**
 * Compiles a shader.
 * @param {WebGL2RenderingContext} gl The context.
 * @param {number} kind Whether it is a vertex or a fragment shader.
 * @param {string} source The shader's source.
 * @returns {WebGLShader} The shader.
 */
function compile(gl, kind, source) {
    const shader = gl.createShader(kind);
    gl.shaderSource(shader, source);
    gl.compileShader(shader);
    if (!gl.getShaderParameter(shader, gl.COMPILE_STATUS)) {
        const reason = gl.getShaderInfoLog(shader);
        gl.deleteShader(shader);
        throw new Error(`The WebGL shader did not compile: ${reason}`);
    }

    return shader;
}

/**
 * Makes a texture that is not smoothed and does not repeat.
 * @param {WebGL2RenderingContext} gl The context.
 * @param {number} width The width in pixels.
 * @param {number} height The height in pixels.
 * @param {Uint8Array} pixels The pixels, or null to leave the texture empty.
 * @returns {WebGLTexture} The texture.
 */
function makeTexture(gl, width, height, pixels) {
    const texture = gl.createTexture();
    gl.bindTexture(gl.TEXTURE_2D, texture);
    gl.texImage2D(gl.TEXTURE_2D, 0, gl.RGBA, width, height, 0, gl.RGBA, gl.UNSIGNED_BYTE, pixels);
    gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_WRAP_S, gl.CLAMP_TO_EDGE);
    gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_WRAP_T, gl.CLAMP_TO_EDGE);
    gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_MIN_FILTER, gl.NEAREST);
    gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_MAG_FILTER, gl.NEAREST);
    return texture;
}

/**
 * Links the program of the two shaders.
 * @param {WebGL2RenderingContext} gl The context.
 * @returns {WebGLProgram} The program.
 */
function link(gl) {
    const program = gl.createProgram();
    const vertex = compile(gl, gl.VERTEX_SHADER, vertexSource);
    const fragment = compile(gl, gl.FRAGMENT_SHADER, fragmentSource);
    gl.attachShader(program, vertex);
    gl.attachShader(program, fragment);
    gl.linkProgram(program);
    gl.deleteShader(vertex);
    gl.deleteShader(fragment);
    if (!gl.getProgramParameter(program, gl.LINK_STATUS)) {
        throw new Error(`The WebGL program did not link: ${gl.getProgramInfoLog(program)}`);
    }

    return program;
}

/**
 * Makes the device of a canvas.
 * @param {HTMLCanvasElement} canvas The canvas.
 * @param {boolean} keepsFrame Whether a frame stays readable after it is shown, which costs the browser a copy.
 * @returns {object} The device's state, or null when the browser gives the canvas no WebGL 2 context.
 */
export function create(canvas, keepsFrame) {
    const gl = canvas.getContext('webgl2', { alpha: true, premultipliedAlpha: true, antialias: false, depth: false, stencil: false, preserveDrawingBuffer: keepsFrame });
    if (!gl) {
        return null;
    }

    const program = link(gl);
    const state = {
        canvas,
        gl,
        program,
        frame: gl.getUniformLocation(program, 'uFrame'),
        flip: gl.getUniformLocation(program, 'uFlip'),
        swap: gl.getUniformLocation(program, 'uSwap'),
        array: gl.createVertexArray(),
        buffer: gl.createBuffer(),
        bufferBytes: 0,
        white: makeTexture(gl, 1, 1, new Uint8Array(whitePixel)),
        textures: new Map(),
        nextTexture: 1,
        layer: null,
        layerTarget: null,
        layerWidth: 0,
        layerHeight: 0,
        lost: false,
        onLost: null,
        api,
    };
    state.onLost = event => {
        event.preventDefault();
        state.lost = true;
    };
    canvas.addEventListener('webglcontextlost', state.onLost);

    gl.bindVertexArray(state.array);
    gl.bindBuffer(gl.ARRAY_BUFFER, state.buffer);
    gl.enableVertexAttribArray(inputs.position);
    gl.vertexAttribPointer(inputs.position, pairFloats, gl.FLOAT, false, vertexBytes, 0);
    gl.enableVertexAttribArray(inputs.texture);
    gl.vertexAttribPointer(inputs.texture, pairFloats, gl.FLOAT, false, vertexBytes, textureOffset);
    gl.enableVertexAttribArray(inputs.colour);
    gl.vertexAttribPointer(inputs.colour, colourBytes, gl.UNSIGNED_BYTE, true, vertexBytes, colourOffset);
    gl.bindVertexArray(null);
    return state;
}

/**
 * Finds what a texture number draws: the white texel, the fade layer, or a tile.
 * @param {object} state The device's state.
 * @param {number} texture The texture's number.
 * @returns {WebGLTexture} The texture, or nothing when the number names none.
 */
function textureOf(state, texture) {
    if (texture === whiteTexture) {
        return state.white;
    }

    return texture === layerTexture ? state.layer : state.textures.get(texture);
}

/**
 * Says whether the device's context is lost.
 * @param {object} state The device's state.
 * @returns {boolean} Whether the browser took the context away.
 */
export function isLost(state) {
    return state.lost || state.gl.isContextLost();
}

/**
 * Sizes the canvas. A canvas is cleared when its size is set, so a size that has not changed is left alone.
 * @param {object} state The device's state.
 * @param {number} width The width in pixels.
 * @param {number} height The height in pixels.
 */
export function resize(state, width, height) {
    if (state.canvas.width !== width) {
        state.canvas.width = width;
    }

    if (state.canvas.height !== height) {
        state.canvas.height = height;
    }
}

/**
 * Makes an empty texture for a tile.
 * @param {object} state The device's state.
 * @param {number} width The width in pixels.
 * @param {number} height The height in pixels.
 * @returns {number} The texture's number.
 */
export function createTexture(state, width, height) {
    const id = state.nextTexture;
    state.nextTexture++;
    state.textures.set(id, makeTexture(state.gl, width, height, null));
    return id;
}

/**
 * Fills a texture with pixels. The pixels arrive as bytes of the program's memory, which are only good for this call. The GPU
 * copies them before it returns.
 * @param {object} state The device's state.
 * @param {number} id The texture's number.
 * @param {number} width The width in pixels.
 * @param {number} height The height in pixels.
 * @param {number} stride The bytes from one row to the next.
 * @param {Uint8Array} pixels The pixels.
 */
export function uploadTexture(state, id, width, height, stride, pixels) {
    const texture = state.textures.get(id);
    if (!texture) {
        return;
    }

    const gl = state.gl;
    gl.bindTexture(gl.TEXTURE_2D, texture);
    gl.pixelStorei(gl.UNPACK_ALIGNMENT, 1);
    gl.pixelStorei(gl.UNPACK_ROW_LENGTH, stride / pixelBytes);
    gl.texSubImage2D(gl.TEXTURE_2D, 0, 0, 0, width, height, gl.RGBA, gl.UNSIGNED_BYTE, pixels);
    gl.pixelStorei(gl.UNPACK_ROW_LENGTH, 0);
}

/**
 * Lets a texture go.
 * @param {object} state The device's state.
 * @param {number} id The texture's number.
 */
export function deleteTexture(state, id) {
    const texture = state.textures.get(id);
    if (texture) {
        state.gl.deleteTexture(texture);
        state.textures.delete(id);
    }
}

/**
 * Starts a frame with the corners of every quad it draws. The GPU's buffer is made again only when the corners outgrow it.
 * @param {object} state The device's state.
 * @param {Uint8Array} vertices The corners.
 */
export function beginFrame(state, vertices) {
    const gl = state.gl;
    const width = state.canvas.width;
    const height = state.canvas.height;
    gl.bindFramebuffer(gl.FRAMEBUFFER, null);
    gl.viewport(0, 0, width, height);
    gl.disable(gl.SCISSOR_TEST);
    gl.enable(gl.BLEND);
    gl.blendFunc(gl.ONE, gl.ONE_MINUS_SRC_ALPHA);
    gl.useProgram(state.program);
    gl.uniform2f(state.frame, width, height);
    gl.activeTexture(gl.TEXTURE0);
    gl.bindVertexArray(state.array);
    gl.bindBuffer(gl.ARRAY_BUFFER, state.buffer);
    if (vertices.byteLength > state.bufferBytes) {
        gl.bufferData(gl.ARRAY_BUFFER, vertices, gl.DYNAMIC_DRAW);
        state.bufferBytes = vertices.byteLength;
    } else if (vertices.byteLength > 0) {
        gl.bufferSubData(gl.ARRAY_BUFFER, 0, vertices);
    }
}

/**
 * Clears what is being drawn into to a colour, premultiplied on the way.
 * @param {object} state The device's state.
 * @param {number} argb The colour, as 0xAARRGGBB.
 */
export function clear(state, argb) {
    const gl = state.gl;
    const alpha = ((argb >>> shifts.alpha) & channelMost) / channelMost;
    const red = ((argb >>> shifts.red) & channelMost) / channelMost;
    const green = ((argb >>> shifts.green) & channelMost) / channelMost;
    const blue = (argb & channelMost) / channelMost;
    gl.clearColor(red * alpha, green * alpha, blue * alpha, alpha);
    const clipped = gl.isEnabled(gl.SCISSOR_TEST);
    gl.disable(gl.SCISSOR_TEST);
    gl.clear(gl.COLOR_BUFFER_BIT);
    if (clipped) {
        gl.enable(gl.SCISSOR_TEST);
    }
}

/**
 * Starts drawing into the layer, a transparent picture the size of the frame.
 * @param {object} state The device's state.
 */
export function beginLayer(state) {
    const gl = state.gl;
    const width = state.canvas.width;
    const height = state.canvas.height;
    if (!state.layer || state.layerWidth !== width || state.layerHeight !== height) {
        if (state.layer) {
            gl.deleteTexture(state.layer);
            gl.deleteFramebuffer(state.layerTarget);
        }

        state.layer = makeTexture(gl, width, height, null);
        state.layerTarget = gl.createFramebuffer();
        gl.bindFramebuffer(gl.FRAMEBUFFER, state.layerTarget);
        gl.framebufferTexture2D(gl.FRAMEBUFFER, gl.COLOR_ATTACHMENT0, gl.TEXTURE_2D, state.layer, 0);
        state.layerWidth = width;
        state.layerHeight = height;
    }

    gl.bindFramebuffer(gl.FRAMEBUFFER, state.layerTarget);
    clear(state, 0);
}

/**
 * Ends the layer and goes back to drawing into the frame.
 * @param {object} state The device's state.
 */
export function endLayer(state) {
    state.gl.bindFramebuffer(state.gl.FRAMEBUFFER, null);
}

/**
 * Limits drawing to a rectangle given from the top left, or lets it reach the whole frame when the width is negative.
 * @param {object} state The device's state.
 * @param {number} left The left edge in pixels.
 * @param {number} top The top edge in pixels.
 * @param {number} width The width in pixels.
 * @param {number} height The height in pixels.
 */
export function setScissor(state, left, top, width, height) {
    const gl = state.gl;
    if (width < 0) {
        gl.disable(gl.SCISSOR_TEST);
        return;
    }

    // WebGL counts a rectangle's lines from the bottom of the frame.
    gl.enable(gl.SCISSOR_TEST);
    gl.scissor(left, state.canvas.height - top - height, width, height);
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
    const gl = state.gl;
    const isLayer = texture === layerTexture;
    const bound = textureOf(state, texture);
    if (!bound) {
        return;
    }

    gl.bindTexture(gl.TEXTURE_2D, bound);
    const filter = smooth ? gl.LINEAR : gl.NEAREST;
    gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_MIN_FILTER, filter);
    gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_MAG_FILTER, filter);

    // The layer was drawn by the GPU, which keeps its first line at the bottom and its colours in their own order.
    gl.uniform1f(state.flip, isLayer ? 1 : 0);
    gl.uniform1f(state.swap, texture > whiteTexture ? 1 : 0);
    gl.drawArrays(gl.TRIANGLES, first, count);
}

/**
 * Ends a frame and hands it to the GPU.
 * @param {object} state The device's state.
 */
export function endFrame(state) {
    const gl = state.gl;
    gl.disable(gl.SCISSOR_TEST);
    gl.bindVertexArray(null);
    gl.flush();
}

/**
 * Waits until the frame last drawn can be read back, which WebGL lets happen at once.
 * @returns {Promise<void>} A promise that is already settled.
 */
export function settle() {
    return Promise.resolve();
}

/**
 * Reads the frame as premultiplied BGRA with the top line first, the layout the CPU backend uses.
 * @param {object} state The device's state.
 * @param {object} destination Receives the pixels, in the program's memory.
 */
export function readPixels(state, destination) {
    const gl = state.gl;
    const width = state.canvas.width;
    const height = state.canvas.height;
    const read = new Uint8Array(width * height * pixelBytes);
    gl.bindFramebuffer(gl.FRAMEBUFFER, null);
    gl.readPixels(0, 0, width, height, gl.RGBA, gl.UNSIGNED_BYTE, read);

    // The GPU hands back RGBA with the bottom line first, so the lines are turned over and red and blue change places.
    const turned = new Uint8Array(read.length);
    const line = width * pixelBytes;
    for (let row = 0; row < height; row++) {
        const from = (height - 1 - row) * line;
        const to = row * line;
        for (let at = 0; at < line; at += pixelBytes) {
            turned[to + at + channels.red] = read[from + at + channels.blue];
            turned[to + at + 1] = read[from + at + 1];
            turned[to + at + channels.blue] = read[from + at + channels.red];
            turned[to + at + channels.alpha] = read[from + at + channels.alpha];
        }
    }

    destination.set(turned);
}

/**
 * Lets the device and everything it made go.
 * @param {object} state The device's state.
 */
export function dispose(state) {
    const gl = state.gl;
    state.canvas.removeEventListener('webglcontextlost', state.onLost);
    for (const texture of state.textures.values()) {
        gl.deleteTexture(texture);
    }

    state.textures.clear();
    if (state.layer) {
        gl.deleteTexture(state.layer);
        gl.deleteFramebuffer(state.layerTarget);
        state.layer = null;
    }

    gl.deleteTexture(state.white);
    gl.deleteBuffer(state.buffer);
    gl.deleteVertexArray(state.array);
    gl.deleteProgram(state.program);
}

/** The functions the program reaches through the state. */
const api = { isLost, resize, createTexture, uploadTexture, deleteTexture, beginFrame, clear, beginLayer, endLayer, setScissor, draw, endFrame, settle, readPixels, dispose };
