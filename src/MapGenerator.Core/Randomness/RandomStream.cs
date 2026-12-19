using System;
using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;

namespace MapGenerator.Core;

// Version 1. Each logical task owns its stream, independent of the worker thread.
[System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "CA1711", Justification = "Stream denotes a reproducible sequence of random values.")]
public sealed class RandomStream
{
    private ulong state;

    public RandomStream(ulong seed, string stage, ulong entityId = 0)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(stage);
        byte[] key = new byte[16 + Encoding.UTF8.GetByteCount(stage)];
        BinaryPrimitives.WriteUInt64LittleEndian(key, seed);
        BinaryPrimitives.WriteUInt64LittleEndian(key.AsSpan(8), entityId);
        Encoding.UTF8.GetBytes(stage, key.AsSpan(16));
        state = BinaryPrimitives.ReadUInt64LittleEndian(SHA256.HashData(key));
    }

    // SplitMix64 requires arithmetic modulo 2^64.
    public ulong Next()
    {
        unchecked
        {
            ulong z = state += 0x9E3779B97F4A7C15UL;
            z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
            z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
            return z ^ (z >> 31);
        }
    }
}
