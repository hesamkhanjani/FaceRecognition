FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY global.json nuget.config FaceRecognition.slnx ./
COPY src/FaceRecognition.Domain/FaceRecognition.Domain.csproj src/FaceRecognition.Domain/
COPY src/FaceRecognition.Application/FaceRecognition.Application.csproj src/FaceRecognition.Application/
COPY src/FaceRecognition.Infrastructure/FaceRecognition.Infrastructure.csproj src/FaceRecognition.Infrastructure/
COPY src/FaceRecognition.Api/FaceRecognition.Api.csproj src/FaceRecognition.Api/
RUN dotnet restore src/FaceRecognition.Api/FaceRecognition.Api.csproj -r linux-x64

COPY src/ src/
RUN dotnet publish src/FaceRecognition.Api/FaceRecognition.Api.csproj -c Release -r linux-x64 --self-contained false --no-restore -o /app

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

RUN apt-get update \
    && apt-get install -y --no-install-recommends libgtk-3-0t64 libfreetype6 libharfbuzz0b libdrm2 libatomic1 libx11-6 \
    && rm -rf /var/lib/apt/lists/*

COPY --from=build /app .

ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080

ENTRYPOINT ["dotnet", "FaceRecognition.Api.dll"]
