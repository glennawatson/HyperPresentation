// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

// The page's half of saved state: the program's files, kept in the origin's private file system so they outlive a reload.

/**
 * The folder of saved state. The program's files live in memory, which a reload empties, so they are kept in the origin's
 * private file system too. Opening reads every kept file once. Writes then go out one after another, in the order asked, and
 * never hold the program.
 */
const storageFolder = 'hyperpresentation';

/** How long after a person's last press or key the program is asked what changed, so a run of them asks once. */
const storageQuietMilliseconds = 400;

/**
 * Reads every file under a folder of the origin's private file system.
 * @param {FileSystemDirectoryHandle} directory The folder.
 * @param {string} prefix The folder's path from the root of saved state, ending in a slash unless it is the root.
 * @param {object[]} files Receives each file with its path and its bytes.
 * @returns {Promise<void>} A promise that settles when every file was read.
 */
async function storageWalk(directory, prefix, files) {
    for await (const [name, handle] of directory.entries()) {
        if (handle.kind === 'directory') {
            await storageWalk(handle, `${prefix}${name}/`, files);
        } else {
            files.push({ name: `${prefix}${name}`, bytes: new Uint8Array(await (await handle.getFile()).arrayBuffer()) });
        }
    }
}

/**
 * Opens saved state and reads every kept file. A browser that gives a page no file system, as some do in a private window,
 * gives a state that keeps nothing, and the program runs as it would with an empty disk.
 * @returns {Promise<object>} The storage's state.
 */
export async function storageOpen() {
    const state = { root: null, files: [], queue: Promise.resolve(), failed: 0 };
    try {
        const origin = await navigator.storage.getDirectory();
        state.root = await origin.getDirectoryHandle(storageFolder, { create: true });
        await storageWalk(state.root, '', state.files);
    } catch {
        state.root = null;
        state.files = [];
    }

    return state;
}

/**
 * Says whether saved state is kept past a reload.
 * @param {object} state The storage's state.
 * @returns {boolean} Whether the browser gave the page a file system.
 */
export function storageKeeps(state) {
    return state.root !== null;
}

/**
 * Counts the kept files that were read when the storage was opened.
 * @param {object} state The storage's state.
 * @returns {number} The number of files.
 */
export function storageCount(state) {
    return state.files.length;
}

/**
 * Gets the path of a kept file.
 * @param {object} state The storage's state.
 * @param {number} index The file's place among those read.
 * @returns {string} The path.
 */
export function storageName(state, index) {
    return state.files[index].name;
}

/**
 * Gets the size of a kept file.
 * @param {object} state The storage's state.
 * @param {number} index The file's place among those read.
 * @returns {number} The size in bytes.
 */
export function storageSize(state, index) {
    return state.files[index].bytes.length;
}

/**
 * Copies a kept file into the program's memory.
 * @param {object} state The storage's state.
 * @param {number} index The file's place among those read.
 * @param {object} destination The program's memory, as long as the file.
 */
export function storageRead(state, index, destination) {
    destination.set(state.files[index].bytes);
}

/**
 * Lets the files that were read go, once the program has copied them.
 * @param {object} state The storage's state.
 */
export function storageRelease(state) {
    state.files = [];
}

/**
 * Finds the folder a path's file sits in.
 * @param {object} state The storage's state.
 * @param {string[]} parts The path's parts, of which the last is the file's name.
 * @param {boolean} create Whether folders that are missing are made.
 * @returns {Promise<FileSystemDirectoryHandle>} The folder.
 */
async function storageParent(state, parts, create) {
    let directory = state.root;
    for (let at = 0; at < parts.length - 1; at++) {
        directory = await directory.getDirectoryHandle(parts[at], { create });
    }

    return directory;
}

/**
 * Runs a piece of work on the files after every piece asked for before it.
 * @param {object} state The storage's state.
 * @param {Function} work The work, which gives a promise.
 */
function storageThen(state, work) {
    if (!state.root) {
        return;
    }

    // A write that fails, as when the origin is out of room, is counted and the ones after it still run.
    state.queue = state.queue.then(work).catch(() => {
        state.failed++;
    });
}

/**
 * Writes a file to saved state, after the writes asked for before it.
 * @param {object} state The storage's state.
 * @param {string} path The file's path.
 * @param {object} bytes The file, in the program's memory.
 */
export function storageWrite(state, path, bytes) {
    // The bytes are the program's own memory, which it may change before the write runs.
    const copy = bytes.slice();
    const parts = path.split('/');
    storageThen(state, async () => {
        const directory = await storageParent(state, parts, true);
        const file = await directory.getFileHandle(parts.at(-1), { create: true });
        const writable = await file.createWritable();
        await writable.write(copy);
        await writable.close();
    });
}

/**
 * Deletes a file from saved state, after the writes asked for before it.
 * @param {object} state The storage's state.
 * @param {string} path The file's path.
 */
export function storageDelete(state, path) {
    const parts = path.split('/');
    storageThen(state, async () => {
        const directory = await storageParent(state, parts, false);
        await directory.removeEntry(parts.at(-1));
    });
}

/**
 * Waits for every write and delete asked for so far.
 * @param {object} state The storage's state.
 * @returns {Promise<number>} The number that failed.
 */
export function storageSettled(state) {
    return state.queue.then(() => state.failed);
}

/**
 * Calls the program when its files may have changed: a moment after a person's press or key, and at once when the page is hidden
 * or left, which is the last a page is sure to hear before it is closed.
 * @param {object} state The storage's state.
 * @param {Function} changed The program's call.
 */
export function storageWatch(state, changed) {
    let timer = 0;
    const soon = () => {
        clearTimeout(timer);
        timer = setTimeout(changed, storageQuietMilliseconds);
    };
    const now = () => {
        clearTimeout(timer);
        changed();
    };
    addEventListener('pointerup', soon, { capture: true, passive: true });
    addEventListener('keyup', soon, { capture: true, passive: true });
    addEventListener('pagehide', now);
    document.addEventListener('visibilitychange', () => {
        if (document.visibilityState === 'hidden') {
            now();
        }
    });
    state.changed = now;
}

/**
 * Asks the program now what changed, as a test does in place of a press.
 * @param {object} state The storage's state.
 */
export function storageAsk(state) {
    state.changed?.();
}
