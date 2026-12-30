// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

// The page's half of a browser window: one canvas, what the page tells it, and what it asks of the page. Every function takes the
// state that attach returns, so the module keeps nothing itself. Events wait in the state as records of six numbers, which the
// program reads in one call when the page tells it there is something to read.

// The program loads this module as it starts, so the mark is where the runtime is up and the app's own start begins.
performance.mark('hyperpresentation-program');

/** The numbers of one event record: its kind, then five values. */
const recordLength = 6;

/** The kinds of record, which BrowserEventKind names in the program. */
const kind = {
    resize: 1,
    pointerDown: 2,
    pointerUp: 3,
    pointerMove: 4,
    pointerLeave: 5,
    pointerCancel: 6,
    wheel: 7,
    keyDown: 8,
    keyUp: 9,
    frame: 10,
    active: 11,
    hidden: 12,
    fullScreen: 13,
    paste: 14,
    preferences: 15,
    contextRestored: 16,
    composition: 17,
    textCommitted: 18,
    closeAsked: 19,
    drop: 20,
    place: 21,
};

/** The bit of each modifier key, as the program reads them. A pinch is told with Control held, as a touchpad's pinch is. */
const modifier = { shift: 1, control: 2, alt: 4, meta: 8 };

/** How often the program is called when nothing happens, so a resting pointer's tool tip can show and a notice can expire. */
const restMilliseconds = 100;

/** The pixels one notch of a wheel scrolls. */
const notchPixels = 100;

/** The lines one notch of a wheel scrolls. */
const notchLines = 3;

/** The units a wheel may report in, as a wheel event numbers them; any other is pixels. */
const wheelMode = { lines: 1, pages: 2 };

/**
 * What one notch with Control held zooms by, as a view that zooms takes it. Two fingers moving apart are told as the notches
 * that zoom by as much as the fingers spread, so what is under them stays under them.
 */
const notchZoom = 1.1;

/** The fingers that scroll and zoom together. */
const twoFingers = 2;

/** The letters the browser keeps with Control or Command held: its paste, which arrives as a clipboard event, and its own commands. */
const browserLetters = new Set(['v', 'r', 'l', 't', 'w', 'n']);

/** The keys the browser keeps: the ones that reload, fill the screen and inspect. */
const browserKeys = new Set(['F5', 'F11', 'F12']);

/** What the person may prefer, each as the media query that says so: dark colours, more contrast and less motion. */
const preferenceQueries = ['(prefers-color-scheme: dark)', '(prefers-contrast: more)', '(prefers-reduced-motion: reduce)'];

/** The bytes of one pixel, which is also the boundary a pixel must sit on to be read as one number. */
const pixelBytes = 4;

/** How far a count of bytes is shifted to give a count of four-byte words. */
const wordShift = 2;

/** The alpha of a pixel read as one number, fully on. */
const opaque = 0xff000000;

/** The green of a pixel read as one number. */
const greenOnly = 0x0000ff00;

/** The lowest byte of a pixel read as one number. */
const lowByte = 0xff;

/** How far the lowest byte of a pixel is shifted to change places with the byte two above it. */
const farShift = 16;

/** How long a saved file's address is kept for the browser to read it, which it starts doing at once. */
const downloadKeptMs = 60000;

/**
 * Reads the place the page's address names: the part after the #, as text.
 * @returns {string} The place. A part that is not well-formed is given as it is written.
 */
function placeOf() {
    const written = location.hash.slice(1);
    try {
        return decodeURIComponent(written);
    } catch {
        return written;
    }
}

/**
 * Reads which modifier keys an event was made with.
 * @param {Event} event The event.
 * @returns {number} The bits of the keys held.
 */
function modifiersOf(event) {
    return (event.shiftKey ? modifier.shift : 0) | (event.ctrlKey ? modifier.control : 0) | (event.altKey ? modifier.alt : 0) | (event.metaKey ? modifier.meta : 0);
}

/**
 * Adds an event record for the program to read.
 * @param {object} state The window's state.
 * @param {number} eventKind The kind of record.
 * @param {number} a The record's first value.
 * @param {number} b The record's second value.
 * @param {number} c The record's third value.
 * @param {number} d The record's fourth value.
 * @param {number} e The record's fifth value.
 */
function push(state, eventKind, a = 0, b = 0, c = 0, d = 0, e = 0) {
    state.events.push(eventKind, a, b, c, d, e);
}

/**
 * Keeps a text for the program to read, since a record holds only numbers.
 * @param {object} state The window's state.
 * @param {string} text The text.
 * @returns {number} The number a record names the text by.
 */
