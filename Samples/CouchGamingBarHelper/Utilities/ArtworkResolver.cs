using NLog;
using System;
using System.Collections.Concurrent;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Net.Http;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Microsoft.Win32;

namespace CouchGamingBarHelper.Utilities
{
    public static class ArtworkResolver
    {
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();
        private static readonly ConcurrentDictionary<string, (string ArtworkBase64, string BackdropBase64)> Cache =
            new ConcurrentDictionary<string, (string, string)>(StringComparer.OrdinalIgnoreCase);

        private static readonly HttpClient HttpClient = new HttpClient { Timeout = TimeSpan.FromSeconds(3) };
        private static string CacheDirectory;

        static ArtworkResolver()
        {
            try
            {
                var localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                CacheDirectory = Path.Combine(localAppData, "CouchGamingBarHelper", "GameArt");
                if (!Directory.Exists(CacheDirectory))
                {
                    Directory.CreateDirectory(CacheDirectory);
                }
            }
            catch (Exception ex)
            {
                Logger.Warn($"Failed to create GameArt cache directory: {ex.Message}");
            }
        }

        /// <summary>
        /// Retrieves game artwork (icon squircle + hero backdrop banner) asynchronously without blocking.
        /// Returns immediate local icon if available; calls onArtworkResolved when enhanced artwork is loaded.
        /// </summary>
        public static (string ArtworkBase64, string BackdropBase64) ResolveArtwork(
            string gameName,
            string exePath,
            Action<(string ArtworkBase64, string BackdropBase64)> onArtworkResolved)
        {
            if (string.IsNullOrWhiteSpace(gameName) && string.IsNullOrWhiteSpace(exePath))
            {
                return (string.Empty, string.Empty);
            }

            string cacheKey = !string.IsNullOrWhiteSpace(exePath) ? exePath : gameName;

            // 1. Check in-memory cache
            if (Cache.TryGetValue(cacheKey, out var cached) && !string.IsNullOrEmpty(cached.ArtworkBase64))
            {
                return cached;
            }

            // 2. Check on-disk cache
            var diskArt = TryLoadDiskCache(cacheKey);
            if (!string.IsNullOrEmpty(diskArt.ArtworkBase64))
            {
                Cache[cacheKey] = diskArt;
                return diskArt;
            }

            // 3. Fast offline fallback: Extract PE Icon from executable (~1ms)
            string peIconBase64 = ExtractPeIcon(exePath);
            var initialResult = (ArtworkBase64: peIconBase64, BackdropBase64: string.Empty);

            if (!string.IsNullOrEmpty(peIconBase64))
            {
                Cache[cacheKey] = initialResult;
            }

            // 4. Background task to resolve enhanced artwork (Local Steam cache or Steam CDN)
            Task.Run(async () =>
            {
                try
                {
                    var enhanced = await ResolveEnhancedArtworkAsync(gameName, exePath);
                    if (!string.IsNullOrEmpty(enhanced.ArtworkBase64) || !string.IsNullOrEmpty(enhanced.BackdropBase64))
                    {
                        string finalIcon = !string.IsNullOrEmpty(enhanced.ArtworkBase64) ? enhanced.ArtworkBase64 : peIconBase64;
                        var finalArt = (ArtworkBase64: finalIcon, BackdropBase64: enhanced.BackdropBase64);
                        Cache[cacheKey] = finalArt;
                        SaveDiskCache(cacheKey, finalArt);
                        onArtworkResolved?.Invoke(finalArt);
                    }
                }
                catch (Exception ex)
                {
                    Logger.Debug($"Artwork resolution background task ended with: {ex.Message}");
                }
            });

            return initialResult;
        }

        private static string ExtractPeIcon(string exePath)
        {
            if (string.IsNullOrWhiteSpace(exePath) || !File.Exists(exePath))
                return string.Empty;

            try
            {
                using (var icon = Icon.ExtractAssociatedIcon(exePath))
                {
                    if (icon == null) return string.Empty;

                    using (var bmp = icon.ToBitmap())
                    using (var ms = new MemoryStream())
                    {
                        bmp.Save(ms, ImageFormat.Png);
                        return Convert.ToBase64String(ms.ToArray());
                    }
                }
            }
            catch (Exception ex)
            {
                Logger.Debug($"Failed to extract PE icon from {exePath}: {ex.Message}");
                return string.Empty;
            }
        }

