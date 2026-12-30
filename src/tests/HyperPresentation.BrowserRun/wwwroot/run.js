// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

// What the checks ask of the page: canvases to draw into, a person's presses and keys, a pixel of a 2D canvas, and the report sent back.

/** How far each channel of a pixel is shifted when it is given as 0xRRGGBBAA. */
const shifts = { red: 24, green: 16, blue: 8 };

/** Where the green, blue and alpha of a pixel are, as a canvas hands a pixel back; red is first. */
const channels = { green: 1, blue: 2, alpha: 3 };

/** The base of hexadecimal. */
const hexadecimal = 16;

/** The digits of a byte in hexadecimal. */
const byteDigits = 2;

/** The times the worker's copy of a file is asked for before the check gives up. */
const copyTries = 50;

/** The milliseconds between two tries for the worker's copy. */
const copyWait = 100;

/** A request with this header is made to fail by the tests' server, as a request fails when the network is down. */
const networkDown = { headers: { 'X-HyperPresentation-Network-Down': '1' } };

/** The microseconds in a second, which is the unit a browser times video in. */
const microsecondsInSecond = 1e6;

/** The pictures a second of the encoded video. */
const encodedFramesASecond = 25;

/** The bits a second the encoder is asked to keep to, which is plenty for pictures of one colour. */
const encodedBitsASecond = 1_000_000;

/** The colours the pictures take turns to be: red, then blue. */
const encodedColours = ['#ff0000', '#0000ff'];

/** The links the page pressed to hand a file to the person, since the watch began. */
let pressedLinks = null;

/** What the page has scheduled on the browser's sound since the watch began. */
let soundNotes = null;

/** The packets of the video last encoded, each with its bytes, its time in seconds and whether it is a key picture. */
let encodedVideo = [];

/**
 * Asks for a WebGL 2 context on a canvas of its own.
 * @returns {string} An empty string when the browser gives one, and otherwise why it does not.
 */
export function webGlRefusal() {
    const canvas = document.createElement('canvas');
    let reason = 'the browser gave no reason';
    canvas.addEventListener('webglcontextcreationerror', event => {
        reason = event.statusMessage || reason;
    });
    return canvas.getContext('webgl2') ? '' : reason;
}

/**
 * Adds a canvas to the page.
 * @param {string} id The canvas's id.
 * @param {number} width The width it is shown at.
 * @param {number} height The height it is shown at.
 */
export function addCanvas(id, width, height) {
    const canvas = document.createElement('canvas');
    canvas.id = id;
    canvas.style.display = 'block';
    canvas.style.width = `${width}px`;
    canvas.style.height = `${height}px`;
    document.body.appendChild(canvas);
}

/**
 * Reads one pixel of a canvas drawn with its 2D context.
 * @param {string} id The canvas's id.
 * @param {number} x The pixel's place across.
 * @param {number} y The pixel's place down.
 * @returns {number} The pixel, as 0xRRGGBBAA.
 */
export function pixelOf(id, x, y) {
    const data = document.getElementById(id).getContext('2d').getImageData(x, y, 1, 1).data;
    return (data[0] << shifts.red) | (data[channels.green] << shifts.green) | (data[channels.blue] << shifts.blue) | data[channels.alpha];
}

/**
 * Finds where a place in a canvas's own pixels is in the browser's window.
 * @param {HTMLCanvasElement} canvas The canvas.
 * @param {number} x The place across, in the canvas's pixels.
 * @param {number} y The place down, in the canvas's pixels.
 * @returns {object} The place, named as a pointer event names it.
 */
function place(canvas, x, y) {
    const box = canvas.getBoundingClientRect();
    return { clientX: box.left + (x * box.width / canvas.width), clientY: box.top + (y * box.height / canvas.height) };
}

/**
 * Presses and lets go of the main button at a place given in the canvas's own pixels.
 * @param {string} id The canvas's id.
 * @param {number} x The place across.
 * @param {number} y The place down.
 */
export function click(id, x, y) {
    const canvas = document.getElementById(id);
    const at = place(canvas, x, y);
    const shared = { bubbles: true, cancelable: true, pointerId: 1, pointerType: 'mouse', isPrimary: true, ...at };
    canvas.dispatchEvent(new PointerEvent('pointermove', { ...shared, buttons: 0 }));
    canvas.dispatchEvent(new PointerEvent('pointerdown', { ...shared, button: 0, buttons: 1 }));
    canvas.dispatchEvent(new PointerEvent('pointerup', { ...shared, button: 0, buttons: 0 }));
}

