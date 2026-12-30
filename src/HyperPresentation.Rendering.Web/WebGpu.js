// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

// The page's half of the WebGPU quad device. Every drawing function takes the state that create returns.

/** The bytes of one vertex: x, y, u and v as floats, then the colour as four bytes. */
const vertexBytes = 20;

/** How a vertex's bytes are laid out for the shader: its place, its place in the texture, then its colour. */
const vertexLayout = [
    { shaderLocation: 0, offset: 0, format: 'float32x2' },
    { shaderLocation: 1, offset: 8, format: 'float32x2' },
    { shaderLocation: 2, offset: 16, format: 'unorm8x4' },
];

/** The vertices of one quad, which is the least the vertex buffer is made to hold. */
const quadVertices = 6;

/** The texture number of a solid fill. */
const whiteTexture = 0;

/** The texture number of the layer that fades as one. */
const layerTexture = -1;

/** The format of a tile. Tiles are premultiplied BGRA, which is the order of a bgra8unorm texture, so they are sampled as they are. */
const tileFormat = 'bgra8unorm';

/** The bytes of one pixel. */
const pixelBytes = 4;

/** Where blue is in a pixel whose first byte is red, and red in one whose first byte is blue. */
const farChannel = 2;

/** The most a channel of a colour holds. */
const channelMost = 255;

/** How far each channel of a colour given as 0xAARRGGBB is shifted. */
const shifts = { alpha: 24, red: 16, green: 8 };

/** The one pixel of the texture a solid fill draws with: opaque white. */
const whitePixel = [channelMost, channelMost, channelMost, channelMost];

/** The floats of the frame's size as the shader reads it: the width and the height, then padding to the size WebGPU asks for. */
const frameFloats = 4;

/** The bytes of the buffer that holds the frame's size. */
const frameBytes = 16;

/** The bytes a line of a copied frame is padded to a multiple of, as WebGPU requires. */
const copyLineStep = 256;

/** The colour a pass clears to when it is asked for no other: nothing at all. */
const transparent = { r: 0, g: 0, b: 0, a: 0 };

/** The numbers of the groups the shader's inputs are bound in: the frame's size, then a tile and its sampler. */
const groups = { frame: 0, tile: 1 };

/** The shaders that place each corner in the frame and colour each pixel from a tile. */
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

/**
 * The GPU device of the page. A browser gives a GPU device only after a wait, and a window opens without one, so the device
 * asked for while the program prepares is kept here for every canvas of the page, as WebGPU means one device to be shared.
 */
let shared = null;

/**
 * Watches a device, so one the browser takes away is asked for again.
 * @param {object} kept The device as the page keeps it.
 */
function watch(kept) {
    kept.device.lost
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
    kept.device.addEventListener('uncapturederror', event => {
        console.error(`WebGPU refused a call: ${event.error.message}`);
    });
}

/**
 * Asks the browser for its GPU device.
 * @returns {Promise<boolean>} Whether there is a device, which there is not when the browser has no WebGPU or gives no adapter.
 */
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
        watch(kept);
        shared = kept;
        return true;
    } catch {
        return false;
    }
}

/**
 * Makes a texture with its view, and room for the two groups that bind it: one for each way of sampling.
 * @param {object} state The device's state.
 * @param {number} width The width in pixels.
 * @param {number} height The height in pixels.
 * @param {object} usage The texture's format and what it is used for.
 * @returns {object} The texture, its view and its groups.
 */
function makeTile(state, width, height, usage) {
    const texture = state.device.createTexture({ size: { width, height }, format: usage.format, usage: usage.flags });
    return { texture, view: texture.createView(), groups: [null, null] };
}

/**
 * Makes the pipeline that draws quads.
 * @param {GPUDevice} device The GPU device.
 * @param {string} format The format of what is drawn into.
 * @returns {GPURenderPipeline} The pipeline.
 */