        private static async Task<(string ArtworkBase64, string BackdropBase64)> ResolveEnhancedArtworkAsync(string gameName, string exePath)
        {
            string iconBase64 = string.Empty;
            string backdropBase64 = string.Empty;

            // Strategy A: Check Local Steam Library Cache
            string steamAppId = FindLocalSteamAppId(exePath);
            if (!string.IsNullOrEmpty(steamAppId))
            {
                string steamPath = GetSteamInstallPath();
                if (!string.IsNullOrEmpty(steamPath))
                {
                    string heroFile = Path.Combine(steamPath, "appcache", "librarycache", $"{steamAppId}_library_hero.jpg");
                    if (!File.Exists(heroFile))
                    {
                        heroFile = Path.Combine(steamPath, "appcache", "librarycache", $"{steamAppId}_header.jpg");
                    }

                    if (File.Exists(heroFile))
                    {
                        backdropBase64 = LoadAndCompressImage(heroFile, 460, 215, 75L);
                    }

                    string iconFile = Path.Combine(steamPath, "appcache", "librarycache", $"{steamAppId}_icon.jpg");
                    if (File.Exists(iconFile))
                    {
                        iconBase64 = LoadAndCompressImage(iconFile, 128, 128, 85L);
                    }
                }
            }

            // Strategy B: If no backdrop found, query Steam Store Search API
            if (string.IsNullOrEmpty(backdropBase64) && !string.IsNullOrWhiteSpace(gameName))
            {
                try
                {
                    string cleanTitle = CleanGameTitle(gameName);
                    string queryUrl = $"https://store.steampowered.com/api/storesearch/?term={Uri.EscapeDataString(cleanTitle)}&l=english&cc=US";
                    string json = await HttpClient.GetStringAsync(queryUrl);

                    using (var doc = JsonDocument.Parse(json))
                    {
                        if (doc.RootElement.TryGetProperty("items", out var items) && items.GetArrayLength() > 0)
                        {
                            var firstItem = items[0];
                            if (firstItem.TryGetProperty("id", out var idElem))
                            {
                                int appId = idElem.GetInt32();
                                string bannerUrl = $"https://cdn.akamai.steamstatic.com/steam/apps/{appId}/library_hero.jpg";
                                byte[] bannerBytes = null;
                                try
                                {
                                    bannerBytes = await HttpClient.GetByteArrayAsync(bannerUrl);
                                }
                                catch
                                {
                                    // Fallback to header.jpg if hero not present
                                    bannerBytes = await HttpClient.GetByteArrayAsync($"https://cdn.akamai.steamstatic.com/steam/apps/{appId}/header.jpg");
                                }

                                if (bannerBytes != null && bannerBytes.Length > 0)
                                {
                                    backdropBase64 = CompressImageBytes(bannerBytes, 460, 215, 75L);
                                }
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    Logger.Debug($"Steam store search fallback query failed: {ex.Message}");
                }
            }

            return (iconBase64, backdropBase64);
        }

        private static string GetSteamInstallPath()
        {
            try
            {
                using (var key = Registry.CurrentUser.OpenSubKey(@"Software\Valve\Steam"))
                {
                    return key?.GetValue("SteamPath") as string;
                }
            }
            catch
            {
                return null;
            }
        }

        private static string FindLocalSteamAppId(string exePath)
        {
            if (string.IsNullOrWhiteSpace(exePath)) return null;

            try
            {
                // Standard Steam game directory: ...\steamapps\common\<GameFolder>\...
                int idx = exePath.IndexOf("steamapps\\common", StringComparison.OrdinalIgnoreCase);
                if (idx < 0) return null;

                string steamAppsDir = exePath.Substring(0, idx + "steamapps".Length);
                if (!Directory.Exists(steamAppsDir)) return null;

                string afterCommon = exePath.Substring(idx + "steamapps\\common\\".Length);
                string gameFolder = afterCommon.Split('\\')[0];

                var manifestFiles = Directory.GetFiles(steamAppsDir, "appmanifest_*.acf");
                foreach (var manifest in manifestFiles)
                {
                    string content = File.ReadAllText(manifest);
                    if (content.IndexOf($"\"installdir\"\t\t\"{gameFolder}\"", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        content.IndexOf($"\"installdir\" \"{gameFolder}\"", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        var match = Regex.Match(manifest, @"appmanifest_(\d+)\.acf");
                        if (match.Success)
                        {
                            return match.Groups[1].Value;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Logger.Debug($"FindLocalSteamAppId failed for {exePath}: {ex.Message}");
            }

            return null;
        }

        private static string LoadAndCompressImage(string filePath, int maxWidth, int maxHeight, long quality)
        {
            try
            {
                using (var orig = Image.FromFile(filePath))
                {
                    return ResizeAndEncode(orig, maxWidth, maxHeight, quality);
                }
            }
            catch
            {
                return string.Empty;
            }
        }

        private static string CompressImageBytes(byte[] bytes, int maxWidth, int maxHeight, long quality)
        {
            try
            {
                using (var ms = new MemoryStream(bytes))
                using (var orig = Image.FromStream(ms))
                {
                    return ResizeAndEncode(orig, maxWidth, maxHeight, quality);
                }
            }
            catch
            {
                return string.Empty;
            }
        }

        private static string ResizeAndEncode(Image orig, int maxWidth, int maxHeight, long quality)
        {
            int targetWidth = orig.Width;
            int targetHeight = orig.Height;

            if (targetWidth > maxWidth || targetHeight > maxHeight)
            {
                double ratioX = (double)maxWidth / orig.Width;
                double ratioY = (double)maxHeight / orig.Height;
                double ratio = Math.Min(ratioX, ratioY);
                targetWidth = (int)(orig.Width * ratio);
                targetHeight = (int)(orig.Height * ratio);
            }

            using (var resized = new Bitmap(targetWidth, targetHeight))
            {
                using (var g = Graphics.FromImage(resized))
                {
                    g.CompositingQuality = CompositingQuality.HighQuality;
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    g.SmoothingMode = SmoothingMode.HighQuality;
                    g.DrawImage(orig, 0, 0, targetWidth, targetHeight);
                }

                using (var ms = new MemoryStream())
                {
                    var encoder = GetEncoder(ImageFormat.Jpeg);
                    if (encoder != null)
                    {
                        using (var encoderParams = new EncoderParameters(1))
                        {
                            encoderParams.Param[0] = new EncoderParameter(Encoder.Quality, quality);
                            resized.Save(ms, encoder, encoderParams);
                        }
                    }
                    else
                    {
                        resized.Save(ms, ImageFormat.Jpeg);
                    }
                    return Convert.ToBase64String(ms.ToArray());
                }
            }
        }

        private static ImageCodecInfo GetEncoder(ImageFormat format)
        {
            var codecs = ImageCodecInfo.GetImageDecoders();
            foreach (var codec in codecs)
            {
                if (codec.FormatID == format.Guid)
                {
                    return codec;
                }
            }
            return null;
        }

        private static string CleanGameTitle(string rawTitle)
        {
            if (string.IsNullOrWhiteSpace(rawTitle)) return string.Empty;

            // Remove common suffix tokens like (TM), (R), version tags, etc.
            string clean = Regex.Replace(rawTitle, @"(\(TM\)|\(R\)|™|®)", string.Empty);
            clean = Regex.Replace(clean, @"\s*-\s*(DirectX|DX11|DX12|Vulkan|x64|x86).*", string.Empty, RegexOptions.IgnoreCase);
            return clean.Trim();
        }

        private static string SanitizeFilename(string input)
        {
            if (string.IsNullOrWhiteSpace(input)) return "game";
            foreach (char c in Path.GetInvalidFileNameChars())
            {
                input = input.Replace(c, '_');
            }
            return input;
        }

        private static (string ArtworkBase64, string BackdropBase64) TryLoadDiskCache(string key)
        {
            if (string.IsNullOrEmpty(CacheDirectory)) return (string.Empty, string.Empty);

            try
            {
                string safeKey = SanitizeFilename(Path.GetFileNameWithoutExtension(key));
                string artFile = Path.Combine(CacheDirectory, $"{safeKey}_art.b64");
                string bgFile = Path.Combine(CacheDirectory, $"{safeKey}_bg.b64");

                string art = File.Exists(artFile) ? File.ReadAllText(artFile) : string.Empty;
                string bg = File.Exists(bgFile) ? File.ReadAllText(bgFile) : string.Empty;

                return (art, bg);
            }
            catch
            {
                return (string.Empty, string.Empty);
            }
        }

        private static void SaveDiskCache(string key, (string ArtworkBase64, string BackdropBase64) art)
        {
            if (string.IsNullOrEmpty(CacheDirectory)) return;

            try
            {
                string safeKey = SanitizeFilename(Path.GetFileNameWithoutExtension(key));
                if (!string.IsNullOrEmpty(art.ArtworkBase64))
                {
                    File.WriteAllText(Path.Combine(CacheDirectory, $"{safeKey}_art.b64"), art.ArtworkBase64);
                }
                if (!string.IsNullOrEmpty(art.BackdropBase64))
                {
                    File.WriteAllText(Path.Combine(CacheDirectory, $"{safeKey}_bg.b64"), art.BackdropBase64);
                }
            }
            catch
            {
            }
        }
    }
}
