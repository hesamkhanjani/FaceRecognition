namespace FaceRecognition.Api.Contracts;

public sealed record FaceDetectionRequest(string Image);

public sealed record FaceDetectionResponse(bool IsHumanFace, bool IsFrontalFace, int Confidence);

public sealed record FaceCropResponse(string Image);
