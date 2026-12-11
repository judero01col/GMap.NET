import { createTiles, cacheCommand, download, saveMap } from "./tiles.js";
import { mapOptions } from "./projections.js";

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

export function render(element, receiver, center, zoom, layer, markers, route, interaction, images = []) {
    if (!element.isConnected) return;
    const leaflet = globalThis.L;
    if (!leaflet) throw new Error("Include Leaflet before Blazor starts.");

    let state = maps.get(element);
    if (state && state.projection !== layer.projection) {
        state.dispose();
        state = null;
    }
    if (!state) {
        const map = leaflet.map(element, { ...mapOptions(leaflet, layer.projection),
            minZoom: layer.minZoom, maxZoom: layer.maxZoom });
        state = { map, projection: layer.projection, overlays: leaflet.layerGroup().addTo(map),
            animation: leaflet.layerGroup().addTo(map) };
        maps.set(element, state);
        map.on("click", event => {
            receiver.invokeMethodAsync("NotifyMapClick", event.latlng.lat, event.latlng.lng).catch(() => {});
        });
        map.on("moveend", () => {
            const point = map.getCenter();
            receiver.invokeMethodAsync("NotifyViewChange", point.lat, point.lng, Math.round(map.getZoom())).catch(() => {});
        });
        const resize = new ResizeObserver(() => map.invalidateSize({ pan: false }));
        resize.observe(element);
        const observer = new MutationObserver(() => {
            if (!element.isConnected) {
                state.dispose();
            }
        });
        state.dispose = () => {
            observer.disconnect();
            resize.disconnect();
            clearInterval(state.timer);
            state.vehicleRequest?.abort();
            map.remove();
            maps.delete(element);
        };
        observer.observe(document.body, { childList: true, subtree: true });
    }

    const layerKey = JSON.stringify([layer, interaction.cacheMode, interaction.showGrid]);
    if (state.layerKey !== layerKey) {
        state.tiles?.forEach(tile => tile.remove());
        state.map.setMinZoom(layer.minZoom);
        state.map.setMaxZoom(layer.maxZoom);
        const urls = [layer.urlTemplate, ...layer.overlayUrlTemplates].filter(Boolean);
        state.tiles = urls.map((url, index) => createTiles(leaflet, url, {
            attribution: index === 0 ? attribution(layer) : "",
            minZoom: layer.minZoom, maxZoom: layer.maxZoom
        }, layer.allowOffline, interaction.cacheMode, interaction.showGrid && index === urls.length - 1).addTo(state.map));
        const sourceIds = [layer.tileSourceId, ...(layer.overlayTileSourceIds ?? [])].filter(Boolean);
        sourceIds.forEach((sourceId, index) => {
            const tileSource = leaflet.GridLayer.extend({
                createTile(coords, done) {
                    const image = document.createElement("img");
                    image.alt = "";
                    image.onload = () => done(null, image);
                    image.onerror = () => done(new Error("Invalid raster tile"), image);
                    receiver.invokeMethodAsync("RequestRasterTile", sourceId, coords.z, coords.x, coords.y)
                        .then(source => {
                            if (!source?.startsWith("data:image/")) throw new Error("Raster tile unavailable");
                            image.src = source;
                        }).catch(error => done(error, image));
                    return image;
                }
            });
            const nativeLayer = new tileSource({ attribution: index === 0 ? attribution(layer) : "", minZoom: layer.minZoom,
                maxZoom: layer.maxZoom });
            let loadedTile = false;
            let failedTile = false;
            nativeLayer.on("tileload", () => { loadedTile = true; });
            nativeLayer.on("tileerror", () => { failedTile = true; });
            nativeLayer.once("load", () => {
                if (failedTile && !loadedTile && state.map.hasLayer(nativeLayer)) {
                    receiver.invokeMethodAsync("NotifyTileSourceUnavailable", sourceId).catch(() => {});
                }
            });
            state.tiles.push(nativeLayer.addTo(state.map));
        });
        state.layerKey = layerKey;
    }
    state.layer = layer;
    state.cacheMode = interaction.cacheMode;
    interaction.canDrag ? state.map.dragging.enable() : state.map.dragging.disable();

    const viewKey = JSON.stringify([center.latitude, center.longitude, zoom]);
    if (state.viewKey !== viewKey) {
        const bounds = state.map.options.maxBounds;
        const position = bounds && !bounds.contains(coordinates(center)) ? bounds.getCenter() : coordinates(center);
        state.map.setView(position, Math.max(layer.minZoom, Math.min(zoom, layer.maxZoom)));
        state.viewKey = viewKey;
    }

    const overlayKey = JSON.stringify([markers, route, interaction.currentMarker,
        interaction.selectedArea, interaction.routes, interaction.polygons, images]);
    if (state.overlayKey !== overlayKey) {
        state.overlays.clearLayers();
        for (const image of images) {
            let url;
            try { url = new URL(image.url, document.baseURI); } catch { continue; }
            if (!["http:", "https:", "blob:"].includes(url.protocol)
                && !/^data:image\/(png|jpeg|gif|webp);base64,/i.test(image.url)) continue;
            leaflet.imageOverlay(url.href, [coordinates(image.southWest), coordinates(image.northEast)],
                { opacity: image.opacity, alt: image.label }).addTo(state.overlays);
        }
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
        state.markers = markers;
        for (const path of interaction.routes) {
            const line = leaflet.polyline(path.points.map(coordinates), { color: "#087f77", weight: 5 });
            line.bindPopup(labelFor(path.label)).addTo(state.overlays);
            line.on("mouseover", () => line.setStyle({ weight: 8 }));
            line.on("mouseout", () => line.setStyle({ weight: 5 }));
        }
        for (const path of interaction.polygons) {
            const polygon = leaflet.polygon(path.points.map(coordinates), { color: "#aa4a25" });
            polygon.bindPopup(labelFor(path.label)).addTo(state.overlays);
            polygon.on("mouseover", () => polygon.setStyle({ fillOpacity: .4 }));
            polygon.on("mouseout", () => polygon.setStyle({ fillOpacity: .2 }));
        }
        if (interaction.selectedArea) {
            leaflet.rectangle([coordinates(interaction.selectedArea.first), coordinates(interaction.selectedArea.second)],
                { color: "#3b66a4", dashArray: "6 4", interactive: false }).addTo(state.overlays);
        }
        if (interaction.currentMarker) {
            const pin = leaflet.marker(coordinates(interaction.currentMarker), { draggable: true, title: "Current position" });
            pin.addTo(state.overlays).on("dragend", () => {
                const point = pin.getLatLng();
                receiver.invokeMethodAsync("NotifyMarkerDrag", point.lat, point.lng).catch(() => {});
            });
        }
        state.overlayKey = overlayKey;
    }

    const animationKey = JSON.stringify([interaction.animation, interaction.liveVehiclesUrl,
        interaction.animation === "transport" ? interaction.animationPath : null]);
    if (state.animationKey !== animationKey) {
        updateAnimation(leaflet, state, interaction, receiver);
        state.animationKey = animationKey;
    }
}

