using System.Buffers.Binary;
using System.IO.Compression;
using System.Runtime.InteropServices;

static class PngCapture
{
    const uint PwClientOnly = 0x00000001;
    const uint PwRenderFullContent = 0x00000002;
    const uint DibRgbColors = 0;
    const uint BiRgb = 0;

    static readonly byte[] PngSignature = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];
    static readonly uint[] CrcTable = BuildCrcTable();

    public static void CaptureClientPng(nint hwnd, string outputPath)
    {
        if (!Native.GetClientRect(hwnd, out var client))
            throw Native.Failure("GetClientRect failed");

        int width = client.Right - client.Left;
        int height = client.Bottom - client.Top;
        if (width <= 0 || height <= 0)
            throw new InvalidOperationException($"Invalid client dimensions {width}x{height} for PNG capture.");

        nint screenDc = 0;
        nint memDc = 0;
        nint bmp = 0;
        nint oldObj = 0;
        byte[] bgra;

        try
        {
            screenDc = Native.GetDC(0);
            if (screenDc == 0) throw new InvalidOperationException("GetDC(0) failed.");

            memDc = Native.CreateCompatibleDC(screenDc);
            if (memDc == 0) throw Native.Failure("CreateCompatibleDC failed");

            bmp = Native.CreateCompatibleBitmap(screenDc, width, height);
            if (bmp == 0) throw Native.Failure("CreateCompatibleBitmap failed");

            oldObj = Native.SelectObject(memDc, bmp);
            if (oldObj == 0) throw new InvalidOperationException("SelectObject failed.");

            if (!Native.PrintWindow(hwnd, memDc, PwClientOnly | PwRenderFullContent))
                throw Native.Failure("PrintWindow failed");

            Native.SelectObject(memDc, oldObj);
            oldObj = 0;

            var bmi = new Native.BitmapInfo
            {
                bmiHeader = new Native.BitmapInfoHeader
                {
                    biSize = (uint)Marshal.SizeOf<Native.BitmapInfoHeader>(),
                    biWidth = width,
                    biHeight = -height, // top-down DIB
                    biPlanes = 1,
                    biBitCount = 32,
                    biCompression = BiRgb
                }
            };

            bgra = new byte[checked(width * height * 4)];
            int scanLines = Native.GetDIBits(screenDc, bmp, 0, (uint)height, bgra, ref bmi, DibRgbColors);
            if (scanLines != height)
                throw Native.Failure($"GetDIBits returned {scanLines} scanlines (expected {height})");
        }
        finally
        {
            if (oldObj != 0 && memDc != 0) Native.SelectObject(memDc, oldObj);
            if (bmp != 0) Native.DeleteObject(bmp);
            if (memDc != 0) Native.DeleteDC(memDc);
            if (screenDc != 0) Native.ReleaseDC(0, screenDc);
        }

        int stride = width * 4;
        byte[] rawScanlines = new byte[checked(height * (1 + stride))];
        for (int y = 0; y < height; y++)
        {
            int srcRow = y * stride;
            int dstRow = y * (1 + stride);
            rawScanlines[dstRow] = 0; // filter type None
            for (int x = 0; x < width; x++)
            {
                int s = srcRow + x * 4;
                int d = dstRow + 1 + x * 4;
                rawScanlines[d] = bgra[s + 2];     // R
                rawScanlines[d + 1] = bgra[s + 1]; // G
                rawScanlines[d + 2] = bgra[s];     // B
                rawScanlines[d + 3] = 255;         // force opaque alpha
            }
        }

        byte[] compressed;
        using (var ms = new MemoryStream())
        {
            using (var zlib = new ZLibStream(ms, CompressionLevel.Fastest, leaveOpen: true))
                zlib.Write(rawScanlines, 0, rawScanlines.Length);
            compressed = ms.ToArray();
        }

        string dir = Path.GetDirectoryName(Path.GetFullPath(outputPath))!;
        Directory.CreateDirectory(dir);
        string tmp = $"{outputPath}.{Guid.NewGuid():N}.tmp";
        using (var fs = new FileStream(tmp, FileMode.Create, FileAccess.Write, FileShare.None))
        {
            fs.Write(PngSignature);

            Span<byte> ihdr = stackalloc byte[13];
            BinaryPrimitives.WriteUInt32BigEndian(ihdr[0..4], (uint)width);
            BinaryPrimitives.WriteUInt32BigEndian(ihdr[4..8], (uint)height);
            ihdr[8] = 8;  // bit depth
            ihdr[9] = 6;  // RGBA
            ihdr[10] = 0; // compression
            ihdr[11] = 0; // filter
            ihdr[12] = 0; // interlace
            WriteChunk(fs, "IHDR"u8, ihdr);
            WriteChunk(fs, "IDAT"u8, compressed);
            WriteChunk(fs, "IEND"u8, ReadOnlySpan<byte>.Empty);
        }
        File.Move(tmp, outputPath, overwrite: true);
    }

    static void WriteChunk(Stream stream, ReadOnlySpan<byte> type, ReadOnlySpan<byte> data)
    {
        Span<byte> lenBuf = stackalloc byte[4];
        BinaryPrimitives.WriteUInt32BigEndian(lenBuf, (uint)data.Length);
        stream.Write(lenBuf);
        stream.Write(type);
        if (!data.IsEmpty) stream.Write(data);

        uint crc = 0xFFFFFFFFu;
        crc = UpdateCrc(crc, type);
        crc = UpdateCrc(crc, data);
        crc ^= 0xFFFFFFFFu;

        Span<byte> crcBuf = stackalloc byte[4];
        BinaryPrimitives.WriteUInt32BigEndian(crcBuf, crc);
        stream.Write(crcBuf);
    }

    static uint UpdateCrc(uint crc, ReadOnlySpan<byte> bytes)
    {
        foreach (byte b in bytes)
            crc = CrcTable[(crc ^ b) & 0xFF] ^ (crc >> 8);
        return crc;
    }

    static uint[] BuildCrcTable()
    {
        var table = new uint[256];
        for (uint n = 0; n < 256; n++)
        {
            uint c = n;
            for (int k = 0; k < 8; k++)
                c = (c & 1) != 0 ? 0xEDB88320u ^ (c >> 1) : c >> 1;
            table[n] = c;
        }
        return table;
    }
}
