const cacheName = "gmap-demo-raster-v1";
const capacity = 120;
const maxTileSize = 1024 * 1024;
const maxArchiveSize = 16 * 1024 * 1024;
const imageTypes = new Set(["image/png", "image/jpeg", "image/webp", "image/gif"]);

export function createTiles(leaflet, url, options, allowOffline, mode, grid) {
    if (!allowOffline && !grid) return leaflet.tileLayer(url, options);
    const RasterLayer = leaflet.TileLayer.extend({
        createTile(coords, done) {
            const tile = document.createElement("div");
            const img = document.createElement("img");
            img.alt = "";
            img.dataset.rasterTile = "";
            img.draggable = false;
            img.style.cssText = "width:100%;height:100%;display:block";
            tile.append(img);
            if (grid) {
                tile.style.outline = "1px solid #345f8e";
                const label = document.createElement("span");
                label.className = "gmap-tile-label";
                label.textContent = coords.z + "/" + coords.x + "/" + coords.y;
                tile.append(label);
            }
            const address = this.getTileUrl(coords);
            if (allowOffline && mode !== "server" && globalThis.caches) {
                loadTile(address, mode).then(async response => {
                    const blob = await response.blob();
                    if (!imageTypes.has(blob.type)) throw new Error("Invalid tile");
                    const objectUrl = URL.createObjectURL(blob);
                    img.onload = () => { URL.revokeObjectURL(objectUrl); done(null, tile); };
                    img.onerror = () => { URL.revokeObjectURL(objectUrl); done(new Error("Invalid tile"), tile); };
                    img.src = objectUrl;
                }).catch(error => done(error, tile));
            } else {
                img.onload = () => done(null, tile);
                img.onerror = () => done(new Error("Tile unavailable"), tile);
                img.src = address;
            }
            return tile;
        }
    });
    return new RasterLayer(url, options);
}

async function loadTile(url, mode) {
    const cache = await caches.open(cacheName);
    const cached = await cache.match(url);
    if (cached) return cached;
    if (mode === "offline") throw new Error("Tile not cached");
    const response = await fetch(url);
    const length = Number(response.headers.get("Content-Length"));
    if (!response.ok || !imageTypes.has(response.headers.get("Content-Type"))) throw new Error("Tile unavailable");
    if (length > 0 && length <= maxTileSize) {
        await cache.put(url, response.clone());
        const keys = await cache.keys();
        await Promise.all(keys.slice(0, Math.max(0, keys.length - capacity)).map(key => cache.delete(key)));
    }
    return response;
}

export function download(blob, name) {
    const url = URL.createObjectURL(blob);
    const link = document.createElement("a");
    link.href = url;
    link.download = name;
    link.click();
    setTimeout(() => URL.revokeObjectURL(url), 1000);
}

function dataUrl(blob) {
    return new Promise((resolve, reject) => {
        const reader = new FileReader();
        reader.onload = () => resolve(reader.result);
        reader.onerror = reject;
        reader.readAsDataURL(blob);
    });
}