/**
 * Counts the elements inside a canvas that a selector finds, which are the ones a screen reader is shown.
 * @param {string} id The canvas's id.
 * @param {string} selector The selector.
 * @returns {number} The number of elements.
 */
export function countInside(id, selector) {
    return document.getElementById(id).querySelectorAll(selector).length;
}

/**
 * Uses the first element inside a canvas that a selector finds, as a screen reader does.
 * @param {string} id The canvas's id.
 * @param {string} selector The selector.
 * @returns {boolean} Whether there was an element to use.
 */
export function useInside(id, selector) {
    const element = document.getElementById(id).querySelector(selector);
    if (element) {
        element.click();
    }

    return !!element;
}

/**
 * Reads an attribute of a canvas.
 * @param {string} id The canvas's id.
 * @param {string} name The attribute's name.
 * @returns {string} The attribute, or an empty string when the canvas has none.
 */
export function attributeOf(id, name) {
    return document.getElementById(id).getAttribute(name) ?? '';
}

/**
 * Gets the element that has the keyboard.
 * @returns {string} The element's id, or an empty string when none has the keyboard.
 */
export function keyboardOwner() {
    return document.activeElement?.id ?? '';
}

/**
 * Builds text and commits it in a canvas's text box, as an input method does.
 * @param {string} id The canvas's id.
 * @param {string} building The text while it is being built.
 * @param {string} committed The text that is committed.
 */
export function compose(id, building, committed) {
    const entry = document.getElementById(`${id}-text`);
    entry.dispatchEvent(new CompositionEvent('compositionstart', { data: '' }));
    entry.dispatchEvent(new CompositionEvent('compositionupdate', { data: building }));
    entry.dispatchEvent(new CompositionEvent('compositionend', { data: committed }));
}

/**
 * Takes a canvas's WebGL context away and gives it back, as a browser does when the GPU resets.
 * @param {string} id The canvas's id.
 * @returns {boolean} Whether the browser can do so.
 */
export function loseAndRestoreWebGl(id) {
    const canvas = document.getElementById(id);
    const lose = canvas.getContext('webgl2').getExtension('WEBGL_lose_context');
    if (!lose) {
        return false;
    }

    // A context is only given back once the page has been told it was lost.
    canvas.addEventListener('webglcontextlost', () => setTimeout(() => lose.restoreContext(), 0), { once: true });
    lose.loseContext();
    return true;
}

/**
 * Presses and lets go of a key on a canvas.
 * @param {string} id The canvas's id.
 * @param {string} key The key, as a keyboard event names it.
 */
export function pressKey(id, key) {
    const canvas = document.getElementById(id);
    canvas.dispatchEvent(new KeyboardEvent('keydown', { key, bubbles: true, cancelable: true }));
    canvas.dispatchEvent(new KeyboardEvent('keyup', { key, bubbles: true, cancelable: true }));
}

/**
 * Tells a canvas of one finger going down, moving or lifting, at a place given in the canvas's own pixels.
 * @param {string} id The canvas's id.
 * @param {string} type The pointer event's name.
 * @param {number} finger The finger's number, of which the first is 1.
 * @param {number} x The place across.
 * @param {number} y The place down.
 */
export function touch(id, type, finger, x, y) {
    const canvas = document.getElementById(id);
    const at = place(canvas, x, y);
    const down = type !== 'pointerup';
    const shared = { bubbles: true, cancelable: true, pointerId: finger, pointerType: 'touch', isPrimary: finger === 1 };
    canvas.dispatchEvent(new PointerEvent(type, { ...shared, button: 0, buttons: down ? 1 : 0, ...at }));
}

/**
 * Turns the wheel over a canvas.
 * @param {string} id The canvas's id.
 * @param {number} deltaY How far the wheel turns, in pixels.
 */
export function turnWheel(id, deltaY) {
    document.getElementById(id).dispatchEvent(new WheelEvent('wheel', { deltaY, deltaMode: 0, bubbles: true, cancelable: true }));
}

/**
 * Pastes text into a canvas.
 * @param {string} id The canvas's id.
 * @param {string} text The text.
 */
