# FaceRecognition

A .NET web API that detects human faces in images.

Given an image (URL or Base64), it tells you:
- whether the image contains a human face
- whether the face is straight and frontal
- how confident the result is

It can also crop the face and return only that region.

---

## Contents

- [Features](#features)
- [Getting Started](#getting-started)
- [API](#api)
- [How It Works](#how-it-works)
- [Accuracy](#accuracy)
- [Project Structure](#project-structure)
- [Configuration](#configuration)
- [Limitations](#limitations)

---

## Features

- Input as a **URL** (`http`/`https`) or **Base64** (raw or with a `data:image/...;base64,` prefix)
- Supports common image formats (JPEG, PNG, WebP, BMP, ...)
- Detects human faces and rejects animal faces
- Checks whether the face is straight and frontal
- Crops the face and returns it as Base64
- Fully offline: no external services are called (except downloading the image when the input is a URL)
- Swagger UI for quick testing
- Ready to run with Docker

---

## Getting Started

### Requirements

- [.NET SDK 10](https://dotnet.microsoft.com/download) to run directly
- or [Docker](https://www.docker.com/) to run in a container

### Run directly

```powershell
dotnet run --project src/FaceRecognition.Api
```

The browser opens Swagger automatically at `http://localhost:5221/swagger`.

### Run with Docker

```powershell
docker compose up -d --build
```

The service starts on `http://localhost:5221`, with Swagger at `http://localhost:5221/swagger`.

To stop it:

```powershell
docker compose down
```

> The Docker image is built for **Linux x64**.

---

## API

Both endpoints take the same request body:

```json
{
  "image": "https://example.com/photo.jpg"
}
```

`image` can be any of the following:

| Type | Example |
|---|---|
| URL | `https://example.com/photo.jpg` |
| Raw Base64 | `/9j/4AAQSkZJRgABAQ...` |
| Data URI | `data:image/jpeg;base64,/9j/4AAQ...` |

### 1. Detect face

`POST /api/face-detection`

**Success (200):**

```json
{
  "isHumanFace": true,
  "isFrontalFace": true,
  "confidence": 95
}
```

| Field | Type | Description |
|---|---|---|
| `isHumanFace` | `bool` | Whether the image contains a human face |
| `isFrontalFace` | `bool` | `true` only when the face is human, straight, frontal and fully inside the image |
| `confidence` | `int` | Confidence (0–100) in the `isHumanFace` answer |

### 2. Crop face

`POST /api/face-detection/crop`

If a straight, frontal human face is found, returns only the face region (with some padding) as a Base64 JPEG. The crop is taken from the original image at full resolution.

**Success (200):**

```json
{
  "image": "/9j/4AAQSkZJRgABAQAAAQABAAD..."
}
```

**No frontal face found (422):**

```json
{
  "error": "No frontal human face was found in the image."
}
```

### Errors

| Status | Cause |
|---|---|
| `400` | Empty input, invalid Base64, not an image, or the URL could not be downloaded |
| `422` | (`crop` only) No straight, frontal human face was found |

### PowerShell example

```powershell
$body = @{ image = "https://example.com/photo.jpg" } | ConvertTo-Json
Invoke-RestMethod -Uri http://localhost:5221/api/face-detection -Method Post -Body $body -ContentType "application/json"
```

### curl example

```bash
curl -X POST http://localhost:5221/api/face-detection \
  -H "Content-Type: application/json" \
  -d '{"image":"https://example.com/photo.jpg"}'
```

---

## How It Works

Each image goes through several steps:

```
Input image
    │
    ▼
1. Face detection (YuNet)
    │  Finds every region that looks like a face
    ▼
2. Animal rejection (MobileNetV2)
    │  Classifies the area around each face;
    │  rejected if it is an animal with 90% or higher probability
    ▼
3. Re-check
    │  Enlarges the region and runs face detection again;
    │  rejected if no face is found the second time
    ▼
4. Frontal check (largest face)
    │  Uses 5 facial landmarks: both eyes, nose, both mouth corners
    ▼
Result
```

### Frontal face rules

`isFrontalFace` is `true` only when **all** of these hold:

| Rule | Meaning |
|---|---|
| Inside the image | The face box is fully inside the image and not cut off at an edge |
| Not tilted | The line between the eyes is at most 10 degrees from horizontal |
| Not turned left or right | The nose and mouth center sit between the eyes |
| Not tilted up or down | The nose sits in a normal position between the eyes and the mouth |

### Models

| Model | Purpose | Size |
|---|---|---|
| [YuNet](https://github.com/opencv/opencv_zoo/tree/main/models/face_detection_yunet) | Face detection and 5 facial landmarks | 227 KB |
| [MobileNetV2](https://github.com/onnx/models/tree/main/validated/vision/classification/mobilenet) | Animal detection (ImageNet) | 13 MB |

The models live in `src/FaceRecognition.Infrastructure/Models` and are copied next to the app on build.

---

## Accuracy

Tested on about 1,000 images in two separate sets. The second set contained images that were not used for tuning.

| Set | Faces detected | False positives on images without faces |
|---|---|---|
| Set 1 (494 images) | 270 of 272 | 0 of 222 |
| Set 2 (495 images) | 144 of 144 | 1 of 351 |
| **Total** | **99.5%** | **0.2%** |

Images without faces included dogs, cats, foxes, food, gold, landscapes and objects.

Processing takes about 300 ms per image.

---

## Project Structure

The project follows Clean Architecture:

```
FaceRecognition/
├── src/
│   ├── FaceRecognition.Domain/            Core models
│   │   └── Entities/
│   │       └── FaceDetectionResult.cs
│   │
│   ├── FaceRecognition.Application/       Use cases and interfaces
│   │   ├── Abstractions/
│   │   │   ├── IFaceDetector.cs
│   │   │   └── IImageLoader.cs
│   │   └── Faces/
│   │       └── DetectFaceService.cs
│   │
│   ├── FaceRecognition.Infrastructure/    Implementations
│   │   ├── Faces/
│   │   │   ├── YuNetFaceDetector.cs       Face detection and cropping
│   │   │   ├── AnimalClassifier.cs        Animal detection
│   │   │   ├── FaceOrientation.cs         Frontal face check
│   │   │   └── DetectedFace.cs
│   │   ├── Images/
│   │   │   └── ImageLoader.cs             URL and Base64 loading
│   │   └── Models/                        ONNX model files
│   │
│   └── FaceRecognition.Api/               Controllers and web setup
│       ├── Controllers/
│       │   └── FaceDetectionController.cs
│       └── Contracts/
│           └── FaceDetectionContracts.cs
│
├── Dockerfile
├── docker-compose.yml
├── global.json
├── nuget.config
└── FaceRecognition.slnx
```

Layer dependencies:

```
Api  ──►  Application  ──►  Domain
 │             ▲
 └──►  Infrastructure
```

### Libraries

| Library | Purpose |
|---|---|
| [OpenCvSharp4](https://github.com/shimat/opencvsharp) | Image processing and model inference |
| [Swashbuckle.AspNetCore](https://github.com/domaindrivendev/Swashbuckle.AspNetCore) | Swagger |

---

## Configuration

The main parameters are constants in the code:

| Parameter | Value | File |
|---|---|---|
| Minimum face detection score | `0.75` | `YuNetFaceDetector.cs` |
| Maximum animal probability | `0.9` | `YuNetFaceDetector.cs` |
| Maximum head tilt | `10` degrees | `FaceOrientation.cs` |
| Face crop padding | `30%` | `YuNetFaceDetector.cs` |
| URL download timeout | `30` seconds | `DependencyInjection.cs` |

---

## Limitations

- **Zero errors is not guaranteed.** High accuracy on the test images does not mean every image will be handled correctly.
- **Covered faces are not detected as covered.** The frontal check only looks at where the eyes, nose and mouth are. A face partly covered by a hand, mask or object may still return `isFrontalFace: true`.
- **Non-real faces were not tested.** Behavior on paintings, statues, dolls or cartoon characters is unknown.
- **Multiple faces:** when an image has several faces, the frontal check and the crop use only the **largest** face.
- **Docker targets Linux x64 only** and does not run on ARM processors.
