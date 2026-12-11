using GMap.NET.Geometry;
using System;
using System.Collections.Generic;

namespace GMap.NET.MapProviders
{
    /// <summary>
    ///     Decoder for the HERE flexible polyline encoding.
    ///     https://github.com/heremaps/flexible-polyline
    /// </summary>
    internal static class FlexiblePolyline
    {
        private const string EncodingTable = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789-_";

        private static readonly sbyte[] DecodingTable =
        {
            62, -1, -1, 52, 53, 54, 55, 56, 57, 58, 59, 60, 61, -1, -1, -1, -1, -1, -1, -1,
            0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16, 17, 18, 19, 20, 21,
            22, 23, 24, 25, -1, -1, -1, -1, 63, -1, 26, 27, 28, 29, 30, 31, 32, 33, 34, 35,
            36, 37, 38, 39, 40, 41, 42, 43, 44, 45, 46, 47, 48, 49, 50, 51
        };

        public static List<PointLatLng> Decode(string encoded)
        {
            var points = new List<PointLatLng>();
            if (string.IsNullOrEmpty(encoded))
            {
                return points;
            }

            var values = DecodeUnsignedValues(encoded);
            if (values.Count < 2)
            {
                return points;
            }

            var header = values[1];
            var precision = (int)(header & 15);
            var thirdDimension = (int)((header >> 4) & 7);
            var factor = Math.Pow(10, precision);

            long lastLat = 0;
            long lastLng = 0;

            var index = 2;
            while (index < values.Count)
            {
                var deltaLat = ToSigned(values[index]);
                var deltaLng = ToSigned(values[index + 1]);
                lastLat += deltaLat;
                lastLng += deltaLng;

                points.Add(new PointLatLng(lastLat / factor, lastLng / factor));
                index += thirdDimension == 0 ? 2 : 3;
            }

            return points;
        }

        private static List<long> DecodeUnsignedValues(string encoded)
        {
            var result = new List<long>();
            long value = 0;
            var shift = 0;

            foreach (var character in encoded)
            {
                var decoded = DecodeChar(character);
                if (decoded < 0)
                {
                    throw new FormatException("Invalid flexible polyline character.");
                }

                value |= (long)(decoded & 0x1F) << shift;
                if ((decoded & 0x20) == 0)
                {
                    result.Add(value);
                    value = 0;
                    shift = 0;
                }
                else
                {
                    shift += 5;
                }
            }

            return result;
        }

        private static int DecodeChar(char character)
        {
            var index = character - 45;
            return index < 0 || index >= DecodingTable.Length ? -1 : DecodingTable[index];
        }

        private static long ToSigned(long value)
        {
            if ((value & 1) != 0)
            {
                value = ~value;
            }

            return value >> 1;
        }
    }
}
