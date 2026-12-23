// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

// Passes each call of a quad device to the module that made its state. The WebGL 2 and WebGPU modules each put their own functions
// in the state they return, so the program has one set of calls for both.

export function isLost(state) {
    return state.api.isLost(state);
}

export function resize(state, width, height) {
    state.api.resize(state, width, height);
}

export function createTexture(state, width, height) {
    return state.api.createTexture(state, width, height);
}

export function uploadTexture(state, id, width, height, stride, pixels) {
    state.api.uploadTexture(state, id, width, height, stride, pixels);
}

export function deleteTexture(state, id) {
    state.api.deleteTexture(state, id);
}

export function beginFrame(state, vertices) {
    state.api.beginFrame(state, vertices);
}

export function clear(state, argb) {
    state.api.clear(state, argb);
}

export function beginLayer(state) {
    state.api.beginLayer(state);
}

export function endLayer(state) {
    state.api.endLayer(state);
}

export function setScissor(state, left, top, width, height) {
    state.api.setScissor(state, left, top, width, height);
}

export function draw(state, texture, smooth, first, count) {
    state.api.draw(state, texture, smooth, first, count);
}

export function endFrame(state) {
    state.api.endFrame(state);
}

export function settle(state) {
    return state.api.settle(state);
}

export function readPixels(state, destination) {
    state.api.readPixels(state, destination);
}

export function dispose(state) {
    state.api.dispose(state);
}
