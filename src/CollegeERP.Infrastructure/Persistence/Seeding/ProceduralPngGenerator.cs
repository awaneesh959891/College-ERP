using System.Buffers.Binary;
using System.IO.Compression;

namespace CollegeERP.Infrastructure.Persistence.Seeding;

/// <summary>
/// Pure .NET RGBA PNG image generator (zero native or external dependencies)
/// used to produce real image/png assets for Development demo colleges and galleries.
/// </summary>
internal static class ProceduralPngGenerator
{
    private static readonly byte[] PngSignature = [137, 80, 78, 71, 13, 10, 26, 10];
    private static readonly uint[] CrcTable = BuildCrcTable();

    public static byte[] GenerateCollegeLogoPng(string primaryHex, string accentHex, int size = 256)
    {
        var (pr, pg, pb) = ParseHex(primaryHex);
        var (ar, ag, ab) = ParseHex(accentHex);

        var pixels = new byte[size * size * 4];
        var cx = size / 2.0;
        var cy = size / 2.0;
        var radius = size * 0.45;

        for (var y = 0; y < size; y++)
        {
            for (var x = 0; x < size; x++)
            {
                var idx = (y * size + x) * 4;
                var dx = x - cx;
                var dy = y - cy;
                var dist = Math.Sqrt(dx * dx + dy * dy);

                // Rounded square badge
                var rx = Math.Abs(dx) - size * 0.34;
                var ry = Math.Abs(dy) - size * 0.34;
                var cornerDist = Math.Sqrt(Math.Max(rx, 0) * Math.Max(rx, 0) + Math.Max(ry, 0) * Math.Max(ry, 0))
                                 + Math.Min(Math.Max(rx, ry), 0) - size * 0.10;

                if (cornerDist > 1.5)
                {
                    pixels[idx] = 0;
                    pixels[idx + 1] = 0;
                    pixels[idx + 2] = 0;
                    pixels[idx + 3] = 0;
                    continue;
                }

                var alpha = cornerDist > 0 ? (byte)Math.Clamp((1.5 - cornerDist) / 1.5 * 255.0, 0, 255) : (byte)255;

                // Diagonal gradient between primary and accent
                var t = Math.Clamp((x + y) / (2.0 * size), 0, 1);
                var r = (byte)Math.Clamp(pr * (1 - t) + ar * t, 0, 255);
                var g = (byte)Math.Clamp(pg * (1 - t) + ag * t, 0, 255);
                var b = (byte)Math.Clamp(pb * (1 - t) + ab * t, 0, 255);

                // Inner ring + academic architectural crest motif
                var ringDist = Math.Abs(dist - radius * 0.68);
                var nx = dx / size;
                var ny = dy / size;

                var isPillar =
                    (Math.Abs(nx + 0.11) < 0.028 || Math.Abs(nx) < 0.028 || Math.Abs(nx - 0.11) < 0.028)
                    && ny > -0.06 && ny < 0.16;
                var isPediment = ny >= -0.18 && ny <= -0.08 && Math.Abs(nx) <= (ny + 0.20) * 1.9;
                var isBase = ny >= 0.16 && ny <= 0.21 && Math.Abs(nx) <= 0.20;

                if (ringDist < size * 0.016 || isPillar || isPediment || isBase)
                {
                    r = 248;
                    g = 250;
                    b = 252;
                }

                pixels[idx] = r;
                pixels[idx + 1] = g;
                pixels[idx + 2] = b;
                pixels[idx + 3] = alpha;
            }
        }

        return EncodeRgbaPng(size, size, pixels);
    }