function makePipeline(device, format) {
    const module = device.createShaderModule({ code: shaderSource });

    // What is drawn is premultiplied, so it is added to what is there less the part it covers.
    const blend = { srcFactor: 'one', dstFactor: 'one-minus-src-alpha', operation: 'add' };
    return device.createRenderPipeline({
        layout: 'auto',
        vertex: { module, entryPoint: 'vertexMain', buffers: [{ arrayStride: vertexBytes, attributes: vertexLayout }] },
        fragment: { module, entryPoint: 'fragmentMain', targets: [{ format, blend: { color: blend, alpha: blend } }] },
        primitive: { topology: 'triangle-list' },
    });
}

/**
 * Makes the device of a canvas.
 * @param {HTMLCanvasElement} canvas The canvas.
 * @param {boolean} keepsFrame Whether a frame stays readable after it is shown, which costs a copy of every frame.
 * @returns {object} The device's state, or null when there is no GPU device or the canvas gives no WebGPU context.
 */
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
    const pipeline = makePipeline(device, format);
    const frameBuffer = device.createBuffer({ size: frameBytes, usage: GPUBufferUsage.UNIFORM | GPUBufferUsage.COPY_DST });
    const state = {
        canvas,
        context,
        device,
        format,
        gpu: shared,
        pipeline,
        frameBuffer,
        frameGroup: device.createBindGroup({ layout: pipeline.getBindGroupLayout(groups.frame), entries: [{ binding: 0, resource: { buffer: frameBuffer } }] }),
        samplers: [
            device.createSampler({ magFilter: 'nearest', minFilter: 'nearest' }),
            device.createSampler({ magFilter: 'linear', minFilter: 'linear' }),
        ],

        // The frame's size, the colour of a clear and the clip are each kept in one object, so a frame makes no garbage for them.
        frameSize: new Float32Array(frameFloats),
        clearColour: { r: 0, g: 0, b: 0, a: 0 },
        clip: { left: 0, top: 0, width: 0, height: 0 },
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
    device.queue.writeTexture({ texture: state.white.texture }, new Uint8Array(whitePixel), { bytesPerRow: pixelBytes }, { width: 1, height: 1 });
    return state;
}

/**
 * Says whether the page's GPU device is lost.
 * @param {object} state The device's state.
 * @returns {boolean} Whether the browser took the device away.
 */
export function isLost(state) {
    return state.gpu.lost;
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
    state.textures.set(id, makeTile(state, width, height, { format: tileFormat, flags: GPUTextureUsage.TEXTURE_BINDING | GPUTextureUsage.COPY_DST }));
    return id;
}

/**
 * Fills a texture with pixels. The pixels arrive as bytes of the program's memory, which are only good for this call. The queue
 * copies them before it returns.
 * @param {object} state The device's state.
 * @param {number} id The texture's number.
 * @param {number} width The width in pixels.
 * @param {number} height The height in pixels.
 * @param {number} stride The bytes from one row to the next.
 * @param {Uint8Array} pixels The pixels.
 */
export function uploadTexture(state, id, width, height, stride, pixels) {
    const tile = state.textures.get(id);
    if (tile) {
        state.device.queue.writeTexture({ texture: tile.texture }, pixels, { bytesPerRow: stride, rowsPerImage: height }, { width, height });
    }
}

/**
 * Lets a texture go.
 * @param {object} state The device's state.
 * @param {number} id The texture's number.
 */
export function deleteTexture(state, id) {
    const tile = state.textures.get(id);
    if (tile) {
        tile.texture.destroy();
        state.textures.delete(id);
    }
}

/**
 * Ends the pass that is open, when one is.
 * @param {object} state The device's state.
 */
function endPass(state) {
    if (state.pass) {
        state.pass.end();
        state.pass = null;
    }
}

/**
 * Gives the open pass the clip that is set, or the whole of what is drawn into when none is.
 * @param {object} state The device's state.
 */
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

