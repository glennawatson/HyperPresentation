// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

// The page's half of a video decoder: the browser's own (WebCodecs), which uses the machine's hardware where it can.

/** How far a count of bytes is shifted to give a count of four-byte words. */
const wordShift = 2;

/** The green and alpha of a pixel read as one number, which stay where they are when red and blue change places. */
const greenAndAlpha = 0xff00ff00;

/** The lowest byte of a pixel read as one number. */
const lowByte = 0xff;

/** How far the lowest byte of a pixel is shifted to change places with the byte two above it. */
const farShift = 16;

/** The microseconds in a second, which is the unit a browser times video in. */
const microsecondsInSecond = 1e6;

/** The numbers that tell of one picture of a video: its id, width, height and time. */
const pictureNumbers = 4;

/**
 * Says whether the browser has its own video decoder (WebCodecs), which uses the machine's hardware where it can. Pictures
 * arrive some time after their packets, each drawn to a canvas kept for it and read back as blue, green, red and alpha bytes,
 * which is what the program shows. The program then copies a picture once and converts nothing.
 * @returns {boolean} Whether the browser has the decoder and a canvas in memory to read its pictures from.
 */
export function videoAvailable() {
    return typeof globalThis.VideoDecoder === 'function' && typeof globalThis.OffscreenCanvas === 'function';
}

/**
 * Wakes everything that waits on a decoder.
 * @param {object} video The decoder's state.
 */
function videoWake(video) {
    const waiters = video.waiters;
    video.waiters = [];
    for (const wake of waiters) {
        wake();
    }
}

/**
 * Notes that a decoder failed. The first reason is kept, and nothing is on its way any more.
 * @param {object} video The decoder's state.
 * @param {Error} error Why it failed.
 */
function videoFailed(video, error) {
    video.failure ||= String(error?.message ?? error);
    video.onTheWay = 0;
    videoWake(video);
}

/**
 * Takes a picture the decoder made, and keeps its pixels for the program to copy.
 * @param {object} video The decoder's state.
 * @param {VideoFrame} frame The picture.
 */
function videoArrived(video, frame) {
    const width = frame.displayWidth;
    const height = frame.displayHeight;
    if (!video.canvas || video.canvas.width !== width || video.canvas.height !== height) {
        video.canvas = new OffscreenCanvas(width, height);
        video.context = video.canvas.getContext('2d', { willReadFrequently: true });
    }

    video.context.drawImage(frame, 0, 0, width, height);
    const pixels = video.context.getImageData(0, 0, width, height).data;

    // The canvas gives red first and the program shows blue first, so the two change places. Video has no see-through part, so
    // its colours are the same whether or not they are multiplied by their alpha.
    const words = new Uint32Array(pixels.buffer, pixels.byteOffset, pixels.length >> wordShift);
    for (let at = 0; at < words.length; at++) {
        const word = words[at];
        words[at] = (word & greenAndAlpha) | ((word & lowByte) << farShift) | ((word >>> farShift) & lowByte);
    }

    const id = video.next;
    video.next++;

    // The program's memory takes plain bytes, and the canvas gives the same bytes under another name.
    video.ready.set(id, new Uint8Array(pixels.buffer, pixels.byteOffset, pixels.length));
    video.order.push(id, width, height, frame.timestamp / microsecondsInSecond);
    frame.close();
    video.onTheWay = Math.max(0, video.onTheWay - 1);
    videoWake(video);
}

/**
 * Makes a decoder for one video, and starts asking the browser whether it can decode it. Nothing is decoded until it says yes.
 * @param {string} codec The codec, as the browser names it.
 * @param {number} width The width of the pictures.
 * @param {number} height The height of the pictures.
 * @param {object} description What the codec needs before the first packet, in the program's memory; empty when it needs nothing.
 * @returns {object} The decoder's state.
 */
export function videoOpen(codec, width, height, description) {
    const config = { codec, codedWidth: width, codedHeight: height, optimizeForLatency: true };
    if (description.length > 0) {
        config.description = description.slice();
    }

    const video = { config, ready: new Map(), order: [], next: 1, onTheWay: 0, failure: '', waiters: [], canvas: null, context: null, decoder: null };
    video.supported = VideoDecoder.isConfigSupported(config).then(answer => answer.supported === true, () => false).then(supported => {
        if (supported) {
            video.decoder = new VideoDecoder({ output: frame => videoArrived(video, frame), error: error => videoFailed(video, error) });
            video.decoder.configure(config);
        }

        return supported;
    });
    return video;
}

