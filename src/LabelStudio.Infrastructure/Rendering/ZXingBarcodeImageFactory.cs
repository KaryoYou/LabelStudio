using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using LabelStudio.Application.Abstractions;
using ZXing;
using ZXing.Common;
using ZXing.Rendering;

namespace LabelStudio.Infrastructure.Rendering
{
    public sealed class ZXingBarcodeImageFactory : IBarcodeImageFactory
    {
        public byte[] CreateQrCodePng(string data, int width, int height, int margin)
        {
            if (string.IsNullOrWhiteSpace(data)) return null;
            return CreatePng(BarcodeFormat.QR_CODE, data, width, height, margin, true);
        }

        public byte[] CreateBarcodePng(string data, string formatName, int width, int height, bool showText, int margin)
        {
            if (string.IsNullOrWhiteSpace(data)) return null;

            BarcodeFormat format;
            if (!Enum.TryParse(formatName, true, out format)) format = BarcodeFormat.CODE_128;
            return CreatePng(format, data, width, height, margin, !showText);
        }

        private static byte[] CreatePng(BarcodeFormat format, string data, int width, int height, int margin, bool pureBarcode)
        {
            try
            {
                var writer = new BarcodeWriter
                {
                    Format = format,
                    Options = new EncodingOptions
                    {
                        Width = Math.Max(16, width),
                        Height = Math.Max(16, height),
                        Margin = Math.Max(0, margin),
                        PureBarcode = pureBarcode
                    },
                    Renderer = new BitmapRenderer
                    {
                        Background = Color.White,
                        Foreground = Color.Black
                    }
                };

                using (Bitmap bitmap = writer.Write(data))
                using (var stream = new MemoryStream())
                {
                    bitmap.Save(stream, ImageFormat.Png);
                    return stream.ToArray();
                }
            }
            catch
            {
                return null;
            }
        }
    }
}