export function paste(id, text) {
    const data = new DataTransfer();
    data.setData('text/plain', text);

    // Firefox fills a made-up paste from its own data and dataType members, and the others from clipboardData.
    document.getElementById(id).dispatchEvent(new ClipboardEvent('paste', { clipboardData: data, dataType: 'text/plain', data: text, bubbles: true, cancelable: true }));
}

/**
 * Drags a file made here over the canvas and drops it, as a person does from the desktop.
 * @param {string} id The canvas's id.
 * @param {string} name The file's name.
 * @param {string} text What the file holds.
 * @param {number} x The place across, from the canvas's left edge.
 * @param {number} y The place down, from the canvas's top edge.
 * @returns {boolean} Whether the canvas took the drag over, which is what lets a browser drop there.
 */
export function dropFile(id, name, text, x, y) {
    const canvas = document.getElementById(id);
    const bounds = canvas.getBoundingClientRect();
    const data = new DataTransfer();
    data.items.add(new File([text], name, { type: 'text/plain' }));
    const made = type => new DragEvent(type, { dataTransfer: data, clientX: bounds.left + x, clientY: bounds.top + y, bubbles: true, cancelable: true });
    const over = made('dragover');
    canvas.dispatchEvent(over);
    canvas.dispatchEvent(made('drop'));
    return over.defaultPrevented;
}

/**
 * Tells the page its person is leaving.
 * @returns {boolean} Whether the page asked the browser to stop them.
 */
export function leave() {
    const leaving = new Event('beforeunload', { cancelable: true });
    window.dispatchEvent(leaving);
    return leaving.defaultPrevented;
}

/**
 * Moves the page's address as a link or a typed address does.
 * @param {string} where The part of the address after the # to go to.
 */
export function goTo(where) {
    location.hash = where;
}

/**
 * Goes back one step in the page's history, as the back button does.
 */
export function goBack() {
    history.back();
}

/**
 * Reads the part of the page's address that names a place in the app.
 * @returns {string} The part from the # on, or an empty string.
 */
export function addressPlace() {
    return location.hash;
}

/**
 * Writes bytes in hexadecimal, two digits each.
 * @param {Uint8Array} bytes The bytes.
 * @returns {string} The digits.
 */
function hexOf(bytes) {
    return [...bytes].map(byte => byte.toString(hexadecimal).padStart(byteDigits, '0')).join('');
}

/**
 * Asks the page's server for a file.
 * @param {string} path The file's path.
 * @param {number} count The number of bytes to give back.
 * @returns {Promise<string>} The answer's status, a space and the file's first bytes in hexadecimal.
 */
export async function fetchStart(path, count) {
    const answer = await fetch(path);
    const bytes = new Uint8Array(await answer.arrayBuffer()).subarray(0, count);
    return `${answer.status} ${hexOf(bytes)}`;
}

/**
 * Asks the page's server for a file as text.
 * @param {string} path The file's path.
 * @returns {Promise<string>} The text.
 */
export async function fetchText(path) {
    return await (await fetch(path)).text();
}

/**
 * Waits a while.
 * @param {number} milliseconds How long to wait.
 * @returns {Promise<void>} A promise that settles after the wait.
 */
function wait(milliseconds) {
    return new Promise(resolve => setTimeout(resolve, milliseconds));
}

/**
 * Starts the app's worker, loads a file through it, then asks for the file again with the network down.
 * @param {string} path The file's path.
 * @param {string} neverLoaded The path of a file the worker never saw.
 * @returns {Promise<string>} The word "kept" when the worker's copy came back as the file was, and otherwise what went wrong.
 */
export async function keptWithoutNetwork(path, neverLoaded) {
    await navigator.serviceWorker.register('service-worker.js');
    await navigator.serviceWorker.ready;
    if (!navigator.serviceWorker.controller) {
        await new Promise(resolve => navigator.serviceWorker.addEventListener('controllerchange', resolve, { once: true }));
    }

    // A file the worker never saw has no copy, so with the network down it must fail: this shows the network is really down.
    try {
        await fetch(neverLoaded, networkDown);
        return 'a file that was never loaded was answered with the network down';
    } catch {
        // No answer, as wanted.
    }

    const first = await (await fetch(path)).text();

    // The worker keeps its copy after it answers, so the copy may be a moment behind the answer.
    for (let tries = 0; tries < copyTries; tries++) {
        try {
            const copy = await (await fetch(path, networkDown)).text();
            return copy === first ? 'kept' : 'the copy differs from the file';
        } catch {
            await wait(copyWait);
        }
    }

    return 'the file was not kept';
}

