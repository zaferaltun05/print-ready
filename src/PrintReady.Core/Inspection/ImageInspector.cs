using System.Buffers.Binary;
using System.Text;
using PrintReady.Core.Models;

namespace PrintReady.Core.Inspection;

public static class ImageInspector
{
    public static ImageMetadata InspectFile(string filePath)
    {
        if (!File.Exists(filePath))
            throw new FileNotFoundException("Image file not found.", filePath);

        var fi = new FileInfo(filePath);
        byte[] data = File.ReadAllBytes(filePath);
        return InspectBytes(data, fi.Name, filePath);
    }

    public static ImageMetadata InspectBytes(byte[] data, string fileName, string filePath = "")
    {
        if (data.Length < 12)
            throw new InvalidDataException("File is too small to be a valid image.");

        // PNG: 89 50 4E 47 0D 0A 1A 0A
        if (data[0] == 0x89 && data[1] == 0x50 && data[2] == 0x4E && data[3] == 0x47)
            return ParsePng(data, fileName, filePath);

        // JPEG: FF D8
        if (data[0] == 0xFF && data[1] == 0xD8)
            return ParseJpeg(data, fileName, filePath);

        // BMP: 42 4D ("BM")
        if (data[0] == 0x42 && data[1] == 0x4D)
            return ParseBmp(data, fileName, filePath);

        // TIFF: II*\0 or MM\0*
        if ((data[0] == 0x49 && data[1] == 0x49 && data[2] == 0x2A && data[3] == 0x00) ||
            (data[0] == 0x4D && data[1] == 0x4D && data[2] == 0x00 && data[3] == 0x2A))
            return ParseTiff(data, fileName, filePath);

        // WebP: RIFF....WEBP
        if (data[0] == 'R' && data[1] == 'I' && data[2] == 'F' && data[3] == 'F' &&
            data[8] == 'W' && data[9] == 'E' && data[10] == 'B' && data[11] == 'P')
            return ParseWebP(data, fileName, filePath);

        // GIF: GIF87a or GIF89a
        if (data[0] == 'G' && data[1] == 'I' && data[2] == 'F')
            return ParseGif(data, fileName, filePath);

        throw new NotSupportedException("Unsupported image format. Supported: PNG, JPEG, TIFF, BMP, WebP, GIF.");
    }

    private static ImageMetadata ParsePng(byte[] data, string fileName, string filePath)
    {
        if (data.Length < 33) throw new InvalidDataException("Truncated PNG header.");
        int width = BinaryPrimitives.ReadInt32BigEndian(data.AsSpan(16, 4));
        int height = BinaryPrimitives.ReadInt32BigEndian(data.AsSpan(20, 4));
        int bitDepth = data[24];
        byte colorType = data[25];

        string colorSpace = colorType switch
        {
            0 => "Grayscale",
            2 => "RGB",
            3 => "Indexed",
            4 => "Grayscale+Alpha",
            6 => "RGBA",
            _ => "Unknown"
        };
        bool hasAlpha = colorType is 4 or 6;
        double? dpiX = null, dpiY = null;
        bool hasIcc = false;
        string? iccName = null;

        int pos = 8;
        while (pos + 12 <= data.Length)
        {
            uint len = BinaryPrimitives.ReadUInt32BigEndian(data.AsSpan(pos, 4));
            string type = Encoding.ASCII.GetString(data, pos + 4, 4);
            int chunkDataStart = pos + 8;
            if (chunkDataStart + len > data.Length) break;

            if (type == "pHYs" && len >= 9)
            {
                uint ppuX = BinaryPrimitives.ReadUInt32BigEndian(data.AsSpan(chunkDataStart, 4));
                uint ppuY = BinaryPrimitives.ReadUInt32BigEndian(data.AsSpan(chunkDataStart + 4, 4));
                byte unit = data[chunkDataStart + 8];
                if (unit == 1 && ppuX > 0 && ppuY > 0) // pixels per meter
                {
                    dpiX = Math.Round(ppuX * 0.0254, 1);
                    dpiY = Math.Round(ppuY * 0.0254, 1);
                }
            }
            else if (type == "iCCP" && len > 2)
            {
                hasIcc = true;
                int zeroIdx = Array.IndexOf(data, (byte)0, chunkDataStart, (int)Math.Min(len, 80));
                if (zeroIdx > chunkDataStart)
                    iccName = Encoding.Latin1.GetString(data, chunkDataStart, zeroIdx - chunkDataStart);
            }
            else if (type == "tRNS")
            {
                hasAlpha = true;
            }
            else if (type == "IEND")
            {
                break;
            }

            pos += 12 + (int)len;
        }

        return new ImageMetadata
        {
            FileName = fileName,
            FilePath = filePath,
            FileSizeBytes = data.Length,
            Format = "PNG",
            WidthPx = width,
            HeightPx = height,
            BitDepth = bitDepth,
            ColorSpace = colorSpace,
            HasAlpha = hasAlpha,
            HasIccProfile = hasIcc,
            IccProfileName = iccName,
            EmbeddedDpiX = dpiX,
            EmbeddedDpiY = dpiY
        };
    }

