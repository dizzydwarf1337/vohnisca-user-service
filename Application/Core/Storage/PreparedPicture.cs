using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats;

namespace ImageUploads;

internal static class PreparedPicture
{
    internal static bool LibraryUrl(string url, string? baseUrl)
    {
        if (string.IsNullOrWhiteSpace(baseUrl) || url.Length > 500 ||
            !Uri.TryCreate(url, UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttps)
            return false;
        var prefix = baseUrl.TrimEnd('/') + "/";
        return url.StartsWith(prefix, StringComparison.Ordinal) &&
            System.Text.RegularExpressions.Regex.IsMatch(url[prefix.Length..],
                @"\A(?:[a-zA-Z0-9_-]+/)*images/(?:[a-z0-9_-]+/)*[a-z0-9_-]+\.(?:jpg|png)\z");
    }

    internal static bool Valid(byte[] bytes, string? mime)
    {
        if (mime != "image/webp" || bytes.Length is 0 or > 300 * 1024) return false;
        try
        {
            if (Image.DetectFormat(bytes).DefaultMimeType != mime) return false;
            var options = new DecoderOptions { MaxFrames = 2 };
            var info = Image.Identify(options, bytes);
            if (info.Width > 1600 || info.Height > 1600 || info.Metadata.ExifProfile != null ||
                info.Metadata.IccProfile != null || info.Metadata.XmpProfile != null ||
                info.Metadata.IptcProfile != null) return false;
            using var picture = Image.Load(options, bytes);
            return picture.Frames.Count == 1;
        }
        catch (Exception ex) when (ex is UnknownImageFormatException or InvalidImageContentException
            or NotSupportedException or ArgumentException or IOException or OverflowException)
        {
            return false;
        }
    }
}
