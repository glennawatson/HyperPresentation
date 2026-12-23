// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

// The page's half of the WebGPU quad device. Every drawing function takes the state that create returns.

// The bytes of one vertex: x, y, u and v as floats, then the colour as four bytes.
const vertexBytes = 20;

// The texture number of a solid fill, and of the layer that fades as one.
const whiteTexture = 0;
const layerTexture = -1;

// Tiles are premultiplied BGRA, which is the order of a bgra8unorm texture, so they are sampled as they are.
const tileFormat = 'bgra8unorm';

const shaderSource = `
struct Frame { size: vec2f }
struct Corner {
    @builtin(position) position: vec4f,
    @location(0) texture: vec2f,
    @location(1) color: vec4f,
}
@group(0) @binding(0) var<uniform> frame: Frame;
@group(1) @binding(0) var tile: texture_2d<f32>;
@group(1) @binding(1) var tileSampler: sampler;
@vertex
fn vertexMain(@location(0) position: vec2f, @location(1) texture: vec2f, @location(2) color: vec4f) -> Corner {
    var corner: Corner;
    corner.position = vec4f((position.x * 2.0 / frame.size.x) - 1.0, 1.0 - (position.y * 2.0 / frame.size.y), 0.0, 1.0);
    corner.texture = texture;
    corner.color = color;
    return corner;
}
@fragment
fn fragmentMain(corner: Corner) -> @location(0) vec4f {
    return textureSample(tile, tileSampler, corner.texture) * corner.color;
}`;

// A browser gives a GPU device only after a wait, and a window opens without one, so the device asked for while the program
// prepares is kept here for every canvas of the page, as WebGPU means one device to be shared.
let shared = null;

// Asks the browser for its GPU device. Resolves to false when the browser has no WebGPU or gives no adapter.
export async function prepare() {
    if (shared && !shared.lost) {
        return true;
    }

    if (!navigator.gpu) {
        return false;
    }

    try {
        const adapter = await navigator.gpu.requestAdapter();
        if (!adapter) {
            return false;
        }

        const device = await adapter.requestDevice();
        const kept = { device, format: navigator.gpu.getPreferredCanvasFormat(), lost: false };
        device.lost
            .then(async info => {
                kept.lost = true;

                // A device the browser took away is asked for again, and the page is told when there is one, so each window
                // makes its device anew. A device that was destroyed on purpose is not.
                if (info.reason !== 'destroyed' && await prepare()) {
                    globalThis.dispatchEvent(new Event('hyperpresentationgpurestored'));
                }
            })
            .catch(reason => console.error(`HyperPresentation WebGPU: no device after one was lost: ${reason}`));

        // WebGPU reports a call it refuses some time after the call, so the reason goes to the console, where a person can read it.
        device.addEventListener('uncapturederror', event => {
            console.error(`WebGPU refused a call: ${event.error.message}`);
        });
        shared = kept;
        return true;
    } catch {
        return false;
    }
}

function makeTile(state, width, height, usage) {
    const texture = state.device.createTexture({ size: { width, height }, format: usage.format, usage: usage.flags });
    return { texture, view: texture.createView(), groups: [null, null] };
}

// Makes the device of a canvas, or returns null when there is no GPU device or the canvas gives no WebGPU context.
export function create(canvas, keepsFrame) {
    if (!shared || shared.lost) {
        return null;
    }

    const context = canvas.getContext('webgpu');
    if (!context) {
        return null;
    }

    const device = shared.device;
    const format = shared.format;

    // A frame that is to be read back is copied from the canvas's own texture, which the canvas must be told when it is set up.
    context.configure({ device, format, alphaMode: 'premultiplied', usage: GPUTextureUsage.RENDER_ATTACHMENT | (keepsFrame ? GPUTextureUsage.COPY_SRC : 0) });
    const module = device.createShaderModule({ code: shaderSource });
    const pipeline = device.createRenderPipeline({
        layout: 'auto',
        vertex: {
            module,
            entryPoint: 'vertexMain',
            buffers: [{
                arrayStride: vertexBytes,
                attributes: [
                    { shaderLocation: 0, offset: 0, format: 'float32x2' },
                    { shaderLocation: 1, offset: 8, format: 'float32x2' },
                    { shaderLocation: 2, offset: 16, format: 'unorm8x4' },
                ],
            }],
        },
        fragment: {
            module,
            entryPoint: 'fragmentMain',
            targets: [{
                format,
                blend: {
                    color: { srcFactor: 'one', dstFactor: 'one-minus-src-alpha', operation: 'add' },
                    alpha: { srcFactor: 'one', dstFactor: 'one-minus-src-alpha', operation: 'add' },
                },
            }],
        },
        primitive: { topology: 'triangle-list' },
    });
    const frameBuffer = device.createBuffer({ size: 16, usage: GPUBufferUsage.UNIFORM | GPUBufferUsage.COPY_DST });
    const state = {
        canvas,
        context,
        device,
        format,
        gpu: shared,
        pipeline,
        frameBuffer,
        frameGroup: device.createBindGroup({ layout: pipeline.getBindGroupLayout(0), entries: [{ binding: 0, resource: { buffer: frameBuffer } }] }),
        samplers: [
            device.createSampler({ magFilter: 'nearest', minFilter: 'nearest' }),
            device.createSampler({ magFilter: 'linear', minFilter: 'linear' }),
        ],
        vertexBuffer: null,
        vertexBytes: 0,
        white: null,
        textures: new Map(),
        nextTexture: 1,
        layer: null,
        layerWidth: 0,
        layerHeight: 0,
        encoder: null,
        target: null,
        pass: null,
        inLayer: false,
        pendingClear: null,
        scissor: null,
        frameTexture: null,
        keepsFrame,
        kept: null,
        settled: Promise.resolve(),
        api,
    };
    state.white = makeTile(state, 1, 1, { format: tileFormat, flags: GPUTextureUsage.TEXTURE_BINDING | GPUTextureUsage.COPY_DST });
    device.queue.writeTexture({ texture: state.white.texture }, new Uint8Array([255, 255, 255, 255]), { bytesPerRow: 4 }, { width: 1, height: 1 });
    return state;
}

