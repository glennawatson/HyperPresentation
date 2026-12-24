// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

// The page's half of the ARIA mirror: the elements a browser hands to a screen reader in place of the picture a canvas shows.

/**
 * Makes the ARIA mirror: elements inside the canvas, which a browser hands to a screen reader in place of the picture. The
 * canvas keeps the keyboard focus, and says which element of the mirror has it with aria-activedescendant.
 * @param {object} state The window's state.
 * @returns {object} The mirror's state.
 */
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

/**
 * Starts telling the program when a screen reader uses an element.
 * @param {object} aria The mirror's state.
 * @param {Function} activated The program's call, which takes the element's number.
 */
export function ariaListen(aria, activated) {
    aria.activated = activated;
}

/**
 * Makes an element of the mirror, or changes it to what it now is. Only what differs is written, so a screen reader is told of
 * no change that did not happen.
 * @param {object} aria The mirror's state.
 * @param {number} id The element's number.
 * @param {string} role The element's role, or an empty string.
 * @param {string} label The element's name, or an empty string.
 * @param {string} text The element's own text.
 * @param {string} description The element's description, or an empty string.
 * @param {string} attributes The element's other attributes, one to a line as name=value.
 */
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

/**
 * Puts elements inside another, in the order given.
 * @param {object} aria The mirror's state.
 * @param {number} id The number of the element they go inside.
 * @param {object} children The elements' numbers, in the program's memory.
 */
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

/**
 * Puts an element at the top of the mirror, directly inside the canvas.
 * @param {object} aria The mirror's state.
 * @param {number} id The element's number.
 */
export function ariaRoot(aria, id) {
    const element = aria.elements.get(id);
    if (element) {
        aria.canvas.appendChild(element);
    }
}

/**
 * Takes an element out of the mirror.
 * @param {object} aria The mirror's state.
 * @param {number} id The element's number.
 */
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

/**
 * Tells a screen reader which element has the focus.
 * @param {object} aria The mirror's state.
 * @param {number} id The element's number, or one that names no element when nothing has the focus.
 */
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

/**
 * Has a screen reader speak a message.
 * @param {object} aria The mirror's state.
 * @param {string} message The message.
 */
export function ariaAnnounce(aria, message) {
    aria.live.textContent = message;
}

/**
 * Takes the mirror away.
 * @param {object} aria The mirror's state.
 */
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
