using GMap.NET.Geometry;
using GMap.NET.Controls;
using System;
using System.Collections.Generic;

namespace GMap.NET.Services
{
    /// <summary>
    ///     Traffic status code used by the traffic service contracts.
    /// </summary>
    public enum TrafficStatusCode
    {
        UNKNOWN_ERROR,
        OK,
        ZERO_RESULTS,
        INVALID_REQUEST,
        REQUEST_DENIED,
        OVER_QUERY_LIMIT,
        ERROR,
        EXCEPTION_IN_CODE,
        NOT_SUPPORTED
    }

    /// <summary>
    ///     Provides traffic incidents for a geographic area.
    /// </summary>
    public interface TrafficProvider
    {
        /// <summary>
        ///     Gets traffic incidents within <paramref name="bounds" />.
        /// </summary>
        IReadOnlyList<TrafficIncident> GetTrafficIncidents(RectLatLng bounds, out TrafficStatusCode status);
    }

    /// <summary>
    ///     Provides traffic flow information for a geographic area.
    /// </summary>
    public interface TrafficFlowProvider
    {
        /// <summary>
        ///     Gets traffic flow segments within <paramref name="bounds" />.
        /// </summary>
        IReadOnlyList<TrafficFlowSegment> GetTrafficFlow(RectLatLng bounds, out TrafficStatusCode status);
    }

    /// <summary>
    ///     A traffic incident, closure, construction, or other event reported by a provider.
    /// </summary>
    public sealed class TrafficIncident
    {
        public string Id { get; set; }
        public string Type { get; set; }
        public string Severity { get; set; }
        public string Description { get; set; }
        public string RoadName { get; set; }
        public PointLatLng? Location { get; set; }
        public PointLatLng? StartLocation { get; set; }
        public PointLatLng? EndLocation { get; set; }
        public double? DelaySeconds { get; set; }
        public DateTime? StartTime { get; set; }
        public DateTime? EndTime { get; set; }
        public bool? IsRoadClosed { get; set; }
        public string Provider { get; set; }
        public object Tag { get; set; }
    }

    /// <summary>
    ///     A traffic flow sample for a road segment.
    /// </summary>
    public sealed class TrafficFlowSegment
    {
        public string RoadName { get; set; }
        public PointLatLng? Location { get; set; }
        public double? SpeedKph { get; set; }
        public double? FreeFlowSpeedKph { get; set; }
        public double? Confidence { get; set; }
        public List<PointLatLng> Points { get; set; }
        public string Provider { get; set; }
        public object Tag { get; set; }
    }
}
