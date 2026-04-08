using BaseProject.SharedKernel.Interfaces;
using Microsoft.Extensions.Logging;
using Minio;
using Minio.DataModel.Args;

namespace BaseProject.Infrastructure.Storage;

public sealed class MinioFileStorage(
    IMinioClient minioClient,
    ILogger<MinioFileStorage> logger) : IFileStorage
{
    public async Task<string> UploadAsync(
        string bucketName, string objectName, Stream data,
        string contentType, CancellationToken cancellationToken = default)
    {
        await EnsureBucketExistsAsync(bucketName, cancellationToken);

        await minioClient.PutObjectAsync(new PutObjectArgs()
            .WithBucket(bucketName)
            .WithObject(objectName)
            .WithStreamData(data)
            .WithObjectSize(data.Length)
            .WithContentType(contentType), cancellationToken);

        logger.LogInformation("Uploaded {ObjectName} to {Bucket}", objectName, bucketName);
        return $"{bucketName}/{objectName}";
    }

    public async Task<Stream> DownloadAsync(
        string bucketName, string objectName,
        CancellationToken cancellationToken = default)
    {
        var memoryStream = new MemoryStream();
        await minioClient.GetObjectAsync(new GetObjectArgs()
            .WithBucket(bucketName)
            .WithObject(objectName)
            .WithCallbackStream(stream => stream.CopyTo(memoryStream)), cancellationToken);

        memoryStream.Position = 0;
        return memoryStream;
    }

    public async Task DeleteAsync(
        string bucketName, string objectName,
        CancellationToken cancellationToken = default)
    {
        await minioClient.RemoveObjectAsync(new RemoveObjectArgs()
            .WithBucket(bucketName)
            .WithObject(objectName), cancellationToken);

        logger.LogInformation("Deleted {ObjectName} from {Bucket}", objectName, bucketName);
    }

    public async Task<string> GetPresignedUrlAsync(
        string bucketName, string objectName,
        int expiryInSeconds = 3600, CancellationToken cancellationToken = default)
    {
        return await minioClient.PresignedGetObjectAsync(new PresignedGetObjectArgs()
            .WithBucket(bucketName)
            .WithObject(objectName)
            .WithExpiry(expiryInSeconds));
    }

    private async Task EnsureBucketExistsAsync(
        string bucketName, CancellationToken cancellationToken)
    {
        var exists = await minioClient.BucketExistsAsync(
            new BucketExistsArgs().WithBucket(bucketName), cancellationToken);

        if (!exists)
        {
            await minioClient.MakeBucketAsync(
                new MakeBucketArgs().WithBucket(bucketName), cancellationToken);
        }
    }
}
