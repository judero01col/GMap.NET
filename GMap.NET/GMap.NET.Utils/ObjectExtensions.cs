using GMap.NET.Geometry;
using GMap.NET.Projections;
using System;
using System.Linq;
using System.Windows.Forms;
using System.Collections.Generic;
using GMap.NET.MapProviders;
using GMap.NET.WindowsForms.Markers;
using LINQPad;

namespace GMap.NET.WindowsForms.MapUtils
{
    public static class ObjectExtensions
    {
        private static readonly object PanelSync = new object();
        public static IEnumerable<T> DumpMarkers<T>(this IEnumerable<T> items, Func<T, (double latitude, double longitude)> coordinateSelector, Func<T, string> tooltipSelector = null, string panel = "Map", string overlay = "Markers", Func<T, GMarkerGoogleType> markerTypeSelector = null, Action<T, GoogleMarkerWithData> config = null)
        {
            if (panel == null) throw new ArgumentNullException(nameof(panel));

            var mapControl = GetOrCreateMapControl(panel);

            var mapOverlay = mapControl.GetMapOverlay(overlay);

            var list = new List<T>();

            foreach (var item in items)
            {
                var marker = new GoogleMarkerWithData(coordinateSelector(item), markerTypeSelector?.Invoke(item) ?? GMarkerGoogleType.red, item)
                {
                    ToolTipText = tooltipSelector?.Invoke(item) ?? item.ToString()
                };

                config?.Invoke(item, marker);
                mapOverlay.Markers.Add(marker);
                list.Add(item);
            }
            return list;
        }

        public static IEnumerable<T> DumpRoute<T>(this IEnumerable<T> items, Func<T, (double latitude, double longitude)> coordinateSelector, string routeName = "Route", string panel = "Map", string overlay = "Routes", Action<GMapRoute> config = null)
        {
            if (panel == null) throw new ArgumentNullException(nameof(panel));

            var mapControl = GetOrCreateMapControl(panel);

            var mapOverlay = mapControl.GetMapOverlay(overlay);
            var route = new GMapRoute(routeName);
            config?.Invoke(route);
            mapOverlay.Routes.Add(route);
            var list = new List<T>();
            foreach (var item in items)
            {
                var (latitude, longitude) = coordinateSelector(item);
                route.Points.Add(new PointLatLng(latitude, longitude));
                list.Add(item);
            }
            return list;
        }

        public static IEnumerable<T> DumpRoute<T>(this IEnumerable<T> items, Func<T, string> encodedPolylineSelector, Func<T, string> routeNameSelector = null, string panel = "Map", string overlay = "Routes", Action<T, GMapRoute> config = null)
        {
            var list = new List<T>();
            foreach (var item in items)
            {
                PureProjection.PolylineDecode(encodedPolylineSelector(item))
                    .DumpRoute(point => (point.Lat, point.Lng), routeNameSelector?.Invoke(item), panel, overlay,
                        route => config?.Invoke(item, route));
                list.Add(item);
            }
            return list;
        }

        public static GMapOverlay GetMapOverlay(this GMapControl mapControl, string overlay)
        {
            GMapOverlay mapOverlay;
            lock (mapControl)
            {
                mapOverlay = mapControl.Overlays.FirstOrDefault(o => o.Id == overlay);
                if (mapOverlay == null)
                {
                    mapOverlay = new GMapOverlay(overlay);
                    mapControl.Overlays.Add(mapOverlay);
                }
            }
            return mapOverlay;
        }

#if NETFRAMEWORK
        public static GMapControl GetMapControl(this DataContextBase _, string panel = "Map")
#else
        public static GMapControl GetMapControl(string panel = "Map")
#endif
        {
            return GetOrCreateMapControl(panel);
        }

        private static GMapControl GetOrCreateMapControl(string panel)
        {
            GMapControl mapControl;
            lock (PanelSync)
            {
#if NETFRAMEWORK
                mapControl = (GMapControl)PanelManager.GetOutputPanel(panel)?.GetControl();
#else
                mapControl = (GMapControl)PanelManager.GetPanelControl(panel);
#endif
                if (mapControl == null)
                {
                    mapControl = new GMapControl
                    {
                        MapProvider = GMapProviders.GoogleMap,
                        MinZoom = 0,
                        MaxZoom = 18,
                        CanDragMap = true,
                        DragButton = MouseButtons.Left,
                        IgnoreMarkerOnMouseWheel = true,
                    };
                    var timer = new System.Timers.Timer();
                    timer.Elapsed += (sender, e) =>
                    {
                        timer.Stop();
                        var rect = mapControl.Overlays
                            .SelectMany(o => new[]
                            {
                            mapControl.GetRectOfAllMarkers(o.Id),
                            mapControl.GetRectOfAllRoutes(o.Id),
                            })
                            .Where(r => r.HasValue)
                            .Select(r => r.Value)
                            .Aggregate((c, a) => RectLatLng.Union(a, c));
                        mapControl.SetZoomToFitRect(rect);
                        timer.Dispose();
                    };
                    mapControl.Load += (sender, e) => timer.Start();
                    mapControl.OnMarkerClick += (marker, sender) =>
                    {
                        switch (marker)
                        {
                            case GoogleMarkerWithData markerWithData:
                                markerWithData.Item.Dump();
                                break;
                        }
                    };
                    PanelManager.DisplayControl(mapControl, panel);
                }
            }
            return mapControl;
        }

#if !NETFRAMEWORK
        // LINQPad supplies its desktop panel API at runtime. Its NuGet reference omits that API.
        private static class PanelManager
        {
            private static readonly Type ManagerType = Type.GetType("LINQPad.PanelManager, LINQPad.Runtime.UI", throwOnError: true);
            private static readonly System.Reflection.MethodInfo FindPanel = ManagerType.GetMethod("GetOutputPanel", new[] { typeof(string) });
            private static readonly System.Reflection.MethodInfo DisplayPanel = ManagerType.GetMethod("DisplayControl", new[] { typeof(Control), typeof(string) });
            private static readonly System.Reflection.MethodInfo ReadControl = FindPanel.ReturnType.GetMethod("GetControl", Type.EmptyTypes);

            public static Control GetPanelControl(string title)
            {
                var panel = FindPanel.Invoke(null, new object[] { title });
                return panel == null ? null : (Control)ReadControl.Invoke(panel, null);
            }

            public static void DisplayControl(Control control, string title)
            {
                DisplayPanel.Invoke(null, new object[] { control, title });
            }
        }
#endif

        public class GoogleMarkerWithData : GMarkerGoogle
        {
            public object Item { get; }

            public GoogleMarkerWithData((double latitude, double longitude) coords, GMarkerGoogleType markerType, object item)
                : base(new PointLatLng(coords.latitude, coords.longitude), markerType)
            {
                Item = item;
            }
        }
    }
}
