const maps = new WeakMap();
const coordinates = point => [point.latitude, point.longitude];

function attribution(layer) {
    const text = document.createElement("span");
    text.textContent = layer.attribution;
    if (!layer.attributionUrl) return text.innerHTML;

    const url = new URL(layer.attributionUrl, document.baseURI);
    if (url.protocol !== "https:" && url.protocol !== "http:") return text.innerHTML;
    const link = document.createElement("a");
    link.href = url.href;
    link.textContent = layer.attribution;
    return link.outerHTML;
}

export function render(element, receiver, center, zoom, layer, markers, route) {
    if (!element.isConnected) return;
    const leaflet = globalThis.L;
    if (!leaflet) throw new Error("Include Leaflet before Blazor starts.");

    let state = maps.get(element);
    if (!state) {
        const map = leaflet.map(element);
        state = { map, overlays: leaflet.layerGroup().addTo(map) };
        maps.set(element, state);
        map.on("click", event => {
            receiver.invokeMethodAsync("NotifyMapClick", event.latlng.lat, event.latlng.lng).catch(() => {});
        });
        const resize = new ResizeObserver(() => map.invalidateSize({ pan: false }));
        resize.observe(element);
        const observer = new MutationObserver(() => {
            if (!element.isConnected) {
                observer.disconnect();
                resize.disconnect();
                map.remove();
                maps.delete(element);
            }
        });
        observer.observe(document.body, { childList: true, subtree: true });
    }

    const layerKey = JSON.stringify(layer);
    if (state.layerKey !== layerKey) {
        state.tiles?.forEach(tile => tile.remove());
        state.map.setMinZoom(layer.minZoom);
        state.map.setMaxZoom(layer.maxZoom);
        const urls = [layer.urlTemplate, ...layer.overlayUrlTemplates].filter(Boolean);
        state.tiles = urls.map((url, index) => leaflet.tileLayer(url, {
            attribution: index === 0 ? attribution(layer) : "",
            minZoom: layer.minZoom, maxZoom: layer.maxZoom
        }).addTo(state.map));
        state.layerKey = layerKey;
    }

    const viewKey = JSON.stringify([center.latitude, center.longitude, zoom]);
    if (state.viewKey !== viewKey) {
        state.map.setView(coordinates(center), Math.max(layer.minZoom, Math.min(zoom, layer.maxZoom)));
        state.viewKey = viewKey;
    }

    const overlayKey = JSON.stringify([markers, route]);
    if (state.overlayKey !== overlayKey) {
        state.overlays.clearLayers();
        for (const marker of markers) {
            const label = document.createElement("span");
            label.textContent = marker.label;
            leaflet.circleMarker(coordinates(marker.position), {
                radius: 7, color: "#fff", weight: 2, fillColor: "#ac392c", fillOpacity: 1
            }).bindPopup(label).addTo(state.overlays);
        }
        state.route = route.length > 1
            ? leaflet.polyline(route.map(coordinates), { color: "#087f77", weight: 5 }).addTo(state.overlays)
            : null;
        state.overlayKey = overlayKey;
    }
}

export function fitRoute(element) {
    const state = maps.get(element);
    if (state?.route) {
        state.map.fitBounds(state.route.getBounds(), { padding: [30, 30], maxZoom: 17 });
    }
}