export async function cacheCommand(state, name, argument) {
    if (!globalThis.caches) return "Browser cache requires HTTPS or localhost.";
    if (name === "clearCache") {
        await caches.delete(cacheName);
        state.tiles.forEach(tile => tile.redraw());
        return "The demo tile cache was cleared.";
    }
    if (!state.layer.allowOffline) return "Select a local MBTiles layer to use the tile cache.";
    const cache = await caches.open(cacheName);
    const template = state.layer.urlTemplate;
    const sample = new URL(template.replace("{z}", "0").replace("{x}", "0").replace("{y}", "0"), document.baseURI);
    const prefix = sample.pathname.slice(0, sample.pathname.lastIndexOf("/0/0/0") + 1);
    const belongsToLayer = value => {
        const url = new URL(value);
        return url.origin === sample.origin && url.search === sample.search &&
            url.pathname.startsWith(prefix) && /^\d+\/\d+\/\d+$/.test(url.pathname.slice(prefix.length));
    };
    if (name === "exportCache") {
        const keys = (await cache.keys()).filter(key => belongsToLayer(key.url));
        const tiles = await Promise.all(keys.map(async key => {
            const response = await cache.match(key);
            return response && { url: key.url, data: await dataUrl(await response.blob()) };
        }));
        const entries = tiles.filter(Boolean);
        const archive = new Blob([JSON.stringify(entries)], { type: "application/json" });
        if (archive.size > maxArchiveSize) return "The cache exceeds the 16 MB export limit.";
        download(archive, "gmap-tiles.json");
        return "Exported " + entries.length + " tiles.";
    }
    if (name === "importCache") {
        const file = document.getElementById(argument)?.files?.[0];
        if (!file || file.size > maxArchiveSize) return "Choose a cache export up to 16 MB.";
        const records = JSON.parse(await file.text());
        if (!Array.isArray(records) || records.length > capacity) return "Invalid tile cache export.";
        const tiles = [];
        for (const tile of records) {
            if (typeof tile?.data !== "string" || typeof tile.url !== "string" ||
                !belongsToLayer(tile.url) || !/^data:image\/(png|jpeg|webp|gif);base64,/.test(tile.data))
                return "The export does not match this MBTiles layer.";
            const image = await (await fetch(tile.data)).blob();
            if (image.size > maxTileSize) return "Tile exceeds the cache size limit.";
            tiles.push([tile.url, image]);
        }
        for (const [url, image] of tiles) await cache.put(url, new Response(image));
        const keys = await cache.keys();
        await Promise.all(keys.slice(0, Math.max(0, keys.length - capacity)).map(key => cache.delete(key)));
        state.tiles.forEach(tile => tile.redraw());
        return "Imported " + tiles.length + " tiles.";
    }
    if (name === "prefetch") {
        if (!argument) return "Select two corners of a map area first.";
        const zoom = state.map.getZoom();
        const a = state.map.project([argument.first.latitude, argument.first.longitude], zoom).divideBy(256).floor();
        const b = state.map.project([argument.second.latitude, argument.second.longitude], zoom).divideBy(256).floor();
        const limit = 2 ** zoom - 1;
        const minX = Math.max(0, Math.min(a.x, b.x)), maxX = Math.min(limit, Math.max(a.x, b.x));
        const minY = Math.max(0, Math.min(a.y, b.y)), maxY = Math.min(limit, Math.max(a.y, b.y));
        const total = (maxX - minX + 1) * (maxY - minY + 1);
        if (total > 64) return "Select an area of at most 64 tiles at the current zoom.";
        let loaded = 0;
        for (let y = minY; y <= maxY; y++) {
            for (let x = minX; x <= maxX; x++) {
                const url = template.replace("{z}", zoom).replace("{x}", x).replace("{y}", y);
                try { await loadTile(url, "cache"); loaded++; } catch { }
            }
        }
        return "Cached " + loaded + " of " + total + " tiles at zoom " + zoom + ".";
    }
    return "Unknown map command.";
}

export async function saveMap(element, attribution) {
    const bounds = element.getBoundingClientRect();
    const width = Math.round(bounds.width), height = Math.round(bounds.height);
    const svg = document.createElementNS("http://www.w3.org/2000/svg", "svg");
    svg.setAttribute("width", width);
    svg.setAttribute("height", height);
    svg.setAttribute("viewBox", "0 0 " + width + " " + height);
    const add = (tag, attributes) => {
        const child = document.createElementNS(svg.namespaceURI, tag);
        for (const [key, value] of Object.entries(attributes)) child.setAttribute(key, value);
        svg.append(child);
        return child;
    };
    add("rect", { width, height, fill: "#dce7df" });
    const tiles = [...element.querySelectorAll(".leaflet-tile-loaded")];
    const rasters = await Promise.all(tiles.map(async tile => {
        const img = tile.matches("img") ? tile : tile.querySelector("[data-raster-tile]");
        if (!img?.naturalWidth) return null;
        const box = img.getBoundingClientRect();
        if (box.right <= bounds.left || box.left >= bounds.right || box.bottom <= bounds.top || box.top >= bounds.bottom)
            return null;
        try {
            const canvas = document.createElement("canvas");
            canvas.width = img.naturalWidth;
            canvas.height = img.naturalHeight;
            canvas.getContext("2d").drawImage(img, 0, 0);
            let href;
            try { href = canvas.toDataURL(); }
            catch {
                const response = await fetch(img.src);
                if (!response.ok) return null;
                const blob = await response.blob();
                if (!imageTypes.has(blob.type)) return null;
                href = await dataUrl(blob);
            }
            return { x: box.left - bounds.left, y: box.top - bounds.top, width: box.width, height: box.height, href };
        } catch { return null; }
    }));
    rasters.filter(Boolean).forEach(attributes => add("image", attributes));
    for (const overlay of element.querySelectorAll(".leaflet-overlay-pane svg")) {
        const box = overlay.getBoundingClientRect();
        const clone = overlay.cloneNode(true);
        clone.removeAttribute("style");
        clone.setAttribute("x", box.left - bounds.left);
        clone.setAttribute("y", box.top - bounds.top);
        svg.append(clone);
    }
    if (attribution) {
        add("rect", { y: height - 23, width, height: 23, fill: "#fff", opacity: ".85" });
        add("text", { x: 8, y: height - 7, "font-size": 12, "font-family": "sans-serif" }).textContent = attribution;
    }
    download(new Blob([new XMLSerializer().serializeToString(svg)], { type: "image/svg+xml" }), "gmap-view.svg");
    const count = rasters.filter(Boolean).length;
    return "Saved map image with " + count + " visible raster tiles.";
}
