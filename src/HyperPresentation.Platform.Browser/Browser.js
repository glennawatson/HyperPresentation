// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

// The page's half of a browser window: one canvas, what the page tells it, and what it asks of the page. Every function takes the
// state that attach returns, so the module keeps nothing itself. Events wait in the state as records of six numbers, which the
// program reads in one call when the page tells it there is something to read.

// The numbers of one event record: its kind, then five values.
const recordLength = 6;

// The kinds of record, which BrowserEventKind names in the program.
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
};

// How often the program is called when nothing happens, so a resting pointer's tool tip can show and a notice can expire.
const restMilliseconds = 100;

// The pixels one notch of a wheel scrolls, and the lines.
const notchPixels = 100;
const notchLines = 3;

// The keys the browser keeps: its clipboard keys, which arrive as clipboard events, and the ones that reload, find and inspect.
const browserLetters = new Set(['v', 'r', 'l', 't', 'w', 'n']);
const browserKeys = new Set(['F5', 'F11', 'F12']);

function modifiersOf(event) {
    return (event.shiftKey ? 1 : 0) | (event.ctrlKey ? 2 : 0) | (event.altKey ? 4 : 0) | (event.metaKey ? 8 : 0);
}

function push(state, eventKind, a = 0, b = 0, c = 0, d = 0, e = 0) {
    state.events.push(eventKind, a, b, c, d, e);
}

function textIndex(state, text) {
    state.texts.push(text);
    return state.texts.length - 1;
}

function turn(state) {
    if (state.turn) {
        state.turn();
    }
}

function scaleOf() {
    return window.devicePixelRatio || 1;
}

// Keeps the canvas's frame at the size it is shown at in device pixels, and tells the program when that changes.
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

function pointOf(state, event) {
    const box = state.canvas.getBoundingClientRect();
    const across = box.width > 0 ? state.canvas.width / box.width : 1;
    const down = box.height > 0 ? state.canvas.height / box.height : 1;
    return [Math.round((event.clientX - box.left) * across), Math.round((event.clientY - box.top) * down)];
}

function on(state, target, name, handler, options) {
    target.addEventListener(name, handler, options);
    state.listeners.push(() => target.removeEventListener(name, handler, options));
}

function isBrowserKey(event) {
    if (browserKeys.has(event.key)) {
        return true;
    }

    return (event.ctrlKey || event.metaKey) && browserLetters.has(event.key.toLowerCase());
}

// What one notch of a wheel is in the units the wheel reports: lines (mode 1), pages (mode 2) or pixels.
function wheelUnit(deltaMode) {
    if (deltaMode === 1) {
        return notchLines;
    }

    return deltaMode === 2 ? 1 : notchPixels;
}

function preferencesOf() {
    const matches = query => (window.matchMedia?.(query).matches ? 1 : 0);
    return [matches('(prefers-color-scheme: dark)'), matches('(prefers-contrast: more)'), matches('(prefers-reduced-motion: reduce)')];
}

// A canvas is told of keys but never of text an input method builds, nor does it raise an on-screen keyboard. So a text box nobody
// sees sits at the caret and holds the focus while a control takes text. It is a real text box to a screen reader too, which
// names it as the control with the focus (see ariaFocus).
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

// The element that holds the keyboard: the text box while a control takes text, and the canvas otherwise.
function keyTarget(state) {
    return state.takesText ? state.entry : state.canvas;
}

function isOwn(state, element) {
    return element === state.canvas || element === state.entry;
}

// Puts the text box at the caret, which is where an input method shows its candidates. The caret is in the canvas's own pixels.
function placeEntry(state, x, y, height) {
    const bounds = state.canvas.getBoundingClientRect();
    const scale = state.scale || 1;
    state.entry.style.left = `${bounds.left + x / scale}px`;
    state.entry.style.top = `${bounds.top + y / scale}px`;
    state.entry.style.height = `${Math.max(1, height / scale)}px`;
}

// A control that takes text has the focus. An empty input mode is a control whose text is only read: it is told where the caret
// is and raises no keyboard.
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