    private static ImageMetadata ParseJpeg(byte[] data, string fileName, string filePath)
    {
        int width = 0, height = 0, bitDepth = 8, components = 3;
        double? dpiX = null, dpiY = null;
        bool hasIcc = false;
        string? iccName = null;

        int pos = 2;
        while (pos + 4 < data.Length)
        {
            if (data[pos] != 0xFF) { pos++; continue; }
            while (pos < data.Length && data[pos] == 0xFF) pos++;
            if (pos >= data.Length) break;

            byte marker = data[pos++];
            if (marker is 0xD9 or 0xDA) break; // EOI or SOS
            if (marker is 0xD0 or 0xD1 or 0xD2 or 0xD3 or 0xD4 or 0xD5 or 0xD6 or 0xD7 or 0x01) continue;

            if (pos + 2 > data.Length) break;
            int segLen = BinaryPrimitives.ReadUInt16BigEndian(data.AsSpan(pos, 2));
            if (segLen < 2 || pos + segLen > data.Length) break;

            int segData = pos + 2;
            // APP0 JFIF
            if (marker == 0xE0 && segLen >= 16 && Encoding.ASCII.GetString(data, segData, 4) == "JFIF")
            {
                byte units = data[segData + 7];
                ushort xDen = BinaryPrimitives.ReadUInt16BigEndian(data.AsSpan(segData + 8, 2));
                ushort yDen = BinaryPrimitives.ReadUInt16BigEndian(data.AsSpan(segData + 10, 2));
                if (units == 1 && xDen > 0 && yDen > 0) { dpiX = xDen; dpiY = yDen; }
                else if (units == 2 && xDen > 0 && yDen > 0) { dpiX = Math.Round(xDen * 2.54, 1); dpiY = Math.Round(yDen * 2.54, 1); }
            }
            // APP2 ICC_PROFILE
            else if (marker == 0xE2 && segLen > 14 && Encoding.ASCII.GetString(data, segData, 11) == "ICC_PROFILE")
            {
                hasIcc = true;
                iccName ??= "Embedded ICC";
            }
            // SOF0 / SOF1 / SOF2 / SOF3
            else if (marker is 0xC0 or 0xC1 or 0xC2 or 0xC3 && segLen >= 8)
            {
                bitDepth = data[segData];
                height = BinaryPrimitives.ReadUInt16BigEndian(data.AsSpan(segData + 1, 2));
                width = BinaryPrimitives.ReadUInt16BigEndian(data.AsSpan(segData + 3, 2));
                components = data[segData + 5];
            }

            pos += segLen;
        }

        if (width <= 0 || height <= 0)
            throw new InvalidDataException("Could not locate JPEG frame dimensions.");

        string colorSpace = components switch
        {
            1 => "Grayscale",
            3 => "RGB",
            4 => "CMYK",
            _ => $"{components}-Channel"
        };

        return new ImageMetadata
        {
            FileName = fileName,
            FilePath = filePath,
            FileSizeBytes = data.Length,
            Format = "JPEG",
            WidthPx = width,
            HeightPx = height,
            BitDepth = bitDepth,
            ColorSpace = colorSpace,
            HasAlpha = false,
            HasIccProfile = hasIcc,
            IccProfileName = iccName,
            EmbeddedDpiX = dpiX,
            EmbeddedDpiY = dpiY
        };
    }

    private static ImageMetadata ParseBmp(byte[] data, string fileName, string filePath)
    {
        if (data.Length < 54) throw new InvalidDataException("Truncated BMP header.");
        int width = Math.Abs(BinaryPrimitives.ReadInt32LittleEndian(data.AsSpan(18, 4)));
        int height = Math.Abs(BinaryPrimitives.ReadInt32LittleEndian(data.AsSpan(22, 4)));
        int bpp = BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(28, 2));
        int xPpm = BinaryPrimitives.ReadInt32LittleEndian(data.AsSpan(38, 4));
        int yPpm = BinaryPrimitives.ReadInt32LittleEndian(data.AsSpan(42, 4));