/**
 * Stands in the way of a press on a download link, so a check can read what the program handed over and no file lands on the
 * machine that runs the tests.
 */
export function watchDownloads() {
    pressedLinks = [];
    const press = HTMLAnchorElement.prototype.click;
    HTMLAnchorElement.prototype.click = function () {
        if (this.hasAttribute('download')) {
            pressedLinks.push({ name: this.download, address: this.href });
        } else {
            press.call(this);
        }
    };
}

/**
 * Reads what the last pressed download link holds.
 * @returns {Promise<string>} The file's name, a space, and its bytes in hexadecimal; empty when no link was pressed.
 */
export async function lastDownload() {
    const link = pressedLinks?.at(-1);
    if (!link) {
        return '';
    }

    return `${link.name} ${hexOf(new Uint8Array(await (await fetch(link.address)).arrayBuffer()))}`;
}

/**
 * Reads the address the page's head names for a kind of link, such as its manifest or its icon.
 * @param {string} relation The kind of link.
 * @returns {string} The address, or an empty string when the head names none.
 */
export function linkedAddress(relation) {
    return document.querySelector(`link[rel="${relation}"]`)?.getAttribute('href') ?? '';
}

/**
 * Sends a state change while a device is still suspended, then one when it starts.
 * @param {string} address The address of the embedded sound module.
 * @returns {Promise<boolean>} Whether the device was running when the first write was released.
 */
export async function waitsForRunningSound(address) {
    const { soundReady } = await import(address);
    const context = Object.assign(new EventTarget(), { state: 'suspended' });
    const firstWrite = soundReady({ context }).then(() => context.state);
    context.dispatchEvent(new Event('statechange'));
    // Let the first write observe the suspended state if the notification released it.
    await Promise.resolve();
    context.state = 'running';
    context.dispatchEvent(new Event('statechange'));
    return (await firstWrite) === 'running';
}

/**
 * Stands in the way of the browser's own start of a piece of sound, so a check can count what the program scheduled.
 */
export function watchSound() {
    soundNotes = { frames: 0, pieces: 0, rate: 0, channels: 0, ahead: 0 };
    const node = globalThis.AudioBufferSourceNode?.prototype;
    if (!node || node.startUnwatched) {
        return;
    }

    node.startUnwatched = node.start;
    node.start = function (when = 0, ...rest) {
        if (soundNotes && this.buffer) {
            soundNotes.frames += this.buffer.length;
            soundNotes.pieces++;
            soundNotes.rate = this.buffer.sampleRate;
            soundNotes.channels = this.buffer.numberOfChannels;
            soundNotes.ahead = Math.max(soundNotes.ahead, when + this.buffer.duration - this.context.currentTime);
        }

        return node.startUnwatched.call(this, when, ...rest);
    };
}

/**
 * Reads what was scheduled on the browser's sound since the watch began.
 * @returns {string} The frames, pieces, rate and channels scheduled, and the most seconds of sound that waited on the device.
 */
export function soundSeen() {
    const notes = soundNotes ?? { frames: 0, pieces: 0, rate: 0, channels: 0, ahead: 0 };
    return `${notes.frames} ${notes.pieces} ${notes.rate} ${notes.channels} ${notes.ahead}`;
}

/**
 * Finds whether the browser lets this page make sound. A browser that holds sound back leaves the wake pending.
 * @param {number} milliseconds The longest to wait for the device to start.
 * @returns {Promise<boolean>} Whether the sound is running.
 */
export async function soundAwake(milliseconds) {
    // Even a single scheduled piece means the full frame count must be checked.
    if (soundNotes?.pieces) {
        return true;
    }

    const Context = globalThis.AudioContext ?? globalThis.webkitAudioContext;
    if (typeof Context !== 'function') {
        return false;
    }

    const context = new Context();
    await Promise.race([context.resume().catch(() => { }), wait(milliseconds)]);
    const awake = context.state === 'running';

    // Not waited for: a browser that never woke the device leaves its close pending too.
    context.close().catch(() => { });
    return awake;
}

