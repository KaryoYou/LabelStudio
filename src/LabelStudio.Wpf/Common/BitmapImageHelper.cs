using System.IO;
using System.Windows.Media.Imaging;

namespace LabelStudio.Presentation.Common
{
    public static class BitmapImageHelper
    {
        public static BitmapSource FromPng(byte[] png)
        {
            if (png == null || png.Length == 0) return null;
            using (var stream = new MemoryStream(png))
            {
                var image = new BitmapImage();
                image.BeginInit();
                image.CacheOption = BitmapCacheOption.OnLoad;
                image.StreamSource = stream;
                image.EndInit();
                image.Freeze();
                return image;
            }
        }
    }
}