function labelFor(value) {
    const element = document.createElement("span");
    element.textContent = value;
    return element;
}

function updateAnimation(leaflet, state, interaction, receiver) {
    clearInterval(state.timer);
    state.vehicleRequest?.abort();
    state.vehicleRequest = null;
    state.animation.clearLayers();
    if (interaction.animation === "performance") {
        const origin = state.map.getCenter();
        const markers = Array.from({ length: 120 }, () =>
            leaflet.circleMarker(origin, { radius: 3, weight: 1, interactive: false }).addTo(state.animation));
        let frame = 0;
        state.timer = setInterval(() => {
            frame += .05;
            markers.forEach((marker, index) => {
                const angle = frame + index * .1;
                const radius = .002 + index * .00005;
                marker.setLatLng([origin.lat + radius * Math.sin(angle), origin.lng + radius * Math.cos(angle)]);
            });
        }, 44);
    }
    if (interaction.animation === "transport" && interaction.animationPath.length > 1) {
        const path = interaction.animationPath;
        const marker = leaflet.circleMarker(coordinates(path[0]), { radius: 9, color: "#3b66a4" })
            .bindPopup(labelFor("Simulated vehicle")).addTo(state.animation);
        let frame = 0;
        state.timer = setInterval(() => {
            frame = (frame + 1) % ((path.length - 1) * 20);
            const index = Math.floor(frame / 20);
            const fraction = (frame % 20) / 20;
            const a = path[index], b = path[index + 1];
            marker.setLatLng([a.latitude + fraction * (b.latitude - a.latitude),
                a.longitude + fraction * (b.longitude - a.longitude)]);
        }, 150);
    }
    if (interaction.animation === "vilnius" && interaction.liveVehiclesUrl) {
        const url = new URL(interaction.liveVehiclesUrl, document.baseURI);
        if (url.origin !== location.origin) return;
        const controller = new AbortController();
        state.vehicleRequest = controller;
        const refresh = async () => {
            let count = -1;
            try {
                const response = await fetch(url, { signal: controller.signal, cache: "no-store" });
                if (!response.ok) throw new Error("Live vehicles unavailable");
                const vehicles = await response.json();
                if (controller.signal.aborted) return;
                state.animation.clearLayers();
                for (const vehicle of vehicles) {
                    leaflet.circleMarker(coordinates(vehicle.position), { radius: 5, color: "#3b66a4", weight: 2 })
                        .bindPopup(labelFor(vehicle.label)).addTo(state.animation);
                }
                count = vehicles.length;
            } catch {
                if (!controller.signal.aborted) state.animation.clearLayers();
            }
            if (!controller.signal.aborted) {
                receiver.invokeMethodAsync("NotifyLiveVehicleCount", count).catch(() => {});
            }
        };
        refresh();
        state.timer = setInterval(refresh, 15000);
    }
}

export async function command(element, name, argument) {
    const state = maps.get(element);
    if (!state) return null;
    switch (name) {
        case "setView":
            state.map.setView(coordinates(argument.center), argument.zoom);
            return true;
        case "fitMarkers":
            if (state.markers.length) state.map.fitBounds(state.markers.map(marker => coordinates(marker.position)),
                { padding: [30, 30], maxZoom: 17 });
            return true;
        case "fitPath":
            if (argument.length) state.map.fitBounds(argument.map(coordinates), { padding: [30, 30], maxZoom: 17 });
            return true;
        case "reload":
            state.tiles.forEach(tile => tile.redraw());
            return true;
        case "save":
            return await saveMap(element, state.layer.attribution);
        case "downloadData":
            download(new Blob([argument], { type: "application/json" }), "gmap-overlays.json");
            return true;
        default:
            return await cacheCommand(state, name, argument);
    }
}

export function fitRoute(element) {
    const state = maps.get(element);
    if (state?.route) {
        state.map.fitBounds(state.route.getBounds(), { padding: [30, 30], maxZoom: 17 });
    }
}
