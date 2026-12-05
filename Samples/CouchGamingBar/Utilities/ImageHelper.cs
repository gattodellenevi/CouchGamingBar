using System;
using System.IO;
using System.Runtime.InteropServices.WindowsRuntime;
using System.Threading.Tasks;
using Windows.Storage.Streams;
using Windows.UI.Xaml.Media.Imaging;

namespace CouchGamingBar.Utilities
{
    public static class ImageHelper
    {
        /// <summary>
        /// Decodes a base64 encoded image string (PNG or JPEG) into a XAML BitmapImage.
        /// </summary>
        public static async Task<BitmapImage> LoadFromBase64Async(string base64String)
        {
            if (string.IsNullOrWhiteSpace(base64String))
                return null;

            try
            {
                byte[] bytes = Convert.FromBase64String(base64String);
                using (var stream = new InMemoryRandomAccessStream())
                {
                    using (var writer = new DataWriter(stream.GetOutputStreamAt(0)))
                    {
                        writer.WriteBytes(bytes);
                        await writer.StoreAsync();
                    }
                    stream.Seek(0);
                    var bitmap = new BitmapImage();
                    await bitmap.SetSourceAsync(stream);
                    return bitmap;
                }
            }
            catch
            {
                return null;
            }
        }
    }
}