export function moveTextInput(state, x, y, height) {
    placeEntry(state, x, y, height);
}

export function stopTextInput(state) {
    state.takesText = false;
    state.entry.value = '';
    if (document.activeElement === state.entry) {
        state.canvas.focus({ preventScroll: true });
    }
}

// Finds the canvas with an id, or makes one that fills the page when there is none.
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
        made,
        events: [],
        texts: [],
        picked: [],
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

// Starts telling the program what happens to the canvas. The program answers each call by reading the events.
export function listen(state, callback) {
    state.turn = callback;
    const canvas = state.canvas;
    const tell = (eventKind, a, b, c, d, e) => {
        push(state, eventKind, a, b, c, d, e);
        turn(state);
    };

    const entry = state.entry;
    const onKeys = (name, handler) => {
        on(state, canvas, name, handler);
        on(state, entry, name, handler);
    };

    on(state, canvas, 'pointerdown', event => {
        keyTarget(state).focus({ preventScroll: true });
        try {
            canvas.setPointerCapture(event.pointerId);
        } catch {
            // A pointer the browser no longer follows cannot be captured; the press is still told.
        }

        const [x, y] = pointOf(state, event);
        tell(kind.pointerDown, x, y, event.button, modifiersOf(event));
        event.preventDefault();
    });
    on(state, canvas, 'pointerup', event => {
        const [x, y] = pointOf(state, event);
        tell(kind.pointerUp, x, y, event.button, modifiersOf(event));
        event.preventDefault();
    });
    on(state, canvas, 'pointermove', event => {
        const [x, y] = pointOf(state, event);
        tell(kind.pointerMove, x, y, event.buttons, modifiersOf(event));
    });
    on(state, canvas, 'pointerleave', () => tell(kind.pointerLeave));
    on(state, canvas, 'pointercancel', event => {
        const [x, y] = pointOf(state, event);
        tell(kind.pointerCancel, x, y);
    });
    on(state, canvas, 'contextmenu', event => event.preventDefault());
    on(state, canvas, 'wheel', event => {
        const unit = wheelUnit(event.deltaMode);
        tell(kind.wheel, -event.deltaX / unit, -event.deltaY / unit, 0, modifiersOf(event));
        event.preventDefault();
    }, { passive: false });

    // A key an input method takes for itself, and a key of an on-screen keyboard that has no name, are left to the browser. The
    // text they make arrives as a composition or as input.
    const isInputMethodKey = event => event.isComposing || event.key === 'Process' || event.key === 'Unidentified';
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
        push(state, kind.keyDown, textIndex(state, 'v'), 0, 0, 2);
        push(state, kind.keyUp, textIndex(state, 'v'), 0, 0, 2);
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

    // A browser may take the GPU away and give it back. WebGL says so on the canvas, and the WebGPU module on the page, once it
    // has a device again. Either way the window makes a new device.
    on(state, canvas, 'webglcontextrestored', () => tell(kind.contextRestored));
    on(state, globalThis, 'hyperpresentationgpurestored', () => tell(kind.contextRestored));
    on(state, document, 'visibilitychange', () => tell(kind.hidden, document.hidden ? 1 : 0));
    on(state, document, 'fullscreenchange', () => tell(kind.fullScreen, document.fullscreenElement === canvas ? 1 : 0));

    const resized = () => {
        if (measure(state)) {
            tell(kind.resize, state.width, state.height, state.scale);
        }
    };
    on(state, window, 'resize', resized);
    if (typeof ResizeObserver !== 'undefined') {
        state.observer = new ResizeObserver(resized);
        state.observer.observe(canvas);
    }

    if (window.matchMedia) {
        for (const query of ['(prefers-color-scheme: dark)', '(prefers-contrast: more)', '(prefers-reduced-motion: reduce)']) {
            on(state, window.matchMedia(query), 'change', () => tell(kind.preferences, ...preferencesOf()));
        }
    }

    state.rest = setInterval(() => turn(state), restMilliseconds);
}