function textIndex(state, text) {
    state.texts.push(text);
    return state.texts.length - 1;
}

/**
 * Calls the program, when it is listening, so it reads what waits.
 * @param {object} state The window's state.
 */
function turn(state) {
    if (state.turn) {
        state.turn();
    }
}

/**
 * Reads how many device pixels the display has for each pixel of the page.
 * @returns {number} The scale.
 */
function scaleOf() {
    return window.devicePixelRatio || 1;
}

/**
 * Keeps the canvas's frame at the size it is shown at in device pixels.
 * @param {object} state The window's state.
 * @returns {boolean} Whether the size or the scale changed.
 */
function measure(state) {
    const box = state.canvas.getBoundingClientRect();
    const scale = scaleOf();
    const width = Math.max(1, Math.round(box.width * scale));
    const height = Math.max(1, Math.round(box.height * scale));
    if (width === state.width && height === state.height && scale === state.scale) {
        return false;
    }

    state.width = width;
    state.height = height;
    state.scale = scale;
    if (state.canvas.width !== width) {
        state.canvas.width = width;
    }

    if (state.canvas.height !== height) {
        state.canvas.height = height;
    }

    return true;
}

/**
 * Finds where an event happened in the canvas's own pixels.
 * @param {object} state The window's state.
 * @param {Event} event The event.
 * @returns {number[]} The place across, then the place down.
 */
function pointOf(state, event) {
    const box = state.canvas.getBoundingClientRect();
    const across = box.width > 0 ? state.canvas.width / box.width : 1;
    const down = box.height > 0 ? state.canvas.height / box.height : 1;
    return [Math.round((event.clientX - box.left) * across), Math.round((event.clientY - box.top) * down)];
}

/**
 * Says whether a pointer event was made by a finger.
 * @param {PointerEvent} event The event.
 * @returns {boolean} Whether it was.
 */
function isTouch(event) {
    return event.pointerType === 'touch';
}

/**
 * Finds the middle of the first two fingers on the canvas, in its own pixels, and how far apart they are.
 * @param {object} state The window's state.
 * @returns {object} The middle, as x and y, and the span.
 */
function fingersOf(state) {
    const [first, second] = [...state.touches.values()];
    return {
        x: Math.round((first[0] + second[0]) / twoFingers),
        y: Math.round((first[1] + second[1]) / twoFingers),
        span: Math.hypot(second[0] - first[0], second[1] - first[1]),
    };
}

/**
 * Takes a finger going down. One finger is a pointer. A second takes the press back from the first, and the two then scroll and
 * zoom.
 * @param {object} state The window's state.
 * @param {PointerEvent} event The event.
 * @param {Function} tell Tells the program of an event.
 * @returns {boolean} Whether the finger is part of two.
 */
function touchDown(state, event, tell) {
    state.touches.set(event.pointerId, pointOf(state, event));
    if (state.touches.size < twoFingers) {
        return false;
    }

    if (state.touches.size === twoFingers) {
        const [first] = state.touches.values();
        tell(kind.pointerCancel, first[0], first[1]);
        state.fingers = fingersOf(state);
    }

    // A finger that was one of two is not a pointer again, even after the other lifts.
    for (const finger of state.touches.keys()) {
        state.spent.add(finger);
    }

    return true;
}

/**
 * Takes a finger moving. Two fingers scroll by how far their middle moved and zoom by how far they spread, around their middle.
 * @param {object} state The window's state.
 * @param {PointerEvent} event The event.
 * @param {Function} tell Tells the program of an event.
 * @returns {boolean} Whether the finger is part of two.
 */
function touchMove(state, event, tell) {
    if (!state.touches.has(event.pointerId)) {
        return false;
    }

    state.touches.set(event.pointerId, pointOf(state, event));
    if (!state.spent.has(event.pointerId)) {
        return false;
    }

    if (state.fingers === null) {
        return true;
    }

    const before = state.fingers;
    const now = fingersOf(state);
    const scale = state.scale || 1;
    state.fingers = now;
    tell(kind.pointerMove, now.x, now.y, 0, 0);
    if (now.x !== before.x || now.y !== before.y) {
        tell(kind.wheel, (now.x - before.x) / scale / notchPixels, (now.y - before.y) / scale / notchPixels, 0, 0);
    }

    if (before.span > 0 && now.span > 0 && now.span !== before.span) {
        tell(kind.wheel, 0, Math.log(now.span / before.span) / Math.log(notchZoom), 0, modifier.control);
    }

    return true;
}

/**
 * Takes a finger coming up or being taken away. The two fingers' scroll ends with either of them, and the one left is not a press.
 * @param {object} state The window's state.
 * @param {PointerEvent} event The event.
 * @returns {boolean} Whether the finger was part of two.
 */
