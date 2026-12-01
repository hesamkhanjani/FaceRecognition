using FaceRecognition.Domain.Entities;

namespace FaceRecognition.Application.Abstractions;

public interface IFaceDetector
{
    FaceDetectionResult Detect(byte[] image);
}
