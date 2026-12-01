namespace FaceRecognition.Application.Abstractions;

public interface IImageLoader
{
    Task<byte[]> LoadAsync(string source, CancellationToken cancellationToken);
}