function touchUp(state, event) {
    state.touches.delete(event.pointerId);
    if (state.touches.size < twoFingers) {
        state.fingers = null;
    }

    return state.spent.delete(event.pointerId);
}

/**
 * Listens for an event, and keeps the way to stop listening for when the window is detached.
 * @param {object} state The window's state.
 * @param {EventTarget} target What raises the event.
 * @param {string} name The event's name.
 * @param {Function} handler What to call.
 * @param {object} options How to listen, as addEventListener takes it.
 */
function on(state, target, name, handler, options) {
    target.addEventListener(name, handler, options);
    state.listeners.push(() => target.removeEventListener(name, handler, options));
}

/**
 * Says whether a key is one the browser keeps for itself.
 * @param {KeyboardEvent} event The key's event.
 * @returns {boolean} Whether the key is left to the browser.
 */
function isBrowserKey(event) {
    if (browserKeys.has(event.key)) {
        return true;
    }

    return (event.ctrlKey || event.metaKey) && browserLetters.has(event.key.toLowerCase());
}

/**
 * Says whether a key is one an input method takes for itself, or a key of an on-screen keyboard that has no name. Such a key is
 * left to the browser, and the text it makes arrives as a composition or as input.
 * @param {KeyboardEvent} event The key's event.
 * @returns {boolean} Whether the key is left to the input method.
 */
function isInputMethodKey(event) {
    return event.isComposing || event.key === 'Process' || event.key === 'Unidentified';
}

/**
 * Says whether a drag carries files, as one from the desktop does.
 * @param {DragEvent} event The drag's event.
 * @returns {boolean} Whether it does.
 */
function carriesFiles(event) {
    return !!event.dataTransfer && [...event.dataTransfer.types].includes('Files');
}

/**
 * Finds what one notch of a wheel is in the units the wheel reports.
 * @param {number} deltaMode The units, as a wheel event numbers them.
 * @returns {number} The size of a notch in those units.
 */
function wheelUnit(deltaMode) {
    if (deltaMode === wheelMode.lines) {
        return notchLines;
    }

    return deltaMode === wheelMode.pages ? 1 : notchPixels;
}

/**
 * Reads what the person prefers.
 * @returns {number[]} Dark colours, more contrast and less motion, each 1 or 0.
 */
function preferencesOf() {
    return preferenceQueries.map(query => (window.matchMedia?.(query).matches ? 1 : 0));
}

/**
 * Reads the files of a list, each with its name and its bytes.
 * @param {File[]} files The files.
 * @returns {Promise<object[]>} The files as they were read.
 */
function readFiles(files) {
    return Promise.all(files.map(async file => ({ name: file.name, bytes: new Uint8Array(await file.arrayBuffer()) })));
}

/**
 * Makes the text box of a canvas. A canvas is told of keys but never of text an input method builds, nor does it raise an
 * on-screen keyboard. So a text box nobody sees sits at the caret and holds the focus while a control takes text. It is a real
 * text box to a screen reader too, which names it as the control with the focus (see ariaFocus).
 * @param {string} id The canvas's id.
 * @returns {HTMLTextAreaElement} The text box.
 */
function makeEntry(id) {
    const entry = document.createElement('textarea');
    entry.id = `${id}-text`;
    entry.tabIndex = -1;
    entry.autocapitalize = 'off';
    entry.autocomplete = 'off';
    entry.spellcheck = false;
    entry.rows = 1;
    const style = entry.style;
    style.position = 'fixed';
    style.left = '0';
    style.top = '0';
    style.width = '1px';
    style.height = '1em';
    style.padding = '0';
    style.border = '0';
    style.outline = 'none';
    style.resize = 'none';
    style.overflow = 'hidden';
    style.opacity = '0';
    style.pointerEvents = 'none';

    // A phone's browser zooms the page in on a text box with smaller text than this.
    style.fontSize = '16px';
    document.body.appendChild(entry);
    return entry;
}

/**
 * Finds the element that holds the keyboard: the text box while a control takes text, and the canvas otherwise.
 * @param {object} state The window's state.
 * @returns {HTMLElement} The element.
 */
function keyTarget(state) {
    return state.takesText ? state.entry : state.canvas;
}

/**
 * Says whether an element is the window's own: its canvas or its text box.
 * @param {object} state The window's state.
 * @param {Element} element The element.
 * @returns {boolean} Whether it is.
 */
function isOwn(state, element) {
    return element === state.canvas || element === state.entry;
}

