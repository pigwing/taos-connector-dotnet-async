using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace TDengine.Driver.Client
{
    // An async statement owns its snapshots until execution/reset. Each AddBatch
    // can append a different CLR representation of the same database type.
    internal sealed class Stmt2FixedColumn
    {
        private readonly List<Array> _segments = new List<Array>(1);
        internal int Count { get; private set; }

        internal void Add(Array values)
        {
            var count = checked(Count + values.Length);
            _segments.Add((Array)values.Clone());
            Count = count;
        }

        internal void Append(Stmt2FixedColumn source)
        {
            var count = checked(Count + source.Count);
            _segments.AddRange(source._segments);
            Count = count;
        }

        // Mixed row/column bindings use the existing row writer, in bind order.
        internal void AppendTo(List<object> rows)
        {
            foreach (var segment in _segments)
                for (var i = 0; i < segment.Length; i++)
                    rows.Add(segment.GetValue(i));
        }

        internal void Write(Span<byte> nulls, Span<byte> data, TDenginePrecision precision)
        {
            var width = data.Length / Count;
            foreach (var segment in _segments)
            {
                var bytes = checked(segment.Length * width);
                WriteSegment(segment, nulls.Slice(0, segment.Length), data.Slice(0, bytes), precision);
                nulls = nulls.Slice(segment.Length);
                data = data.Slice(bytes);
            }
        }

        private static void WriteSegment(Array segment, Span<byte> nulls, Span<byte> data, TDenginePrecision precision)
        {
            switch (segment)
            {
                case sbyte[] values: MemoryMarshal.AsBytes(values.AsSpan()).CopyTo(data); return;
                case byte[] values: MemoryMarshal.AsBytes(values.AsSpan()).CopyTo(data); return;
                case short[] values: MemoryMarshal.AsBytes(values.AsSpan()).CopyTo(data); return;
                case ushort[] values: MemoryMarshal.AsBytes(values.AsSpan()).CopyTo(data); return;
                case int[] values: MemoryMarshal.AsBytes(values.AsSpan()).CopyTo(data); return;
                case uint[] values: MemoryMarshal.AsBytes(values.AsSpan()).CopyTo(data); return;
                case long[] values: MemoryMarshal.AsBytes(values.AsSpan()).CopyTo(data); return;
                case ulong[] values: MemoryMarshal.AsBytes(values.AsSpan()).CopyTo(data); return;
                case float[] values: MemoryMarshal.AsBytes(values.AsSpan()).CopyTo(data); return;
                case double[] values: MemoryMarshal.AsBytes(values.AsSpan()).CopyTo(data); return;
                case sbyte?[] values: WriteNullable(values, nulls, data); return;
                case byte?[] values: WriteNullable(values, nulls, data); return;
                case short?[] values: WriteNullable(values, nulls, data); return;
                case ushort?[] values: WriteNullable(values, nulls, data); return;
                case int?[] values: WriteNullable(values, nulls, data); return;
                case uint?[] values: WriteNullable(values, nulls, data); return;
                case long?[] values: WriteNullable(values, nulls, data); return;
                case ulong?[] values: WriteNullable(values, nulls, data); return;
                case float?[] values: WriteNullable(values, nulls, data); return;
                case double?[] values: WriteNullable(values, nulls, data); return;
                case bool[] values:
                    for (var i = 0; i < values.Length; i++)
                        data[i] = values[i] ? (byte)1 : (byte)0;
                    return;
                case bool?[] values:
                    for (var i = 0; i < values.Length; i++)
                    {
                        if (!values[i].HasValue) nulls[i] = 1;
                        else data[i] = values[i].Value ? (byte)1 : (byte)0;
                    }
                    return;
                case DateTime[] values:
                    for (var i = 0; i < values.Length; i++)
                        WriteTimestamp(data, i, TDengineConstant.ConvertDateTimeToTimestamp(values[i], precision));
                    return;
                case DateTimeOffset[] values:
                    for (var i = 0; i < values.Length; i++)
                        WriteTimestamp(data, i, TDengineConstant.ConvertDateTimeOffsetToTimestamp(values[i], precision));
                    return;
                case DateTime?[] values:
                    for (var i = 0; i < values.Length; i++)
                    {
                        if (!values[i].HasValue) nulls[i] = 1;
                        else WriteTimestamp(data, i, TDengineConstant.ConvertDateTimeToTimestamp(values[i].Value, precision));
                    }
                    return;
                case DateTimeOffset?[] values:
                    for (var i = 0; i < values.Length; i++)
                    {
                        if (!values[i].HasValue) nulls[i] = 1;
                        else WriteTimestamp(data, i, TDengineConstant.ConvertDateTimeOffsetToTimestamp(values[i].Value, precision));
                    }
                    return;
                default:
                    throw new NotSupportedException("Unsupported fixed-width statement column.");
            }
        }

        private static void WriteTimestamp(Span<byte> data, int index, long timestamp)
        {
            BinaryPrimitives.WriteInt64LittleEndian(data.Slice(index * sizeof(long)), timestamp);
        }

        private static void WriteNullable<T>(T?[] values, Span<byte> nulls, Span<byte> data) where T : struct
        {
            var width = data.Length / values.Length;
            for (var i = 0; i < values.Length; i++)
            {
                if (!values[i].HasValue)
                {
                    nulls[i] = 1;
                    continue;
                }

                var value = values[i].Value;
#if NET8_0_OR_GREATER
                MemoryMarshal.Write(data.Slice(i * width), in value);
#else
                MemoryMarshal.Write(data.Slice(i * width), ref value);
#endif
            }
        }
    }
}
