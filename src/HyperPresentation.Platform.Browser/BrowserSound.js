// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

// The page's half of a stream of sound, scheduled on the browser's sound device piece by piece.

/** How close, in seconds, a piece of sound must start to the end of the one before it to be joined to it exactly. */
const soundJoin = 0.02;

/** The longest a stream waits for its device to wake before it plays on unheard, when the browser may be holding sound back. */
const soundWakeMilliseconds = 500;

/** The longest a stream waits for its device to wake when the browser says it lets the page make sound, so the device is only slow. */
const soundAllowedWakeMilliseconds = 5000;

/** The events after which a browser lets a page that was silent make sound. */
const soundGestures = ['pointerdown', 'keydown'];

/** The milliseconds in a second. */
const millisecondsInSecond = 1000;

/**
 * Reads the page's clock, which a stream's own time runs on.
 * @returns {number} The time in seconds.
 */
function soundNow() {
    return performance.now() / millisecondsInSecond;
}

/**
 * Finds the browser's sound device, under either name it goes by.
 * @returns {Function} The device's constructor, or nothing in a browser with no sound.
 */
function soundContext() {
    return globalThis.AudioContext ?? globalThis.webkitAudioContext;
}

/**
 * Says whether the browser can make sound.
 * @returns {boolean} Whether it can.
 */
export function soundAvailable() {
    return typeof soundContext() === 'function';
}

/**
 * Makes the state of a stream of sound, which has no device until it is started.
 * @returns {object} The stream's state.
 */
export function soundOpen() {
    return { context: null, rate: 0, channels: 0, endAt: 0, deviceEnd: 0, sources: new Set(), wake: null };
}

/**
 * Starts a stream on a device of its own.
 * @param {object} sound The stream's state.
 * @param {number} sampleRate The frames a second of the stream.
 * @param {number} channels The channels of the stream.
 * @returns {boolean} Whether the browser gave a device that plays the stream.
 */
export function soundStart(sound, sampleRate, channels) {
    soundClose(sound);
    const Context = soundContext();
    let context;
    try {
        // A device at the stream's own rate plays it as it is. A browser that refuses the rate converts each piece instead.
        context = new Context({ sampleRate, latencyHint: 'playback' });
    } catch {
        try {
            context = new Context({ latencyHint: 'playback' });
            context.createBuffer(channels, 1, sampleRate);
        } catch {
            context?.close().catch(() => { });
            return false;
        }
    }

    sound.context = context;
    sound.rate = sampleRate;
    sound.channels = channels;

    // A browser holds a page's sound back until a person has used the page, and says so by leaving the device asleep.
    sound.wake = () => {
        if (context.state === 'suspended') {
            context.resume().catch(() => { });
        }
    };
    for (const name of soundGestures) {
        document.addEventListener(name, sound.wake, { capture: true, passive: true });
    }

    sound.wake();
    return true;
}

/**
 * Waits for the device to wake. A browser wakes a new device a moment after it is made, and sound given before then is not
 * heard. One that holds sound back for a person never wakes it, so the wait gives up and the stream plays unheard. A browser that
 * says the page may make sound is given longer, as opening the system's sound device can take over a second.
 * @param {object} sound The stream's state.
 * @returns {Promise<void>} A promise that settles once the device is awake, or the wait has given up.
 */
export function soundReady(sound) {
    const context = sound.context;
    const settled = () => context.state === 'running' || context.state === 'closed';
    if (!context || settled()) {
        return Promise.resolve();
    }

    const isAllowed = navigator.getAutoplayPolicy?.('audiocontext') === 'allowed';
    return new Promise(resolve => {
        const done = () => {
            clearTimeout(timer);
            context.removeEventListener('statechange', changed);
            resolve();
        };
        const changed = () => {
            // A queued notification can arrive while the device is still suspended. A write then would lose its samples.
            if (settled()) {
                done();
            }
        };
        const timer = setTimeout(done, isAllowed ? soundAllowedWakeMilliseconds : soundWakeMilliseconds);
        context.addEventListener('statechange', changed);
    });
}

/**
 * Schedules a piece of sound after the pieces before it.
 * @param {object} sound The stream's state.
 * @param {object} samples The piece as floats, a frame's channels side by side, in the program's memory.
 */
export function soundWrite(sound, samples) {
    const context = sound.context;
    if (!context) {
        return;
    }

    const floats = new Float32Array(samples.slice().buffer);
    const frames = Math.floor(floats.length / sound.channels);
    if (frames === 0) {
        return;
    }

    // The stream's own time runs on the page's clock, so a player is paced the same whether the device is awake or asleep.
    const now = soundNow();
    const start = Math.max(sound.endAt, now);
    const duration = frames / sound.rate;
    sound.endAt = start + duration;
    if (context.state !== 'running') {
        sound.deviceEnd = 0;
        return;
    }

    const buffer = context.createBuffer(sound.channels, frames, sound.rate);
    for (let channel = 0; channel < sound.channels; channel++) {
        const data = buffer.getChannelData(channel);
        for (let frame = 0; frame < frames; frame++) {
            data[frame] = floats[(frame * sound.channels) + channel];
        }
    }

    let at = context.currentTime + (start - now);
    if (Math.abs(sound.deviceEnd - at) <= soundJoin) {
        // The two clocks drift apart slowly. A piece joins the one before it on the device's clock, so there is no gap to
        // hear, and the stream's time follows the device by the difference.
        sound.endAt += sound.deviceEnd - at;
        at = sound.deviceEnd;
    }

    const source = context.createBufferSource();
    source.buffer = buffer;
    source.connect(context.destination);
    source.onended = () => {
        source.disconnect();
        sound.sources.delete(source);
    };
    source.start(at);
    sound.deviceEnd = at + duration;
    sound.sources.add(source);
}

/**
 * Reads how much sound is scheduled and not yet played.
 * @param {object} sound The stream's state.
 * @returns {number} The seconds of sound that wait.
 */
export function soundQueued(sound) {
    return sound.context ? Math.max(0, sound.endAt - soundNow()) : 0;
}

/**
 * Reads how long the device takes to make a sound heard.
 * @param {object} sound The stream's state.
 * @returns {number} The delay in seconds, or 0 when the browser does not tell it.
 */
export function soundDelay(sound) {
    const context = sound.context;
    return context ? (context.outputLatency || context.baseLatency || 0) : 0;
}

/**
 * Stops every piece that is scheduled, so the stream is silent at once.
 * @param {object} sound The stream's state.
 */
export function soundFlush(sound) {
    for (const source of sound.sources) {
        source.onended = null;
        try {
            source.stop();
        } catch {
            // A piece that already ended cannot be stopped again.
        }

        source.disconnect();
    }

    sound.sources.clear();
    sound.endAt = 0;
    sound.deviceEnd = 0;
}

/**
 * Stops the stream and lets its device go.
 * @param {object} sound The stream's state.
 */
export function soundClose(sound) {
    const context = sound.context;
    if (!context) {
        return;
    }

    soundFlush(sound);
    for (const name of soundGestures) {
        document.removeEventListener(name, sound.wake, { capture: true });
    }

    sound.wake = null;
    sound.context = null;
    context.close().catch(() => { });
}
