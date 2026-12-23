// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

// What the checks ask of the page: canvases to draw into, a person's presses and keys, a pixel of a 2D canvas, and the report sent back.

// Asks for a WebGL 2 context on a canvas of its own. Returns an empty string when the browser gives one, and otherwise why it does not.
export function webGlRefusal() {
    const canvas = document.createElement('canvas');
    let reason = 'the browser gave no reason';
    canvas.addEventListener('webglcontextcreationerror', event => {
        reason = event.statusMessage || reason;
    });
    return canvas.getContext('webgl2') ? '' : reason;
}

export function addCanvas(id, width, height) {
    const canvas = document.createElement('canvas');
    canvas.id = id;
    canvas.style.display = 'block';
    canvas.style.width = `${width}px`;
    canvas.style.height = `${height}px`;
    document.body.appendChild(canvas);
}

// Reads one pixel of a canvas drawn with its 2D context, as 0xRRGGBBAA.
export function pixelOf(id, x, y) {
    const data = document.getElementById(id).getContext('2d').getImageData(x, y, 1, 1).data;
    return (data[0] << 24) | (data[1] << 16) | (data[2] << 8) | data[3];
}

function place(canvas, x, y) {
    const box = canvas.getBoundingClientRect();
    return { clientX: box.left + (x * box.width / canvas.width), clientY: box.top + (y * box.height / canvas.height) };
}

// Presses and lets go of the main button at a place given in the canvas's own pixels.
export function click(id, x, y) {
    const canvas = document.getElementById(id);
    const at = place(canvas, x, y);
    const shared = { bubbles: true, cancelable: true, pointerId: 1, pointerType: 'mouse', isPrimary: true, ...at };
    canvas.dispatchEvent(new PointerEvent('pointermove', { ...shared, buttons: 0 }));
    canvas.dispatchEvent(new PointerEvent('pointerdown', { ...shared, button: 0, buttons: 1 }));
    canvas.dispatchEvent(new PointerEvent('pointerup', { ...shared, button: 0, buttons: 0 }));
}

// Counts the elements inside a canvas that a selector finds, which are the ones a screen reader is shown.
export function countInside(id, selector) {
    return document.getElementById(id).querySelectorAll(selector).length;
}

// Uses the first element inside a canvas that a selector finds, as a screen reader does. Returns whether there was one.
export function useInside(id, selector) {
    const element = document.getElementById(id).querySelector(selector);
    if (element) {
        element.click();
    }

    return !!element;
}

// Reads an attribute of a canvas, or an empty string when it has none.
export function attributeOf(id, name) {
    return document.getElementById(id).getAttribute(name) ?? '';
}

// Gets the id of the element that has the keyboard, or an empty string when none has.
export function keyboardOwner() {
    return document.activeElement?.id ?? '';
}

// Builds text and commits it in a canvas's text box, as an input method does.
export function compose(id, building, committed) {
    const entry = document.getElementById(`${id}-text`);
    entry.dispatchEvent(new CompositionEvent('compositionstart', { data: '' }));
    entry.dispatchEvent(new CompositionEvent('compositionupdate', { data: building }));
    entry.dispatchEvent(new CompositionEvent('compositionend', { data: committed }));
}

// Takes a canvas's WebGL context away and gives it back, as a browser does when the GPU resets. Returns whether the browser can.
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

export function pressKey(id, key) {
    const canvas = document.getElementById(id);
    canvas.dispatchEvent(new KeyboardEvent('keydown', { key, bubbles: true, cancelable: true }));
    canvas.dispatchEvent(new KeyboardEvent('keyup', { key, bubbles: true, cancelable: true }));
}

export function turnWheel(id, deltaY) {
    document.getElementById(id).dispatchEvent(new WheelEvent('wheel', { deltaY, deltaMode: 0, bubbles: true, cancelable: true }));
}

export function paste(id, text) {
    const data = new DataTransfer();
    data.setData('text/plain', text);

    // Firefox fills a made-up paste from its own data and dataType members, and the others from clipboardData.
    document.getElementById(id).dispatchEvent(new ClipboardEvent('paste', { clipboardData: data, dataType: 'text/plain', data: text, bubbles: true, cancelable: true }));
}

export async function report(text) {
    await fetch('/report', { method: 'POST', body: text });
}