/**
 * Puts the text box at the caret, which is where an input method shows its candidates.
 * @param {object} state The window's state.
 * @param {number} x The caret's place across, in the canvas's own pixels.
 * @param {number} y The caret's place down, in the canvas's own pixels.
 * @param {number} height The caret's height, in the canvas's own pixels.
 */
function placeEntry(state, x, y, height) {
    const bounds = state.canvas.getBoundingClientRect();
    const scale = state.scale || 1;
    state.entry.style.left = `${bounds.left + x / scale}px`;
    state.entry.style.top = `${bounds.top + y / scale}px`;
    state.entry.style.height = `${Math.max(1, height / scale)}px`;
}

/**
 * Tells the page a control that takes text has the focus.
 * @param {object} state The window's state.
 * @param {number} x The caret's place across, in the canvas's own pixels.
 * @param {number} y The caret's place down, in the canvas's own pixels.
 * @param {number} height The caret's height, in the canvas's own pixels.
 * @param {string} inputMode The keyboard to raise. An empty one is a control whose text is only read: it is told where the caret
 * is and raises no keyboard.
 */
export function startTextInput(state, x, y, height, inputMode) {
    placeEntry(state, x, y, height);
    state.takesText = inputMode.length > 0;
    if (state.takesText) {
        state.entry.inputMode = inputMode;
    }

    if (isOwn(state, document.activeElement)) {
        keyTarget(state).focus({ preventScroll: true });
    }
}

/**
 * Tells the page the caret moved.
 * @param {object} state The window's state.
 * @param {number} x The caret's place across, in the canvas's own pixels.
 * @param {number} y The caret's place down, in the canvas's own pixels.
 * @param {number} height The caret's height, in the canvas's own pixels.
 */
export function moveTextInput(state, x, y, height) {
    placeEntry(state, x, y, height);
}

/**
 * Tells the page no control takes text any more, so the keyboard goes back to the canvas.
 * @param {object} state The window's state.
 */
export function stopTextInput(state) {
    state.takesText = false;
    state.entry.value = '';
    if (document.activeElement === state.entry) {
        state.canvas.focus({ preventScroll: true });
    }
}

/**
 * Finds the canvas with an id, or makes one that fills the page when there is none.
 * @param {string} id The canvas's id.
 * @returns {object} The window's state.
 */
export function attach(id) {
    let canvas = document.getElementById(id);
    let made = false;
    if (!(canvas instanceof HTMLCanvasElement)) {
        canvas = document.createElement('canvas');
        canvas.id = id;
        canvas.style.position = 'fixed';
        canvas.style.left = '0';
        canvas.style.top = '0';
        canvas.style.width = '100vw';
        canvas.style.height = '100vh';
        document.body.appendChild(canvas);
        made = true;
    }

    canvas.tabIndex = 0;
    canvas.style.outline = 'none';
    canvas.style.touchAction = 'none';
    const state = {
        canvas,
        entry: makeEntry(id),
        takesText: false,
        touches: new Map(),
        spent: new Set(),
        fingers: null,
        made,
        events: [],
        texts: [],
        picked: [],
        drops: [],
        place: '',
        keepOpen: false,
        turn: null,
        listeners: [],
        width: 0,
        height: 0,
        scale: 0,
        frameAsked: false,
        wakeAsked: false,
        frame: 0,
        rest: 0,
        observer: null,
        context: null,
        pixels: null,
    };
    measure(state);
    return state;
}

/**
 * Listens to the pointer on the canvas.
 * @param {object} state The window's state.
 * @param {Function} tell Tells the program of an event.
 */
function listenToPointer(state, tell) {
    const canvas = state.canvas;
    on(state, canvas, 'pointerdown', event => {
        keyTarget(state).focus({ preventScroll: true });
        try {
            canvas.setPointerCapture(event.pointerId);
        } catch {
            // A pointer the browser no longer follows cannot be captured; the press is still told.
        }

        event.preventDefault();
        if (isTouch(event) && touchDown(state, event, tell)) {
            return;
        }

        const [x, y] = pointOf(state, event);
        tell(kind.pointerDown, x, y, event.button, modifiersOf(event));
    });
    on(state, canvas, 'pointerup', event => {
        event.preventDefault();
        if (isTouch(event) && touchUp(state, event)) {
            return;
        }

        const [x, y] = pointOf(state, event);
        tell(kind.pointerUp, x, y, event.button, modifiersOf(event));
    });
    on(state, canvas, 'pointermove', event => {
        if (isTouch(event) && touchMove(state, event, tell)) {
            return;
        }

        const [x, y] = pointOf(state, event);
        tell(kind.pointerMove, x, y, event.buttons, modifiersOf(event));
    });
    on(state, canvas, 'pointerleave', () => tell(kind.pointerLeave));
    on(state, canvas, 'pointercancel', event => {
        if (isTouch(event) && touchUp(state, event)) {
            return;
        }

        const [x, y] = pointOf(state, event);
        tell(kind.pointerCancel, x, y);
    });
    on(state, canvas, 'contextmenu', event => event.preventDefault());
    on(state, canvas, 'wheel', event => {
        const unit = wheelUnit(event.deltaMode);
        tell(kind.wheel, -event.deltaX / unit, -event.deltaY / unit, 0, modifiersOf(event));
        event.preventDefault();
    }, { passive: false });
}

