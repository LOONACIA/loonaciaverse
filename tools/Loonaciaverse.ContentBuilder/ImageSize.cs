using System.Buffers.Binary;

namespace Loonaciaverse.ContentBuilder;

public static class ImageSize
{
    public static bool TryRead(string path, out int width, out int height)
    {
        width = height = 0;
        try
        {
            using var stream = File.OpenRead(path);
            var (headerWidth, headerHeight) = ReadDimensions(stream);
            if (headerWidth == 0 || headerHeight == 0 || headerWidth > int.MaxValue || headerHeight > int.MaxValue)
            {
                return false;
            }

            width = (int)headerWidth;
            height = (int)headerHeight;
            return true;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or ArgumentException)
        {
            return false;
        }
    }

    private static (uint Width, uint Height) ReadDimensions(FileStream stream)
    {
        Span<byte> header = stackalloc byte[30];
        stream.ReadExactly(header[..2]);

        if (header[0] == 0xFF && header[1] == 0xD8)
        {
            return ReadJpeg(stream);
        }

        if (header[0] == 0x89 && header[1] == 'P')
        {
            stream.ReadExactly(header[2..24]);
            if (header[2..8].SequenceEqual("NG\r\n\x1A\n"u8) && header[12..16].SequenceEqual("IHDR"u8) &&
                BinaryPrimitives.ReadUInt32BigEndian(header[8..]) == 13)
            {
                return (BinaryPrimitives.ReadUInt32BigEndian(header[16..]), BinaryPrimitives.ReadUInt32BigEndian(header[20..]));
            }
        }
        else if (header[..2].SequenceEqual("GI"u8))
        {
            stream.ReadExactly(header[2..10]);
            if (header[..6].SequenceEqual("GIF87a"u8) || header[..6].SequenceEqual("GIF89a"u8))
            {
                return (BinaryPrimitives.ReadUInt16LittleEndian(header[6..]), BinaryPrimitives.ReadUInt16LittleEndian(header[8..]));
            }
        }
        else if (header[..2].SequenceEqual("RI"u8))
        {
            stream.ReadExactly(header[2..20]);
            if (header[..4].SequenceEqual("RIFF"u8) && header[8..12].SequenceEqual("WEBP"u8))
            {
                return ReadWebP(stream, header);
            }
        }

        return default;
    }

    private static (uint Width, uint Height) ReadJpeg(FileStream stream)
    {
        Span<byte> segment = stackalloc byte[5];
        while (stream.ReadByte() == 0xFF)
        {
            int marker;
            do
            {
                marker = stream.ReadByte();
            } while (marker == 0xFF);

            if (marker is -1 or 0 or 0xD9 or 0xDA)
            {
                break;
            }

            if (marker is 0x01 or (>= 0xD0 and <= 0xD7))
            {
                continue;
            }

            stream.ReadExactly(segment[..2]);
            var length = BinaryPrimitives.ReadUInt16BigEndian(segment);
            if (length < 2 || length - 2 > stream.Length - stream.Position)
            {
                break;
            }

            if (marker is >= 0xC0 and <= 0xCF and not (0xC4 or 0xC8 or 0xCC))
            {
                if (length < 7)
                {
                    break;
                }

                stream.ReadExactly(segment);
                return (BinaryPrimitives.ReadUInt16BigEndian(segment[3..]), BinaryPrimitives.ReadUInt16BigEndian(segment[1..]));
            }

            stream.Seek(length - 2, SeekOrigin.Current);
        }

        return default;
    }

    private static (uint Width, uint Height) ReadWebP(FileStream stream, Span<byte> header)
    {
        var chunk = header[12..16];
        var chunkSize = BinaryPrimitives.ReadUInt32LittleEndian(header[16..]);
        if (chunk.SequenceEqual("VP8 "u8) && chunkSize >= 10)
        {
            stream.ReadExactly(header[20..30]);
            if (header[23] == 0x9D && header[24] == 0x01 && header[25] == 0x2A)
            {
                return ((uint)(BinaryPrimitives.ReadUInt16LittleEndian(header[26..]) & 0x3FFF),
                    (uint)(BinaryPrimitives.ReadUInt16LittleEndian(header[28..]) & 0x3FFF));
            }
        }
        else if (chunk.SequenceEqual("VP8L"u8) && chunkSize >= 5)
        {
            stream.ReadExactly(header[20..25]);
            if (header[20] == 0x2F)
            {
                var bits = BinaryPrimitives.ReadUInt32LittleEndian(header[21..]);
                return ((bits & 0x3FFF) + 1, ((bits >> 14) & 0x3FFF) + 1);
            }
        }
        else if (chunk.SequenceEqual("VP8X"u8) && chunkSize >= 10)
        {
            stream.ReadExactly(header[20..30]);
            return (ReadUInt24LittleEndian(header[24..]) + 1, ReadUInt24LittleEndian(header[27..]) + 1);
        }

        return default;
    }

    private static uint ReadUInt24LittleEndian(ReadOnlySpan<byte> bytes)
    {
        return bytes[0] | ((uint)bytes[1] << 8) | ((uint)bytes[2] << 16);
    }
}