/**
 * Asks the test that opened the browser to make a person's input, which a page cannot make itself: the browser treats what a
 * page makes as not a person's.
 * @param {string} command The input to make.
 * @returns {Promise<string>} The status, a line break and what the input gave. Status 501 says the test has no way to make it.
 */
export async function realInput(command) {
    const answer = await fetch('/input', { method: 'POST', body: command });
    return `${answer.status}\n${await answer.text()}`;
}

/**
 * Finds where a place in a canvas's own pixels is on the page, which is how real input is placed. A person can only press what
 * is on the screen, so the canvas is scrolled into view first.
 * @param {string} id The canvas's id.
 * @param {number} x The place across.
 * @param {number} y The place down.
 * @returns {string} The place, as "x y".
 */
export function pagePointOf(id, x, y) {
    const canvas = document.getElementById(id);
    canvas.scrollIntoView({ block: 'center', inline: 'center' });
    const at = place(canvas, x, y);
    return `${at.clientX} ${at.clientY}`;
}

/**
 * Sends the checks' report to the test that opened the browser.
 * @param {string} text The report.
 * @returns {Promise<void>} A promise that settles when the test has the report.
 */
export async function report(text) {
    await fetch('/report', { method: 'POST', body: text });
}

/**
 * Tells the test that opened the browser that a check is starting, so a run that stops says where. It is not waited for: a
 * check must not depend on the test hearing of it.
 * @param {string} check The check's name.
 */
export function progress(check) {
    fetch('/progress', { method: 'POST', body: check, keepalive: true }).catch(() => { });
}

/**
 * Encodes a short VP8 video with the browser's own encoder: pictures of one colour each, red and blue by turns.
 * @param {number} width The width of the pictures.
 * @param {number} height The height of the pictures.
 * @param {number} frames The number of pictures.
 * @returns {Promise<number>} The number of packets encoded, or -1 in a browser that cannot encode VP8.
 */
export async function encodeVideo(width, height, frames) {
    encodedVideo = [];
    const config = { codec: 'vp8', width, height, bitrate: encodedBitsASecond, framerate: encodedFramesASecond };
    if (typeof globalThis.VideoEncoder !== 'function' || !(await VideoEncoder.isConfigSupported(config)).supported) {
        return -1;
    }

    let failure = null;
    const encoder = new VideoEncoder({
        output: chunk => {
            const bytes = new Uint8Array(chunk.byteLength);
            chunk.copyTo(bytes);
            encodedVideo.push({ bytes, time: chunk.timestamp / microsecondsInSecond, isKey: chunk.type === 'key' });
        },
        error: error => {
            failure = error;
        },
    });
    encoder.configure(config);
    const canvas = new OffscreenCanvas(width, height);
    const context = canvas.getContext('2d');
    for (let at = 0; at < frames; at++) {
        context.fillStyle = encodedColours[at % encodedColours.length];
        context.fillRect(0, 0, width, height);
        const frame = new VideoFrame(canvas, { timestamp: Math.round(at * microsecondsInSecond / encodedFramesASecond) });
        encoder.encode(frame, { keyFrame: at === 0 });
        frame.close();
    }

    await encoder.flush();
    encoder.close();
    if (failure) {
        throw failure;
    }

    return encodedVideo.length;
}

/**
 * Gets the size of an encoded packet.
 * @param {number} index The packet's place in the video.
 * @returns {number} The size in bytes.
 */
export function encodedSize(index) {
    return encodedVideo[index].bytes.length;
}

/**
 * Gets when an encoded packet's picture is shown.
 * @param {number} index The packet's place in the video.
 * @returns {number} The time in seconds.
 */
export function encodedTime(index) {
    return encodedVideo[index].time;
}

/**
 * Says whether an encoded packet's picture needs no other picture.
 * @param {number} index The packet's place in the video.
 * @returns {boolean} Whether it is a key picture.
 */
export function encodedIsKey(index) {
    return encodedVideo[index].isKey;
}

/**
 * Copies an encoded packet into the program's memory.
 * @param {number} index The packet's place in the video.
 * @param {object} destination The program's memory, as long as the packet.
 */
export function readEncoded(index, destination) {
    destination.set(encodedVideo[index].bytes);
}