/**
 * Listens to the keyboard, to text an input method builds, to pastes, and to the keyboard coming and going.
 * @param {object} state The window's state.
 * @param {Function} tell Tells the program of an event.
 */
function listenToKeys(state, tell) {
    const entry = state.entry;

    // A key may arrive at the canvas or at its text box, whichever holds the keyboard.
    const onKeys = (name, handler) => {
        on(state, state.canvas, name, handler);
        on(state, entry, name, handler);
    };
    onKeys('keydown', event => {
        if (isBrowserKey(event) || isInputMethodKey(event)) {
            return;
        }

        tell(kind.keyDown, textIndex(state, event.key), 0, event.repeat ? 1 : 0, modifiersOf(event));
        event.preventDefault();
    });
    onKeys('keyup', event => {
        if (isBrowserKey(event) || isInputMethodKey(event)) {
            return;
        }

        tell(kind.keyUp, textIndex(state, event.key), 0, 0, modifiersOf(event));
        event.preventDefault();
    });

    // The text an input method is building, with the cursor at its end. An empty text says there is none any more.
    const composing = event => tell(kind.composition, textIndex(state, event.data ?? ''), (event.data ?? '').length, (event.data ?? '').length);
    on(state, entry, 'compositionstart', composing);
    on(state, entry, 'compositionupdate', composing);
    on(state, entry, 'compositionend', event => {
        push(state, kind.composition, textIndex(state, ''), -1, -1);
        if (event.data) {
            push(state, kind.textCommitted, textIndex(state, event.data));
        }

        entry.value = '';
        turn(state);
    });

    // Text that arrives with no key and no composition: an on-screen keyboard, dictation, or a suggestion that was picked.
    on(state, entry, 'input', event => {
        if (event.isComposing || event.inputType === 'insertCompositionText') {
            return;
        }

        if (event.data) {
            tell(kind.textCommitted, textIndex(state, event.data));
        }

        entry.value = '';
    });

    // The browser reads the clipboard only for a paste a person makes, so the text comes with the paste and the key follows it.
    onKeys('paste', event => {
        const text = event.clipboardData ? event.clipboardData.getData('text/plain') : '';
        push(state, kind.paste, textIndex(state, text));
        push(state, kind.keyDown, textIndex(state, 'v'), 0, 0, modifier.control);
        push(state, kind.keyUp, textIndex(state, 'v'), 0, 0, modifier.control);
        turn(state);
        event.preventDefault();
    });

    // The keyboard moving between the canvas and its text box is not the window gaining or losing it.
    onKeys('focus', event => {
        if (!isOwn(state, event.relatedTarget)) {
            tell(kind.active, 1);
        }
    });
    onKeys('blur', event => {
        if (!isOwn(state, event.relatedTarget)) {
            tell(kind.active, 0);
        }
    });
}

/**
 * Listens to what happens to the page: the GPU coming back, the page hiding and filling the screen, its person leaving, files
 * dropped on the canvas, and its address changing.
 * @param {object} state The window's state.
 * @param {Function} tell Tells the program of an event.
 */