    public static byte[] GenerateCampusPhotoPng(
        string skyTopHex,
        string skyBottomHex,
        string buildingHex,
        string accentHex,
        int width = 640,
        int height = 360)
    {
        var (stR, stG, stB) = ParseHex(skyTopHex);
        var (sbR, sbG, sbB) = ParseHex(skyBottomHex);
        var (blR, blG, blB) = ParseHex(buildingHex);
        var (acR, acG, acB) = ParseHex(accentHex);

        var pixels = new byte[width * height * 4];
        var sunCx = width * 0.78;
        var sunCy = height * 0.24;
        var horizonY = (int)(height * 0.74);

        for (var y = 0; y < height; y++)
        {
            var skyT = Math.Clamp((double)y / horizonY, 0, 1);
            var baseSkyR = stR * (1 - skyT) + sbR * skyT;
            var baseSkyG = stG * (1 - skyT) + sbG * skyT;
            var baseSkyB = stB * (1 - skyT) + sbB * skyT;

            for (var x = 0; x < width; x++)
            {
                var idx = (y * width + x) * 4;
                double r, g, b;

                if (y >= horizonY)
                {
                    // Courtyard / reflecting plaza
                    var groundT = (double)(y - horizonY) / (height - horizonY);
                    r = 15 * (1 - groundT) + 9 * groundT;
                    g = 23 * (1 - groundT) + 14 * groundT;
                    b = 42 * (1 - groundT) + 28 * groundT;

                    // Subtle accent reflection band
                    if (Math.Abs(x - width * 0.5) < width * 0.22 && y > horizonY + 12 && y < horizonY + 26)
                    {
                        r = r * 0.65 + acR * 0.35;
                        g = g * 0.65 + acG * 0.35;
                        b = b * 0.65 + acB * 0.35;
                    }
                }
                else
                {
                    r = baseSkyR;
                    g = baseSkyG;
                    b = baseSkyB;

                    // Sun/glow halo
                    var sdx = x - sunCx;
                    var sdy = y - sunCy;
                    var sDist = Math.Sqrt(sdx * sdx + sdy * sdy);
                    if (sDist < 95)
                    {
                        var glow = Math.Pow(1 - sDist / 95.0, 2) * 0.55;
                        r += (255 - r) * glow;
                        g += (245 - g) * glow;
                        b += (220 - b) * glow;
                    }

                    // Left academic hall
                    if (x >= width * 0.12 && x <= width * 0.36 && y >= height * 0.42)
                    {
                        r = blR * 0.85;
                        g = blG * 0.85;
                        b = blB * 0.85;
                        if (((x - (int)(width * 0.14)) % 28) < 14 && ((y - (int)(height * 0.46)) % 24) < 12 && x < width * 0.34)
                        {
                            r = acR * 0.7 + 75;
                            g = acG * 0.7 + 75;
                            b = acB * 0.7 + 75;
                        }
                    }

                    // Central Innovation Tower
                    if (x >= width * 0.39 && x <= width * 0.68 && y >= height * 0.28)
                    {
                        r = blR;
                        g = blG;
                        b = blB;
                        // Top architectural accent trim
                        if (y < height * 0.305)
                        {
                            r = acR;
                            g = acG;
                            b = acB;
                        }
                        else if (((x - (int)(width * 0.42)) % 30) < 18 && ((y - (int)(height * 0.33)) % 24) < 13 && x < width * 0.66)
                        {
                            r = Math.Min(255, acR * 0.65 + 95);
                            g = Math.Min(255, acG * 0.65 + 105);
                            b = Math.Min(255, acB * 0.65 + 120);
                        }
                    }

                    // Right research pavilion
                    if (x >= width * 0.71 && x <= width * 0.88 && y >= height * 0.48)
                    {
                        r = blR * 0.78;
                        g = blG * 0.78;
                        b = blB * 0.78;
                        if (((x - (int)(width * 0.73)) % 26) < 13 && ((y - (int)(height * 0.52)) % 22) < 11 && x < width * 0.86)
                        {
                            r = acR * 0.6 + 70;
                            g = acG * 0.6 + 70;
                            b = acB * 0.6 + 70;
                        }
                    }
                }

                pixels[idx] = (byte)Math.Clamp(r, 0, 255);
                pixels[idx + 1] = (byte)Math.Clamp(g, 0, 255);
                pixels[idx + 2] = (byte)Math.Clamp(b, 0, 255);
                pixels[idx + 3] = 255;
            }
        }

        return EncodeRgbaPng(width, height, pixels);
    }

    private static byte[] EncodeRgbaPng(int width, int height, byte[] rgbaPixels)
    {
        using var output = new MemoryStream();
        output.Write(PngSignature);

        var ihdr = new byte[13];
        BinaryPrimitives.WriteInt32BigEndian(ihdr.AsSpan(0, 4), width);
        BinaryPrimitives.WriteInt32BigEndian(ihdr.AsSpan(4, 4), height);
        ihdr[8] = 8; // Bit depth
        ihdr[9] = 6; // Color type: RGBA
        ihdr[10] = 0; // Compression
        ihdr[11] = 0; // Filter
        ihdr[12] = 0; // Interlace
        WriteChunk(output, "IHDR"u8, ihdr);

        // Scanlines: 1 filter byte (0) + width * 4 bytes per row
        var stride = width * 4;
        var raw = new byte[height * (stride + 1)];
        for (var y = 0; y < height; y++)
        {
            var rawOffset = y * (stride + 1);
            raw[rawOffset] = 0;
            Buffer.BlockCopy(rgbaPixels, y * stride, raw, rawOffset + 1, stride);
        }

        byte[] compressed;
        using (var zlibBuffer = new MemoryStream())
        {
            using (var zlib = new ZLibStream(zlibBuffer, CompressionLevel.Optimal, leaveOpen: true))
            {
                zlib.Write(raw, 0, raw.Length);
            }

            compressed = zlibBuffer.ToArray();
        }

        WriteChunk(output, "IDAT"u8, compressed);
        WriteChunk(output, "IEND"u8, []);
        return output.ToArray();
    }

    private static void WriteChunk(Stream output, ReadOnlySpan<byte> type, ReadOnlySpan<byte> data)
    {
        Span<byte> lengthBytes = stackalloc byte[4];
        BinaryPrimitives.WriteInt32BigEndian(lengthBytes, data.Length);
        output.Write(lengthBytes);
        output.Write(type);
        output.Write(data);

        var crc = ComputeCrc(type, data);
        Span<byte> crcBytes = stackalloc byte[4];
        BinaryPrimitives.WriteUInt32BigEndian(crcBytes, crc);
        output.Write(crcBytes);
    }

    private static uint ComputeCrc(ReadOnlySpan<byte> type, ReadOnlySpan<byte> data)
    {
        var crc = 0xFFFFFFFFu;
        foreach (var b in type)
        {
            crc = CrcTable[(crc ^ b) & 0xFF] ^ (crc >> 8);
        }

        foreach (var b in data)
        {
            crc = CrcTable[(crc ^ b) & 0xFF] ^ (crc >> 8);
        }

        return crc ^ 0xFFFFFFFFu;
    }

    private static uint[] BuildCrcTable()
    {
        var table = new uint[256];
        for (uint i = 0; i < 256; i++)
        {
            var c = i;
            for (var k = 0; k < 8; k++)
            {
                c = (c & 1) != 0 ? 0xEDB88320u ^ (c >> 1) : c >> 1;
            }

            table[i] = c;
        }

        return table;
    }

    private static (byte R, byte G, byte B) ParseHex(string hex)
    {
        var clean = hex.Trim().TrimStart('#');
        if (clean.Length != 6)
        {
            return (79, 70, 229);
        }

        return (
            Convert.ToByte(clean[..2], 16),
            Convert.ToByte(clean.Substring(2, 2), 16),
            Convert.ToByte(clean.Substring(4, 2), 16));
    }
}
