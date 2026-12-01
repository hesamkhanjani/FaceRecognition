namespace FaceRecognition.Domain.Entities;

public sealed record FaceDetectionResult(bool IsHumanFace, bool IsFrontalFace, int Confidence, byte[]? FaceImage);