function listenToPage(state, tell) {
    const canvas = state.canvas;

    // A browser may take the GPU away and give it back. WebGL says so on the canvas, and the WebGPU module on the page, once it
    // has a device again. Either way the window makes a new device.
    on(state, canvas, 'webglcontextrestored', () => tell(kind.contextRestored));
    on(state, globalThis, 'hyperpresentationgpurestored', () => tell(kind.contextRestored));
    on(state, document, 'visibilitychange', () => tell(kind.hidden, document.hidden ? 1 : 0));
    on(state, document, 'fullscreenchange', () => tell(kind.fullScreen, document.fullscreenElement === canvas ? 1 : 0));

    // A person leaving the page is a person closing the window. The program is asked at once, since a browser takes the answer
    // only while it handles this event. A program that keeps its window open, such as for unsaved work, has the browser ask the
    // person whether to leave. The words of that question are the browser's own.
    on(state, window, 'beforeunload', event => {
        state.keepOpen = false;
        tell(kind.closeAsked);
        if (state.keepOpen) {
            event.preventDefault();
            event.returnValue = '';
        }
    });

    // Files dragged from the desktop are taken by the canvas. A browser only lets a drop land where the drag over was refused its
    // own handling, and would otherwise open the file in place of the app.
    on(state, canvas, 'dragover', event => {
        if (carriesFiles(event)) {
            event.preventDefault();
            event.dataTransfer.dropEffect = 'copy';
        }
    });
    on(state, canvas, 'drop', async event => {
        if (!carriesFiles(event)) {
            return;
        }

        event.preventDefault();
        const [x, y] = pointOf(state, event);

        // The list of files is only good while the drop is handled, so it is copied before the first wait.
        state.drops.push(await readFiles([...event.dataTransfer.files]));
        tell(kind.drop, x, y);
    });

    // The page's address says where in the app the window is, as the part after the #. Back, forward, a typed address and a
    // link all change it, and each is told once though a browser may say so twice.
    const placeChanged = () => {
        const now = placeOf();
        if (now !== state.place) {
            state.place = now;
            tell(kind.place);
        }
    };
    state.place = placeOf();
    on(state, window, 'popstate', placeChanged);
    on(state, window, 'hashchange', placeChanged);
}

/**
 * Starts telling the program what happens to the canvas. The program answers each call by reading the events.
 * @param {object} state The window's state.
 * @param {Function} callback The program's call.
 */
export function listen(state, callback) {
    state.turn = callback;
    const tell = (eventKind, a, b, c, d, e) => {
        push(state, eventKind, a, b, c, d, e);
        turn(state);
    };
    listenToPointer(state, tell);
    listenToKeys(state, tell);
    listenToPage(state, tell);

    const resized = () => {
        if (measure(state)) {
            tell(kind.resize, state.width, state.height, state.scale);
        }
    };
    on(state, window, 'resize', resized);
    if (typeof ResizeObserver !== 'undefined') {
        state.observer = new ResizeObserver(resized);
        state.observer.observe(state.canvas);
    }

    if (window.matchMedia) {
        for (const query of preferenceQueries) {
            on(state, window.matchMedia(query), 'change', () => tell(kind.preferences, ...preferencesOf()));
        }
    }

    state.rest = setInterval(() => turn(state), restMilliseconds);
}

/**
 * Writes the canvas's size in device pixels and its scale into three numbers.
 * @param {object} state The window's state.
 * @param {object} destination Receives the numbers, in the program's memory.
 */
export function size(state, destination) {
    measure(state);
    destination.set(new Float64Array([state.width, state.height, state.scale]));
}

/**
 * Writes what the person prefers into three numbers: dark colours, more contrast and less motion, each 1 or 0.
 * @param {object} destination Receives the numbers, in the program's memory.
 */
export function preferences(destination) {
    destination.set(new Float64Array(preferencesOf()));
}

/**
 * Reads the language the person's browser is set to.
 * @returns {string} The language's tag, or an empty string.
 */
export function locale() {
    return navigator.language || '';
}

/**
 * Says whether the page runs on an Apple system, where Command stands where Control does elsewhere.
 * @returns {boolean} Whether it does.
 */
export function isApple() {
    return /Mac|iPhone|iPad|iPod/.test(navigator.platform || navigator.userAgent || '');
}

/**
 * Moves the waiting events into the program's memory, as many whole records as fit.
 * @param {object} state The window's state.
 * @param {object} destination Receives the records, in the program's memory.
 * @returns {number} How many numbers were written.
 */
export function readEvents(state, destination) {
    const count = Math.min(state.events.length, destination.length - (destination.length % recordLength));
    if (count > 0) {
        destination.set(new Float64Array(state.events.splice(0, count)));
    }

    return count;
}

/**
 * Gets a text an event record names. The texts are let go once every event has been read and the program says so.
 * @param {object} state The window's state.
 * @param {number} index The number the record names the text by.
 * @returns {string} The text, or an empty string when there is none.
 */
export function textOf(state, index) {
    return state.texts[index] ?? '';
}

/**
 * Lets the events' texts go, once no event waits that may name one.
 * @param {object} state The window's state.
 */
export function releaseTexts(state) {
    if (state.events.length === 0) {
        state.texts.length = 0;
    }
}

/**
 * Asks for one call when the display is ready for a frame, however many times it is asked before then.
 * @param {object} state The window's state.
 */