export function isLost(state) {
    return state.gpu.lost;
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
    state.textures.set(id, makeTile(state, width, height, { format: tileFormat, flags: GPUTextureUsage.TEXTURE_BINDING | GPUTextureUsage.COPY_DST }));
    return id;
}

// The pixels arrive as a view of the program's memory, which is only good for this call, so they are copied on the way to the GPU.
export function uploadTexture(state, id, width, height, stride, pixels) {
    const tile = state.textures.get(id);
    if (tile) {
        state.device.queue.writeTexture({ texture: tile.texture }, pixels.slice(), { bytesPerRow: stride, rowsPerImage: height }, { width, height });
    }
}

export function deleteTexture(state, id) {
    const tile = state.textures.get(id);
    if (tile) {
        tile.texture.destroy();
        state.textures.delete(id);
    }
}

function endPass(state) {
    if (state.pass) {
        state.pass.end();
        state.pass = null;
    }
}

function applyScissor(state) {
    const width = state.canvas.width;
    const height = state.canvas.height;
    const clip = state.scissor;
    if (!clip) {
        state.pass.setScissorRect(0, 0, width, height);
        return;
    }

    // A scissor must lie inside what is drawn into, so a clip that hangs over an edge is cut to it.
    const left = Math.min(Math.max(clip.left, 0), width);
    const top = Math.min(Math.max(clip.top, 0), height);
    const right = Math.min(Math.max(clip.left + clip.width, left), width);
    const bottom = Math.min(Math.max(clip.top + clip.height, top), height);
    state.pass.setScissorRect(left, top, right - left, bottom - top);
}

// Gives the pass that draws into the frame or the layer, starting one when none is open. A clear that is waiting is the pass's
// first act, which is how WebGPU clears.
function openPass(state) {
    if (state.pass) {
        return state.pass;
    }

    const clear = state.pendingClear;
    state.pendingClear = null;
    state.pass = state.encoder.beginRenderPass({
        colorAttachments: [{
            view: state.inLayer ? state.layer.view : state.target,
            loadOp: clear ? 'clear' : 'load',
            clearValue: clear ?? { r: 0, g: 0, b: 0, a: 0 },
            storeOp: 'store',
        }],
    });
    state.pass.setPipeline(state.pipeline);
    state.pass.setVertexBuffer(0, state.vertexBuffer);
    state.pass.setBindGroup(0, state.frameGroup);
    applyScissor(state);
    return state.pass;
}

export function beginFrame(state, vertices) {
    const device = state.device;
    const data = vertices.slice();
    if (!state.vertexBuffer || data.byteLength > state.vertexBytes) {
        if (state.vertexBuffer) {
            state.vertexBuffer.destroy();
        }

        state.vertexBytes = Math.max(data.byteLength, vertexBytes * 6);
        state.vertexBuffer = device.createBuffer({ size: state.vertexBytes, usage: GPUBufferUsage.VERTEX | GPUBufferUsage.COPY_DST });
    }

    if (data.byteLength > 0) {
        device.queue.writeBuffer(state.vertexBuffer, 0, data);
    }

    device.queue.writeBuffer(state.frameBuffer, 0, new Float32Array([state.canvas.width, state.canvas.height, 0, 0]));
    state.encoder = device.createCommandEncoder();
    state.frameTexture = state.context.getCurrentTexture();
    state.target = state.frameTexture.createView();
    state.pass = null;
    state.inLayer = false;
    state.pendingClear = null;
    state.scissor = null;
}

// Clears what is being drawn into to a colour given as 0xAARRGGBB, premultiplied on the way.
export function clear(state, argb) {
    const alpha = ((argb >>> 24) & 255) / 255;
    endPass(state);
    state.pendingClear = { r: (((argb >>> 16) & 255) / 255) * alpha, g: (((argb >>> 8) & 255) / 255) * alpha, b: ((argb & 255) / 255) * alpha, a: alpha };
    openPass(state);
}