        return new ImageMetadata
        {
            FileName = fileName,
            FilePath = filePath,
            FileSizeBytes = data.Length,
            Format = "BMP",
            WidthPx = width,
            HeightPx = height,
            BitDepth = bpp >= 24 ? 8 : bpp,
            ColorSpace = bpp == 32 ? "RGBA" : (bpp <= 8 ? "Indexed" : "RGB"),
            HasAlpha = bpp == 32,
            HasIccProfile = false,
            EmbeddedDpiX = xPpm > 0 ? Math.Round(xPpm * 0.0254, 1) : null,
            EmbeddedDpiY = yPpm > 0 ? Math.Round(yPpm * 0.0254, 1) : null
        };
    }

    private static ImageMetadata ParseTiff(byte[] data, string fileName, string filePath)
    {
        bool le = data[0] == 0x49;
        ushort ReadU16(int o) => le ? BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(o, 2)) : BinaryPrimitives.ReadUInt16BigEndian(data.AsSpan(o, 2));
        uint ReadU32(int o) => le ? BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(o, 4)) : BinaryPrimitives.ReadUInt32BigEndian(data.AsSpan(o, 4));

        int ifdOffset = (int)ReadU32(4);
        if (ifdOffset + 2 > data.Length) throw new InvalidDataException("Invalid TIFF IFD.");

        int count = ReadU16(ifdOffset);
        int width = 0, height = 0, bits = 8, photo = 2, samples = 3;
        double? resX = null, resY = null;
        int resUnit = 2; // inch
        bool hasIcc = false;

        for (int i = 0; i < count; i++)
        {
            int entry = ifdOffset + 2 + i * 12;
            if (entry + 12 > data.Length) break;
            ushort tag = ReadU16(entry);
            ushort type = ReadU16(entry + 2);
            uint valOff = ReadU32(entry + 8);
            int shortVal = type == 3 ? ReadU16(entry + 8) : (int)valOff;

            switch (tag)
            {
                case 256: width = shortVal; break;
                case 257: height = shortVal; break;
                case 258: bits = shortVal; break;
                case 262: photo = shortVal; break;
                case 277: samples = shortVal; break;
                case 296: resUnit = shortVal; break;
                case 282 when valOff + 8 <= data.Length:
                    uint numX = ReadU32((int)valOff);
                    uint denX = ReadU32((int)valOff + 4);
                    if (denX > 0) resX = (double)numX / denX;
                    break;
                case 283 when valOff + 8 <= data.Length:
                    uint numY = ReadU32((int)valOff);
                    uint denY = ReadU32((int)valOff + 4);
                    if (denY > 0) resY = (double)numY / denY;
                    break;
                case 34675: hasIcc = true; break;
            }
        }

        if (resUnit == 3) // cm -> inch
        {
            if (resX.HasValue) resX = Math.Round(resX.Value * 2.54, 1);
            if (resY.HasValue) resY = Math.Round(resY.Value * 2.54, 1);
        }

        string colorSpace = photo switch
        {
            0 or 1 => "Grayscale",
            2 => samples >= 4 ? "RGBA" : "RGB",
            5 => "CMYK",
            _ => "RGB"
        };

        return new ImageMetadata
        {
            FileName = fileName,
            FilePath = filePath,
            FileSizeBytes = data.Length,
            Format = "TIFF",
            WidthPx = width,
            HeightPx = height,
            BitDepth = bits > 16 ? 8 : bits,
            ColorSpace = colorSpace,
            HasAlpha = photo == 2 && samples >= 4,
            HasIccProfile = hasIcc,
            EmbeddedDpiX = resX.HasValue ? Math.Round(resX.Value, 1) : null,
            EmbeddedDpiY = resY.HasValue ? Math.Round(resY.Value, 1) : null
        };
    }

    private static ImageMetadata ParseWebP(byte[] data, string fileName, string filePath)
    {
        if (data.Length < 30) throw new InvalidDataException("Truncated WebP.");
        string chunk = Encoding.ASCII.GetString(data, 12, 4);
        int width = 0, height = 0;
        bool hasAlpha = false;

        if (chunk == "VP8X" && data.Length >= 30)
        {
            hasAlpha = (data[20] & 0x10) != 0;
            width = 1 + (data[24] | (data[25] << 8) | (data[26] << 16));
            height = 1 + (data[27] | (data[28] << 8) | (data[29] << 16));
        }
        else if (chunk == "VP8 " && data.Length >= 30)
        {
            width = BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(26, 2)) & 0x3FFF;
            height = BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(28, 2)) & 0x3FFF;
        }
        else if (chunk == "VP8L" && data.Length >= 25)
        {
            uint b = BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(21, 4));
            width = (int)(b & 0x3FFF) + 1;
            height = (int)((b >> 14) & 0x3FFF) + 1;
            hasAlpha = ((b >> 28) & 1) != 0;
        }

        return new ImageMetadata
        {
            FileName = fileName,
            FilePath = filePath,
            FileSizeBytes = data.Length,
            Format = "WebP",
            WidthPx = width,
            HeightPx = height,
            BitDepth = 8,
            ColorSpace = hasAlpha ? "RGBA" : "RGB",
            HasAlpha = hasAlpha,
            HasIccProfile = false
        };
    }

    private static ImageMetadata ParseGif(byte[] data, string fileName, string filePath)
    {
        int width = BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(6, 2));
        int height = BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(8, 2));
        return new ImageMetadata
        {
            FileName = fileName,
            FilePath = filePath,
            FileSizeBytes = data.Length,
            Format = "GIF",
            WidthPx = width,
            HeightPx = height,
            BitDepth = 8,
            ColorSpace = "Indexed",
            HasAlpha = true,
            HasIccProfile = false
        };
    }
}
