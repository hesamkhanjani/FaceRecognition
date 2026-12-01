using FaceRecognition.Application.Abstractions;

namespace FaceRecognition.Infrastructure.Images;

public sealed class ImageLoader(HttpClient httpClient) : IImageLoader
{
    public async Task<byte[]> LoadAsync(string source, CancellationToken cancellationToken)
    {
        if (Uri.TryCreate(source, UriKind.Absolute, out var uri) &&
            (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps))
        {
            return await httpClient.GetByteArrayAsync(uri, cancellationToken);
        }

        var commaIndex = source.IndexOf(',');
        var base64 = commaIndex >= 0 ? source[(commaIndex + 1)..] : source;

        try
        {
            return Convert.FromBase64String(base64);
        }
        catch (FormatException)
        {
            throw new ArgumentException("Image must be a valid URL or Base64 string.");
        }
    }
}