/**
 * Gives the pass that draws into the frame or the layer, starting one when none is open. A clear that is waiting is the pass's
 * first act, which is how WebGPU clears.
 * @param {object} state The device's state.
 * @returns {GPURenderPassEncoder} The pass.
 */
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
            clearValue: clear ?? transparent,
            storeOp: 'store',
        }],
    });
    state.pass.setPipeline(state.pipeline);
    state.pass.setVertexBuffer(0, state.vertexBuffer);
    state.pass.setBindGroup(groups.frame, state.frameGroup);
    applyScissor(state);
    return state.pass;
}

/**
 * Starts a frame with the corners of every quad it draws. The GPU's buffer is made again only when the corners outgrow it.
 * @param {object} state The device's state.
 * @param {Uint8Array} vertices The corners.
 */
export function beginFrame(state, vertices) {
    const device = state.device;
    if (!state.vertexBuffer || vertices.byteLength > state.vertexBytes) {
        if (state.vertexBuffer) {
            state.vertexBuffer.destroy();
        }

        state.vertexBytes = Math.max(vertices.byteLength, vertexBytes * quadVertices);
        state.vertexBuffer = device.createBuffer({ size: state.vertexBytes, usage: GPUBufferUsage.VERTEX | GPUBufferUsage.COPY_DST });
    }

    if (vertices.byteLength > 0) {
        device.queue.writeBuffer(state.vertexBuffer, 0, vertices);
    }

    state.frameSize[0] = state.canvas.width;
    state.frameSize[1] = state.canvas.height;
    device.queue.writeBuffer(state.frameBuffer, 0, state.frameSize);
    state.encoder = device.createCommandEncoder();
    state.frameTexture = state.context.getCurrentTexture();
    state.target = state.frameTexture.createView();
    state.pass = null;
    state.inLayer = false;
    state.pendingClear = null;
    state.scissor = null;
}

/**
 * Clears what is being drawn into to a colour, premultiplied on the way.
 * @param {object} state The device's state.
 * @param {number} argb The colour, as 0xAARRGGBB.
 */
export function clear(state, argb) {
    const alpha = ((argb >>> shifts.alpha) & channelMost) / channelMost;
    const colour = state.clearColour;
    colour.r = (((argb >>> shifts.red) & channelMost) / channelMost) * alpha;
    colour.g = (((argb >>> shifts.green) & channelMost) / channelMost) * alpha;
    colour.b = ((argb & channelMost) / channelMost) * alpha;
    colour.a = alpha;
    endPass(state);
    state.pendingClear = colour;
    openPass(state);
}

/**
 * Starts drawing into the layer, a transparent picture the size of the frame.
 * @param {object} state The device's state.
 */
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
    state.pendingClear = transparent;
    openPass(state);
}

/**
 * Ends the layer and goes back to drawing into the frame.
 * @param {object} state The device's state.
 */
export function endLayer(state) {
    endPass(state);
    state.inLayer = false;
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
    if (width < 0) {
        state.scissor = null;
    } else {
        const clip = state.clip;
        clip.left = left;
        clip.top = top;
        clip.width = width;
        clip.height = height;
        state.scissor = clip;
    }

    if (state.pass) {
        applyScissor(state);
    }
}

/**
 * Finds what a texture number draws: the white texel, the fade layer, or a tile.
 * @param {object} state The device's state.
 * @param {number} texture The texture's number.
 * @returns {object} The texture with its view and groups, or nothing when the number names none.
 */
function tileOf(state, texture) {
    if (texture === whiteTexture) {
        return state.white;
    }

    return texture === layerTexture ? state.layer : state.textures.get(texture);
}

/**
 * Draws quads with a texture. The group that binds a texture is made the first time it is drawn each way, and kept.
 * @param {object} state The device's state.
 * @param {number} texture The texture's number.
 * @param {boolean} smooth Whether the texture is smoothed when it is scaled.
 * @param {number} first The first corner to draw.
 * @param {number} count The number of corners.
 */
