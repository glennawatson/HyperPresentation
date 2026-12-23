// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

// The page's half of the WebGL 2 quad device. Every function takes the state that create returns, so the module keeps nothing itself.
// The program calls create here and reaches the rest through the state, by way of QuadDevice.js.

// The bytes of one vertex: x, y, u and v as floats, then the colour as four bytes.
const vertexBytes = 20;

// The texture number of a solid fill, and of the layer that fades as one.
const whiteTexture = 0;
const layerTexture = -1;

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

// Tiles are premultiplied BGRA uploaded as if they were RGBA, so red and blue change places as they are sampled.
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

// Makes the device of a canvas, or returns null when the browser gives the canvas no WebGL 2 context.
export function create(canvas, keepsFrame) {
    const gl = canvas.getContext('webgl2', { alpha: true, premultipliedAlpha: true, antialias: false, depth: false, stencil: false, preserveDrawingBuffer: keepsFrame });
    if (!gl) {
        return null;
    }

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
        white: makeTexture(gl, 1, 1, new Uint8Array([255, 255, 255, 255])),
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
    gl.enableVertexAttribArray(0);
    gl.vertexAttribPointer(0, 2, gl.FLOAT, false, vertexBytes, 0);
    gl.enableVertexAttribArray(1);
    gl.vertexAttribPointer(1, 2, gl.FLOAT, false, vertexBytes, 8);
    gl.enableVertexAttribArray(2);
    gl.vertexAttribPointer(2, 4, gl.UNSIGNED_BYTE, true, vertexBytes, 16);
    gl.bindVertexArray(null);
    return state;
}

// Finds what a texture number draws: the white texel, the fade layer, or a tile.
function textureOf(state, texture) {
    if (texture === whiteTexture) {
        return state.white;
    }

    return texture === layerTexture ? state.layer : state.textures.get(texture);
}

export function isLost(state) {
    return state.lost || state.gl.isContextLost();
}

export function resize(state, width, height) {
    if (state.canvas.width !== width) {
        state.canvas.width = width;
    }

    if (state.canvas.height !== height) {
        state.canvas.height = height;
    }
}

export function createTexture(state, width, height) {
    const id = state.nextTexture++;
    state.textures.set(id, makeTexture(state.gl, width, height, null));
    return id;
}

// The pixels arrive as a view of the program's memory, which is only good for this call, so they are copied on the way to the GPU.
export function uploadTexture(state, id, width, height, stride, pixels) {
    const texture = state.textures.get(id);
    if (!texture) {
        return;
    }

    const gl = state.gl;
    gl.bindTexture(gl.TEXTURE_2D, texture);
    gl.pixelStorei(gl.UNPACK_ALIGNMENT, 1);
    gl.pixelStorei(gl.UNPACK_ROW_LENGTH, stride / 4);
    gl.texSubImage2D(gl.TEXTURE_2D, 0, 0, 0, width, height, gl.RGBA, gl.UNSIGNED_BYTE, pixels.slice());
    gl.pixelStorei(gl.UNPACK_ROW_LENGTH, 0);
}

export function deleteTexture(state, id) {
    const texture = state.textures.get(id);
    if (texture) {
        state.gl.deleteTexture(texture);
        state.textures.delete(id);
    }
}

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
    const data = vertices.slice();
    if (data.byteLength > state.bufferBytes) {
        gl.bufferData(gl.ARRAY_BUFFER, data, gl.DYNAMIC_DRAW);
        state.bufferBytes = data.byteLength;
    } else if (data.byteLength > 0) {
        gl.bufferSubData(gl.ARRAY_BUFFER, 0, data);
    }
}

// Clears what is being drawn into to a colour given as 0xAARRGGBB, premultiplied on the way.
export function clear(state, argb) {
    const gl = state.gl;
    const alpha = ((argb >>> 24) & 255) / 255;
    gl.clearColor((((argb >>> 16) & 255) / 255) * alpha, (((argb >>> 8) & 255) / 255) * alpha, ((argb & 255) / 255) * alpha, alpha);
    const clipped = gl.isEnabled(gl.SCISSOR_TEST);
    gl.disable(gl.SCISSOR_TEST);
    gl.clear(gl.COLOR_BUFFER_BIT);
    if (clipped) {
        gl.enable(gl.SCISSOR_TEST);
    }
}

// Starts drawing into the layer, a transparent picture the size of the frame.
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

export function endLayer(state) {
    state.gl.bindFramebuffer(state.gl.FRAMEBUFFER, null);
}

// Limits drawing to a rectangle given from the top left, or lets it reach the whole frame when the width is negative.
export function setScissor(state, left, top, width, height) {
    const gl = state.gl;
    if (width < 0) {
        gl.disable(gl.SCISSOR_TEST);
        return;
    }

    gl.enable(gl.SCISSOR_TEST);
    gl.scissor(left, state.canvas.height - top - height, width, height);
}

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

export function endFrame(state) {
    const gl = state.gl;
    gl.disable(gl.SCISSOR_TEST);
    gl.bindVertexArray(null);
    gl.flush();
}

// Resolves when the frame last drawn can be read back, which WebGL lets happen at once.
export function settle() {
    return Promise.resolve();
}

// Reads the frame as premultiplied BGRA with the top line first, the layout the CPU backend uses.
export function readPixels(state, destination) {
    const gl = state.gl;
    const width = state.canvas.width;
    const height = state.canvas.height;
    const read = new Uint8Array(width * height * 4);
    gl.bindFramebuffer(gl.FRAMEBUFFER, null);
    gl.readPixels(0, 0, width, height, gl.RGBA, gl.UNSIGNED_BYTE, read);
    const turned = new Uint8Array(read.length);
    const line = width * 4;
    for (let row = 0; row < height; row++) {
        const from = (height - 1 - row) * line;
        const to = row * line;
        for (let at = 0; at < line; at += 4) {
            turned[to + at] = read[from + at + 2];
            turned[to + at + 1] = read[from + at + 1];
            turned[to + at + 2] = read[from + at];
            turned[to + at + 3] = read[from + at + 3];
        }
    }

    destination.set(turned);
}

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

// The functions the program reaches through the state.
const api = { isLost, resize, createTexture, uploadTexture, deleteTexture, beginFrame, clear, beginLayer, endLayer, setScissor, draw, endFrame, settle, readPixels, dispose };