// Starts drawing into the layer, a transparent picture the size of the frame.
export function beginLayer(state) {
    const width = state.canvas.width;
    const height = state.canvas.height;
    endPass(state);
    if (!state.layer || state.layerWidth !== width || state.layerHeight !== height) {
        if (state.layer) {
            state.layer.texture.destroy();
        }

        state.layer = makeTile(state, width, height, { format: state.format, flags: GPUTextureUsage.TEXTURE_BINDING | GPUTextureUsage.RENDER_ATTACHMENT });
        state.layerWidth = width;
        state.layerHeight = height;
    }

    state.inLayer = true;
    state.pendingClear = { r: 0, g: 0, b: 0, a: 0 };
    openPass(state);
}

export function endLayer(state) {
    endPass(state);
    state.inLayer = false;
}

// Limits drawing to a rectangle given from the top left, or lets it reach the whole frame when the width is negative.
export function setScissor(state, left, top, width, height) {
    state.scissor = width < 0 ? null : { left, top, width, height };
    if (state.pass) {
        applyScissor(state);
    }
}

// Finds what a texture number draws: the white texel, the fade layer, or a tile.
function tileOf(state, texture) {
    if (texture === whiteTexture) {
        return state.white;
    }

    return texture === layerTexture ? state.layer : state.textures.get(texture);
}

export function draw(state, texture, smooth, first, count) {
    const tile = tileOf(state, texture);
    if (!tile) {
        return;
    }

    const filter = smooth ? 1 : 0;
    tile.groups[filter] ??= state.device.createBindGroup({
        layout: state.pipeline.getBindGroupLayout(1),
        entries: [{ binding: 0, resource: tile.view }, { binding: 1, resource: state.samplers[filter] }],
    });
    const pass = openPass(state);
    pass.setBindGroup(1, tile.groups[filter]);
    pass.draw(count, 1, first, 0);
}

export function endFrame(state) {
    // A frame with nothing drawn still opens a pass, so the canvas is given a picture.
    openPass(state);
    endPass(state);
    const copy = state.keepsFrame ? copyFrame(state) : null;
    state.device.queue.submit([state.encoder.finish()]);
    state.encoder = null;
    state.target = null;
    state.frameTexture = null;
    if (copy) {
        state.settled = keepFrame(state, copy);
    }
}

// The browser takes the frame away once it is shown, so a canvas asked to keep its frame has the GPU copy it into a buffer as the
// frame's last command. A line of the copy is padded to a multiple of 256 bytes, as WebGPU requires.
function copyFrame(state) {
    const width = state.canvas.width;
    const height = state.canvas.height;
    const lineBytes = Math.ceil((width * 4) / 256) * 256;
    const buffer = state.device.createBuffer({ size: lineBytes * height, usage: GPUBufferUsage.COPY_DST | GPUBufferUsage.MAP_READ });
    state.encoder.copyTextureToBuffer({ texture: state.frameTexture }, { buffer, bytesPerRow: lineBytes, rowsPerImage: height }, { width, height });
    return { buffer, width, height, lineBytes };
}

// The GPU hands a buffer over only after a wait, so the kept frame is there once the promise this returns is done.
async function keepFrame(state, copy) {
    await copy.buffer.mapAsync(GPUMapMode.READ);
    const mapped = new Uint8Array(copy.buffer.getMappedRange());
    const pixels = new Uint8Array(copy.width * copy.height * 4);
    for (let row = 0; row < copy.height; row++) {
        pixels.set(mapped.subarray(row * copy.lineBytes, (row * copy.lineBytes) + (copy.width * 4)), row * copy.width * 4);
    }

    copy.buffer.unmap();
    copy.buffer.destroy();
    state.kept = pixels;
}

// Resolves when the frame last drawn can be read back.
export function settle(state) {
    return state.settled;
}

// Reads the kept frame as premultiplied BGRA with the top line first, the layout the CPU backend uses. A canvas that keeps no
// frame, or whose frame has not settled, reads as nothing drawn.
export function readPixels(state, destination) {
    const turned = new Uint8Array(state.canvas.width * state.canvas.height * 4);
    const kept = state.kept;
    if (kept?.length === turned.length) {
        turned.set(kept);
        if (state.format !== tileFormat) {
            // A canvas whose own order is RGBA has red and blue change places.
            for (let at = 0; at < turned.length; at += 4) {
                turned[at] = kept[at + 2];
                turned[at + 2] = kept[at];
            }
        }
    }

    destination.set(turned);
}

export function dispose(state) {
    endPass(state);
    for (const tile of state.textures.values()) {
        tile.texture.destroy();
    }

    state.textures.clear();
    if (state.layer) {
        state.layer.texture.destroy();
        state.layer = null;
    }

    state.white.texture.destroy();
    if (state.vertexBuffer) {
        state.vertexBuffer.destroy();
    }

    state.frameBuffer.destroy();
    state.context.unconfigure();
}

// The functions the program reaches through the state.
const api = { isLost, resize, createTexture, uploadTexture, deleteTexture, beginFrame, clear, beginLayer, endLayer, setScissor, draw, endFrame, settle, readPixels, dispose };
