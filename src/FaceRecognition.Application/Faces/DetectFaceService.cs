using FaceRecognition.Application.Abstractions;
using FaceRecognition.Domain.Entities;

namespace FaceRecognition.Application.Faces;

public sealed class DetectFaceService(IImageLoader imageLoader, IFaceDetector faceDetector)
{
    public async Task<FaceDetectionResult> DetectAsync(string image, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(image))
            throw new ArgumentException("Image is required.");

        var bytes = await imageLoader.LoadAsync(image.Trim(), cancellationToken);
        return faceDetector.Detect(bytes);
    }
}