export function requestFrame(state) {
    if (state.frameAsked) {
        return;
    }

    state.frameAsked = true;
    state.frame = requestAnimationFrame(() => {
        state.frameAsked = false;
        push(state, kind.frame);
        turn(state);
    });
}

/**
 * Asks for one call soon, outside whatever is running now.
 * @param {object} state The window's state.
 */
export function wake(state) {
    if (state.wakeAsked) {
        return;
    }

    state.wakeAsked = true;
    setTimeout(() => {
        state.wakeAsked = false;
        turn(state);
    }, 0);
}

/**
 * Sets the page's title.
 * @param {string} title The title.
 */
export function setTitle(title) {
    document.title = title;
}

/**
 * Sets the pointer's shape over the canvas.
 * @param {object} state The window's state.
 * @param {string} cursor The shape, as CSS names it.
 */
export function setCursor(state, cursor) {
    state.canvas.style.cursor = cursor;
}

/**
 * Has the canvas fill the screen, or stop filling it. A browser may refuse, which is left as it is.
 * @param {object} state The window's state.
 * @param {boolean} on Whether the canvas is to fill the screen.
 */
export function setFullScreen(state, on) {
    if (on && document.fullscreenElement !== state.canvas && state.canvas.requestFullscreen) {
        state.canvas.requestFullscreen().catch(() => { });
    } else if (!on && document.fullscreenElement === state.canvas) {
        document.exitFullscreen().catch(() => { });
    }
}

/**
 * Gives the window the keyboard.
 * @param {object} state The window's state.
 */
export function focus(state) {
    keyTarget(state).focus({ preventScroll: true });
}

/**
 * Puts a text on the clipboard. A browser may refuse outside a press or a key, which is left as it is.
 * @param {string} text The text.
 */
export function setClipboardText(text) {
    if (navigator.clipboard?.writeText) {
        navigator.clipboard.writeText(text).catch(() => { });
    }
}

/**
 * Shows a frame the CPU drew: premultiplied BGRA from the program's memory, turned into the RGBA a 2D canvas takes.
 * @param {object} state The window's state.
 * @param {number} width The frame's width in pixels.
 * @param {number} height The frame's height in pixels.
 * @param {number} stride The bytes from one row to the next.
 * @param {object} pixels The frame, in the program's memory.
 */
export function present(state, width, height, stride, pixels) {
    if (!state.context) {
        state.context = state.canvas.getContext('2d', { alpha: false });
    }

    if (!state.context) {
        return;
    }

    if (!state.pixels || state.pixels.width !== width || state.pixels.height !== height) {
        state.pixels = state.context.createImageData(width, height);
        state.words = new Uint32Array(state.pixels.data.buffer);
    }

    // The frame is read where the program keeps it, a whole pixel as one number. A view that does not start on four bytes, or a
    // runtime that gives no view of its memory, is copied to memory that does.
    const bytes = pixels._unsafe_create_view ? pixels._unsafe_create_view() : pixels.slice();
    const aligned = bytes.byteOffset % pixelBytes === 0 ? bytes : bytes.slice();
    const source = new Uint32Array(aligned.buffer, aligned.byteOffset, aligned.byteLength >> wordShift);
    const target = state.words;
    const lineWords = stride >> wordShift;
    for (let row = 0; row < height; row++) {
        let from = row * lineWords;
        let to = row * width;
        for (const end = to + width; to < end; to++, from++) {
            // BGRA becomes RGBA: red and blue trade places, and the frame is shown opaque.
            const pixel = source[from];
            target[to] = opaque | (pixel & greenOnly) | ((pixel & lowByte) << farShift) | ((pixel >>> farShift) & lowByte);
        }
    }

    state.context.putImageData(state.pixels, 0, 0);
    if (!state.shown) {
        state.shown = true;
        performance.mark('hyperpresentation-first-frame');
    }
}

/**
 * Gets the window's canvas, which a GPU device is made on.
 * @param {object} state The window's state.
 * @returns {HTMLCanvasElement} The canvas.
 */
export function canvasOf(state) {
    return state.canvas;
}

/**
 * Hands a file the program wrote to the person as a download: the one way every browser lets a page save a file. The browser
 * puts it where its own settings say, asking for a place if it is set to. The blob copies the bytes before this returns.
 * @param {string} name The file's name.
 * @param {object} bytes The file, in the program's memory.
 */
export function download(name, bytes) {
    const view = bytes._unsafe_create_view ? bytes._unsafe_create_view() : bytes.slice();
    const address = URL.createObjectURL(new Blob([view], { type: 'application/octet-stream' }));
    const link = document.createElement('a');
    link.href = address;
    link.download = name;
    link.hidden = true;
    document.body.append(link);
    link.click();
    link.remove();
    setTimeout(() => URL.revokeObjectURL(address), downloadKeptMs);
}