/**
 * Waits for the browser to say whether it can decode the video.
 * @param {object} video The decoder's state.
 * @returns {Promise<boolean>} Whether it can.
 */
export function videoSupported(video) {
    return video.supported;
}

/**
 * Gives the decoder a packet. Its picture arrives later.
 * @param {object} video The decoder's state.
 * @param {object} data The packet, in the program's memory.
 * @param {number} time When the packet's picture is shown, in seconds.
 * @param {boolean} isKey Whether the picture needs no other picture.
 */
export function videoDecode(video, data, time, isKey) {
    const bytes = data._unsafe_create_view ? data._unsafe_create_view() : data.slice();
    try {
        // The chunk copies the bytes as it is made, so the program's memory is not held.
        video.decoder.decode(new EncodedVideoChunk({ type: isKey ? 'key' : 'delta', timestamp: Math.round(time * microsecondsInSecond), data: bytes }));
        video.onTheWay++;
    } catch (error) {
        videoFailed(video, error);
    }
}

/**
 * Counts the packets whose pictures have not arrived.
 * @param {object} video The decoder's state.
 * @returns {number} The number of pictures on their way.
 */
export function videoOnTheWay(video) {
    return video.onTheWay;
}

/**
 * Reads why the decoder failed.
 * @param {object} video The decoder's state.
 * @returns {string} The reason, or an empty string when it has not failed.
 */
export function videoFailure(video) {
    return video.failure;
}

/**
 * Writes the next picture that arrived into four numbers: its id, width, height and time in seconds.
 * @param {object} video The decoder's state.
 * @param {object} destination Receives the numbers, in the program's memory.
 * @returns {boolean} Whether there was a picture.
 */
export function videoNext(video, destination) {
    if (video.order.length === 0) {
        return false;
    }

    destination.set(new Float64Array(video.order.splice(0, pictureNumbers)));
    return true;
}

/**
 * Copies a picture's pixels into the program's memory and lets the page's copy go.
 * @param {object} video The decoder's state.
 * @param {number} id The picture's id.
 * @param {object} destination The program's memory, as long as the picture.
 */
export function videoCopy(video, id, destination) {
    destination.set(video.ready.get(id));
    video.ready.delete(id);
}

/**
 * Lets a picture go that the program does not show.
 * @param {object} video The decoder's state.
 * @param {number} id The picture's id.
 */
export function videoDrop(video, id) {
    video.ready.delete(id);
}

/**
 * Waits for the decoder to have something to tell.
 * @param {object} video The decoder's state.
 * @returns {Promise<void>} A promise that settles when a picture has arrived, when none is on its way, or when the decoder has failed.
 */
export function videoWait(video) {
    if (video.order.length > 0 || video.onTheWay === 0 || video.failure) {
        return Promise.resolve();
    }

    return new Promise(resolve => video.waiters.push(resolve));
}

/**
 * Has the decoder finish every packet it was given.
 * @param {object} video The decoder's state.
 * @returns {Promise<void>} A promise that settles when every picture on its way has arrived.
 */
export async function videoFinish(video) {
    if (!video.decoder || video.failure) {
        return;
    }

    try {
        await video.decoder.flush();
    } catch (error) {
        videoFailed(video, error);
    }

    video.onTheWay = 0;
}

/**
 * Forgets every picture that arrived and every one on its way.
 * @param {object} video The decoder's state.
 */
function videoForget(video) {
    video.ready.clear();
    video.order = [];
    video.onTheWay = 0;
    videoWake(video);
}

/**
 * Forgets what was given and what arrived, for a move to another place in the video.
 * @param {object} video The decoder's state.
 */
export function videoReset(video) {
    if (video.decoder && video.decoder.state !== 'closed') {
        video.decoder.reset();
        video.decoder.configure(video.config);
    }

    videoForget(video);
}

/**
 * Closes the decoder and lets its pictures go.
 * @param {object} video The decoder's state.
 */
export function videoClose(video) {
    if (video.decoder && video.decoder.state !== 'closed') {
        video.decoder.close();
    }

    videoForget(video);
}
