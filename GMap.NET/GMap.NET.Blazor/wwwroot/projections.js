const radians = Math.PI / 180;
const semiMajor = 6378137;
const flattening = 1 / 298.257222101;
const eccentricity = flattening * (2 - flattening);
const secondEccentricity = eccentricity / (1 - eccentricity);
const scales = [6000000, 3000000, 2000000, 1000000, 500000, 200000, 100000,
    50000, 25000, 10000, 5000, 2000, 1000].map(scale => 3779.52 / scale);
const southWest = [53.33, 20.22];
const northEast = [56.55, 27.11];

// EPSG:3346 uses Transverse Mercator on GRS80 with a 24° central meridian.
function project(latitude, longitude) {
    const phi = latitude * radians;
    const sin = Math.sin(phi);
    const cos = Math.cos(phi);
    const tanSquared = Math.tan(phi) ** 2;
    const c = secondEccentricity * cos ** 2;
    const a = cos * (longitude - 24) * radians;
    const e = eccentricity;
    const meridian = semiMajor * (
        (1 - e / 4 - 3 * e ** 2 / 64 - 5 * e ** 3 / 256) * phi
        - (3 * e / 8 + 3 * e ** 2 / 32 + 45 * e ** 3 / 1024) * Math.sin(2 * phi)
        + (15 * e ** 2 / 256 + 45 * e ** 3 / 1024) * Math.sin(4 * phi)
        - 35 * e ** 3 / 3072 * Math.sin(6 * phi));
    const n = semiMajor / Math.sqrt(1 - e * sin ** 2);
    return [
        500000 + 0.9998 * n * (a + (1 - tanSquared + c) * a ** 3 / 6
            + (5 - 18 * tanSquared + tanSquared ** 2 + 72 * c - 58 * secondEccentricity) * a ** 5 / 120),
        0.9998 * (meridian + n * Math.tan(phi) * (a ** 2 / 2
            + (5 - tanSquared + 9 * c + 4 * c ** 2) * a ** 4 / 24
            + (61 - 58 * tanSquared + tanSquared ** 2 + 600 * c - 330 * secondEccentricity) * a ** 6 / 720))
    ];
}

export function mapOptions(leaflet, id) {
    if (id !== "lks94" && id !== "lks94Relief") return {};

    const bounds = leaflet.latLngBounds(southWest, northEast);
    const boundary = [bounds.getSouthWest(), bounds.getNorthWest(), bounds.getNorthEast(), bounds.getSouthEast(),
        leaflet.latLng(southWest[0], 24)];
    const projection = {
        bounds: leaflet.bounds(boundary.map(point => leaflet.point(project(point.lat, point.lng)))),
        project: point => leaflet.point(project(point.lat, point.lng)),
        unproject(point) {
            let latitude = point.y / 111000;
            let longitude = 24 + (point.x - 500000) / 64000;
            const step = 0.00001;
            // Invert the same forward projection used for map overlays.
            for (let i = 0; i < 4; i++) {
                const [x, y] = project(latitude, longitude);
                const [xLat, yLat] = project(latitude + step, longitude);
                const [xLng, yLng] = project(latitude, longitude + step);
                const determinant = (xLat - x) * (yLng - y) - (xLng - x) * (yLat - y);
                latitude += step * ((point.x - x) * (yLng - y) - (point.y - y) * (xLng - x)) / determinant;
                longitude += step * ((xLat - x) * (point.y - y) - (yLat - y) * (point.x - x)) / determinant;
            }
            return leaflet.latLng(latitude, longitude);
        }
    };
    return {
        maxBounds: bounds,
        crs: leaflet.extend({}, leaflet.CRS.Earth, {
            code: "EPSG:3346",
            wrapLng: undefined,
            projection,
            transformation: leaflet.transformation(1, 5122000, -1, id === "lks94" ? 10000100 : 10325013.240285),
            scale(zoom) {
                const level = Math.floor(zoom);
                const scale = scales[level];
                return zoom === level ? scale : scale + (scales[level + 1] - scale) * (zoom - level);
            },
            zoom(scale) {
                const upper = scales.findIndex(value => value >= scale);
                if (upper <= 0) return upper === 0 ? 0 : scales.length - 1;
                return upper - 1 + (scale - scales[upper - 1]) / (scales[upper] - scales[upper - 1]);
            }
        })
    };
}