export function draw(state, texture, smooth, first, count) {
    const tile = tileOf(state, texture);
    if (!tile) {
        return;
    }

    const filter = smooth ? 1 : 0;
    tile.groups[filter] ??= state.device.createBindGroup({
        layout: state.pipeline.getBindGroupLayout(groups.tile),
        entries: [{ binding: 0, resource: tile.view }, { binding: 1, resource: state.samplers[filter] }],
    });
    const pass = openPass(state);
    pass.setBindGroup(groups.tile, tile.groups[filter]);
    pass.draw(count, 1, first, 0);
}

/**
 * Ends a frame and hands it to the GPU.
 * @param {object} state The device's state.
 */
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

/**
 * Has the GPU copy the frame into a buffer as the frame's last command. The browser takes the frame away once it is shown, so
 * this is how a canvas asked to keep its frame keeps it.
 * @param {object} state The device's state.
 * @returns {object} The buffer, the frame's size and the bytes of one padded line.
 */
function copyFrame(state) {
    const width = state.canvas.width;
    const height = state.canvas.height;
    const lineBytes = Math.ceil((width * pixelBytes) / copyLineStep) * copyLineStep;
    const buffer = state.device.createBuffer({ size: lineBytes * height, usage: GPUBufferUsage.COPY_DST | GPUBufferUsage.MAP_READ });
    state.encoder.copyTextureToBuffer({ texture: state.frameTexture }, { buffer, bytesPerRow: lineBytes, rowsPerImage: height }, { width, height });
    return { buffer, width, height, lineBytes };
}

/**
 * Keeps the pixels of a copied frame, with the padding of each line left out. The GPU hands a buffer over only after a wait.
 * @param {object} state The device's state.
 * @param {object} copy The copy that copyFrame made.
 * @returns {Promise<void>} A promise that settles when the frame is kept.
 */
async function keepFrame(state, copy) {
    await copy.buffer.mapAsync(GPUMapMode.READ);
    const mapped = new Uint8Array(copy.buffer.getMappedRange());
    const line = copy.width * pixelBytes;
    const pixels = new Uint8Array(line * copy.height);
    for (let row = 0; row < copy.height; row++) {
        pixels.set(mapped.subarray(row * copy.lineBytes, (row * copy.lineBytes) + line), row * line);
    }

    copy.buffer.unmap();
    copy.buffer.destroy();
    state.kept = pixels;
}

/**
 * Waits until the frame last drawn can be read back.
 * @param {object} state The device's state.
 * @returns {Promise<void>} A promise that settles when the frame is kept.
 */
export function settle(state) {
    return state.settled;
}

/**
 * Reads the kept frame as premultiplied BGRA with the top line first, the layout the CPU backend uses. A canvas that keeps no
 * frame, or whose frame has not settled, reads as nothing drawn.
 * @param {object} state The device's state.
 * @param {object} destination Receives the pixels, in the program's memory.
 */
export function readPixels(state, destination) {
    const turned = new Uint8Array(state.canvas.width * state.canvas.height * pixelBytes);
    const kept = state.kept;
    if (kept?.length === turned.length) {
        turned.set(kept);
        if (state.format !== tileFormat) {
            // A canvas whose own order is RGBA has red and blue change places.
            for (let at = 0; at < turned.length; at += pixelBytes) {
                turned[at] = kept[at + farChannel];
                turned[at + farChannel] = kept[at];
            }
        }
    }

    destination.set(turned);
}

/**
 * Lets the device's own things go. The page's GPU device is shared, so it stays.
 * @param {object} state The device's state.
 */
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

/** The functions the program reaches through the state. */
const api = { isLost, resize, createTexture, uploadTexture, deleteTexture, beginFrame, clear, beginLayer, endLayer, setScissor, draw, endFrame, settle, readPixels, dispose };