/**
 * Opens the browser's file chooser and reads what the person picks. A browser opens a chooser only while it handles a press or
 * a key, which is when a control asks.
 * @param {object} state The window's state.
 * @param {boolean} multiple Whether more than one file may be picked.
 * @param {string} accept The kinds of file to show, as a file input takes them.
 * @returns {Promise<number>} The number of files, which pickedName, pickedSize and readPicked then give.
 */
export function pickFiles(state, multiple, accept) {
    return new Promise(resolve => {
        const input = document.createElement('input');
        input.type = 'file';
        input.multiple = multiple;
        input.accept = accept;
        input.style.display = 'none';
        document.body.appendChild(input);
        const finish = async files => {
            input.remove();
            state.picked = await readFiles(files);
            resolve(state.picked.length);
        };
        input.addEventListener('change', () => finish([...input.files]), { once: true });
        input.addEventListener('cancel', () => finish([]), { once: true });
        input.click();
    });
}

/**
 * Gets the name of a picked file.
 * @param {object} state The window's state.
 * @param {number} index The file's place among those picked.
 * @returns {string} The name.
 */
export function pickedName(state, index) {
    return state.picked[index].name;
}

/**
 * Gets the size of a picked file.
 * @param {object} state The window's state.
 * @param {number} index The file's place among those picked.
 * @returns {number} The size in bytes.
 */
export function pickedSize(state, index) {
    return state.picked[index].bytes.length;
}

/**
 * Copies a picked file into the program's memory.
 * @param {object} state The window's state.
 * @param {number} index The file's place among those picked.
 * @param {object} destination The program's memory, as long as the file.
 */
export function readPicked(state, index, destination) {
    destination.set(state.picked[index].bytes);
}

/**
 * Lets the picked files go.
 * @param {object} state The window's state.
 */
export function releasePicked(state) {
    state.picked = [];
}

/**
 * Counts the files of the first drop that waits. Dropped files wait in the order they were dropped. The program reads the first
 * drop's files, then lets the drop go.
 * @param {object} state The window's state.
 * @returns {number} The number of files, or 0 when no drop waits.
 */
export function droppedCount(state) {
    return state.drops.length > 0 ? state.drops[0].length : 0;
}

/**
 * Gets the name of a dropped file.
 * @param {object} state The window's state.
 * @param {number} index The file's place in the first drop.
 * @returns {string} The name.
 */
export function droppedName(state, index) {
    return state.drops[0][index].name;
}

/**
 * Gets the size of a dropped file.
 * @param {object} state The window's state.
 * @param {number} index The file's place in the first drop.
 * @returns {number} The size in bytes.
 */
export function droppedSize(state, index) {
    return state.drops[0][index].bytes.length;
}

/**
 * Copies a dropped file into the program's memory.
 * @param {object} state The window's state.
 * @param {number} index The file's place in the first drop.
 * @param {object} destination The program's memory, as long as the file.
 */
export function readDropped(state, index, destination) {
    destination.set(state.drops[0][index].bytes);
}

/**
 * Lets the first drop go, so the next one is read.
 * @param {object} state The window's state.
 */
export function releaseDropped(state) {
    state.drops.shift();
}

/**
 * Keeps the page open when its person is leaving: the answer to the close the program was just asked about.
 * @param {object} state The window's state.
 */
export function keepOpen(state) {
    state.keepOpen = true;
}

/**
 * Gets the place in the app the page's address names.
 * @param {object} state The window's state.
 * @returns {string} The place.
 */
export function place(state) {
    return state.place;
}

/**
 * Moves the page's address to a place in the app and adds a step to the browser's history, so Back returns to the place before.
 * The same place again adds nothing.
 * @param {object} state The window's state.
 * @param {string} where The place.
 */
export function setPlace(state, where) {
    if (where === state.place) {
        return;
    }

    state.place = where;

    // A place keeps its own / and ? in the address, so it reads as the app wrote it.
    history.pushState(null, '', where.length > 0 ? `#${encodeURI(where)}` : location.pathname + location.search);
}

/**
 * Stops telling the program what happens to the canvas, and takes away what the window added to the page.
 * @param {object} state The window's state.
 */
export function detach(state) {
    state.turn = null;
    clearInterval(state.rest);
    cancelAnimationFrame(state.frame);
    if (state.observer) {
        state.observer.disconnect();
    }

    for (const remove of state.listeners) {
        remove();
    }

    state.listeners.length = 0;
    state.entry.remove();
    if (state.made) {
        state.canvas.remove();
    }
}