// Writes the canvas's size in device pixels and its scale into three numbers.
export function size(state, destination) {
    measure(state);
    destination.set(new Float64Array([state.width, state.height, state.scale]));
}

// Writes what the person prefers into three numbers: dark colours, more contrast and less motion, each 1 or 0.
export function preferences(destination) {
    destination.set(new Float64Array(preferencesOf()));
}

export function locale() {
    return navigator.language || '';
}

export function isApple() {
    return /Mac|iPhone|iPad|iPod/.test(navigator.platform || navigator.userAgent || '');
}

// Moves the waiting events into the program's memory, as many whole records as fit, and returns how many numbers were written.
export function readEvents(state, destination) {
    const count = Math.min(state.events.length, destination.length - (destination.length % recordLength));
    if (count > 0) {
        destination.set(new Float64Array(state.events.splice(0, count)));
    }

    return count;
}

// Gets a text an event record names. The texts are let go once every event has been read and the program says so.
export function textOf(state, index) {
    return state.texts[index] ?? '';
}

export function releaseTexts(state) {
    if (state.events.length === 0) {
        state.texts.length = 0;
    }
}

// Asks for one call when the display is ready for a frame, however many times it is asked before then.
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

// Asks for one call soon, outside whatever is running now.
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

export function setTitle(title) {
    document.title = title;
}

export function setCursor(state, cursor) {
    state.canvas.style.cursor = cursor;
}

export function setFullScreen(state, on) {
    if (on && document.fullscreenElement !== state.canvas && state.canvas.requestFullscreen) {
        state.canvas.requestFullscreen().catch(() => { });
    } else if (!on && document.fullscreenElement === state.canvas) {
        document.exitFullscreen().catch(() => { });
    }
}

export function focus(state) {
    keyTarget(state).focus({ preventScroll: true });
}

export function setClipboardText(text) {
    if (navigator.clipboard?.writeText) {
        navigator.clipboard.writeText(text).catch(() => { });
    }
}

// Shows a frame the CPU drew: premultiplied BGRA from the program's memory, turned into the RGBA a 2D canvas takes.
export function present(state, width, height, stride, pixels) {
    if (!state.context) {
        state.context = state.canvas.getContext('2d', { alpha: false });
    }

    if (!state.context) {
        return;
    }

    if (!state.pixels || state.pixels.width !== width || state.pixels.height !== height) {
        state.pixels = state.context.createImageData(width, height);
    }

    const source = pixels.slice();
    const target = state.pixels.data;
    const line = width * 4;
    for (let row = 0; row < height; row++) {
        const from = row * stride;
        const to = row * line;
        for (let at = 0; at < line; at += 4) {
            target[to + at] = source[from + at + 2];
            target[to + at + 1] = source[from + at + 1];
            target[to + at + 2] = source[from + at];
            target[to + at + 3] = 255;
        }
    }

    state.context.putImageData(state.pixels, 0, 0);
}

export function canvasOf(state) {
    return state.canvas;
}

// Opens the browser's file chooser and reads what the person picks. Resolves to the number of files, which pickedName, pickedSize
// and readPicked then give. A browser opens a chooser only while it handles a press or a key, which is when a control asks.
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
            state.picked = await Promise.all(files.map(async file => ({ name: file.name, bytes: new Uint8Array(await file.arrayBuffer()) })));
            resolve(state.picked.length);
        };
        input.addEventListener('change', () => finish([...input.files]), { once: true });
        input.addEventListener('cancel', () => finish([]), { once: true });
        input.click();
    });
}

export function pickedName(state, index) {
    return state.picked[index].name;
}

export function pickedSize(state, index) {
    return state.picked[index].bytes.length;
}

export function readPicked(state, index, destination) {
    destination.set(state.picked[index].bytes);
}

export function releasePicked(state) {
    state.picked = [];
}

