using System.Buffers.Binary;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Way2Pay.Payments.Infrastructure.Persistence.Configurations;

internal static class IdempotencyKeyConfiguration
{
    internal static void Configure(PropertyBuilder<string> property) =>
        property.HasColumnName("IdempotencyKey").HasColumnType("varbinary(512)")
            .HasConversion(key => EncodeKey(key), bytes => DecodeKey(bytes));

    // Preserve every UTF-16 code unit and distinguish keys ending in zero bytes.
    private static byte[] EncodeKey(string key)
    {
        var bytes = new byte[2 + key.Length * 2];
        BinaryPrimitives.WriteUInt16LittleEndian(bytes, checked((ushort)key.Length));
        for (var index = 0; index < key.Length; index++)
            BinaryPrimitives.WriteUInt16LittleEndian(bytes.AsSpan(2 + index * 2), key[index]);
        return bytes;
    }

    private static string DecodeKey(byte[] bytes) =>
        string.Create(BinaryPrimitives.ReadUInt16LittleEndian(bytes), bytes, static (chars, source) =>
        {
            for (var index = 0; index < chars.Length; index++)
                chars[index] = (char)BinaryPrimitives.ReadUInt16LittleEndian(source.AsSpan(2 + index * 2));
        });
}