// The ARIA mirror: elements inside the canvas, which a browser hands to a screen reader in place of the picture. The canvas keeps
// the keyboard focus, and says which element of the mirror has it with aria-activedescendant.
export function ariaAttach(state) {
    const canvas = state.canvas;

    // Words put in a live region are spoken. It sits beside the canvas, in the page but out of sight.
    const live = document.createElement('div');
    live.setAttribute('aria-live', 'polite');
    live.style.cssText = 'position:absolute;width:1px;height:1px;overflow:hidden;clip-path:inset(50%);white-space:nowrap';
    canvas.after(live);
    canvas.setAttribute('role', 'application');
    const aria = { canvas, entry: state.entry, live, elements: new Map(), numbers: new WeakMap(), activated: null, onClick: null };

    // A screen reader uses an element by clicking it. A pointer never does, because the elements are not drawn.
    aria.onClick = event => {
        for (let at = event.target; at instanceof Element && at !== canvas; at = at.parentElement) {
            const id = aria.numbers.get(at);
            if (id !== undefined) {
                event.preventDefault();
                if (aria.activated) {
                    aria.activated(id);
                }

                return;
            }
        }
    };
    canvas.addEventListener('click', aria.onClick);
    return aria;
}

export function ariaListen(aria, activated) {
    aria.activated = activated;
}

export function ariaSet(aria, id, role, label, text, description, attributes) {
    let element = aria.elements.get(id);
    if (!element) {
        element = document.createElement('div');
        element.id = `${aria.canvas.id || 'canvas'}-element-${id}`;

        // The element's own text comes first, before the elements inside it.
        element.append(document.createTextNode(''));
        aria.elements.set(id, element);
        aria.numbers.set(element, id);
    }

    const wanted = new Map();
    if (role) {
        wanted.set('role', role);
    }

    if (label) {
        wanted.set('aria-label', label);
    }

    if (description) {
        wanted.set('aria-description', description);
    }

    for (const line of attributes.split('\n')) {
        const at = line.indexOf('=');
        if (at > 0) {
            wanted.set(line.slice(0, at), line.slice(at + 1));
        }
    }

    for (const name of element.getAttributeNames()) {
        if (name !== 'id' && !wanted.has(name)) {
            element.removeAttribute(name);
        }
    }

    for (const [name, value] of wanted) {
        if (element.getAttribute(name) !== value) {
            element.setAttribute(name, value);
        }
    }

    if (element.firstChild.data !== text) {
        element.firstChild.data = text;
    }
}

export function ariaChildren(aria, id, children) {
    const parent = aria.elements.get(id);
    if (!parent) {
        return;
    }

    for (const child of children.slice()) {
        const element = aria.elements.get(child);
        if (element) {
            parent.appendChild(element);
        }
    }
}

export function ariaRoot(aria, id) {
    const element = aria.elements.get(id);
    if (element) {
        aria.canvas.appendChild(element);
    }
}

export function ariaRemove(aria, id) {
    const element = aria.elements.get(id);
    if (!element) {
        return;
    }

    if (aria.canvas.getAttribute('aria-activedescendant') === element.id) {
        aria.canvas.removeAttribute('aria-activedescendant');
    }

    element.remove();
    aria.elements.delete(id);
}

export function ariaFocus(aria, id) {
    const element = aria.elements.get(id);
    if (element) {
        aria.canvas.setAttribute('aria-activedescendant', element.id);
    } else {
        aria.canvas.removeAttribute('aria-activedescendant');
    }

    // While a control takes text the keyboard is in the canvas's text box, which is what a screen reader then reads. It carries
    // the control's name, so the reader says which control is typed into.
    aria.entry.setAttribute('aria-label', element?.getAttribute('aria-label') ?? '');
}

export function ariaAnnounce(aria, message) {
    aria.live.textContent = message;
}

export function ariaDetach(aria) {
    aria.activated = null;
    aria.canvas.removeEventListener('click', aria.onClick);
    aria.canvas.removeAttribute('aria-activedescendant');
    aria.canvas.removeAttribute('role');
    for (const element of aria.elements.values()) {
        element.remove();
    }

    aria.elements.clear();
    aria.live.remove();
}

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
