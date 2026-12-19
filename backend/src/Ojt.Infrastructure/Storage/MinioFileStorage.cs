using Minio;
using Minio.DataModel.Args;
using Ojt.Application.Storage;

namespace Ojt.Infrastructure.Storage;

/// <summary>Lưu file lên MinIO (S3-compatible) khi cấu hình Storage:Provider=Minio.</summary>
public sealed class MinioFileStorage : IFileStorage
{
    private readonly IMinioClient _client;
    private readonly string _bucket;
    private bool _daKiemTraBucket;

    public MinioFileStorage(IMinioClient client, string bucket)
    {
        _client = client;
        _bucket = string.IsNullOrWhiteSpace(bucket) ? "ojt-files" : bucket.Trim();
    }

    public bool DungObjectStorage => true;

    private async Task DamBaoBucketAsync(CancellationToken cancellationToken)
    {
        if (_daKiemTraBucket) return;
        var tonTai = await _client.BucketExistsAsync(new BucketExistsArgs().WithBucket(_bucket), cancellationToken);
        if (!tonTai)
            await _client.MakeBucketAsync(new MakeBucketArgs().WithBucket(_bucket), cancellationToken);
        _daKiemTraBucket = true;
    }

    public async Task<string> LuuAsync(string thuMuc, string maDinhDanh, string tenFile, byte[] duLieu, string? contentType, CancellationToken cancellationToken = default)
    {
        await DamBaoBucketAsync(cancellationToken);
        var tenSach = Path.GetFileName(tenFile).Replace(' ', '_');
        var objectKey = $"{thuMuc.Trim('/')}/{maDinhDanh}/{Guid.NewGuid():N}_{tenSach}";
        using var stream = new MemoryStream(duLieu);
        await _client.PutObjectAsync(
            new PutObjectArgs()
                .WithBucket(_bucket)
                .WithObject(objectKey)
                .WithStreamData(stream)
                .WithContentType(string.IsNullOrWhiteSpace(contentType) ? "application/octet-stream" : contentType),
            cancellationToken);
        return objectKey;
    }

    public async Task<byte[]?> DocAsync(string? objectKey, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(objectKey)) return null;
        try
        {
            byte[]? ketQua = null;
            await _client.GetObjectAsync(
                new GetObjectArgs().WithBucket(_bucket).WithObject(objectKey)
                    .WithCallbackStream(stream =>
                    {
                        using var ms = new MemoryStream();
                        stream.CopyTo(ms);
                        ketQua = ms.ToArray();
                    }),
                cancellationToken);
            return ketQua;
        }
        catch (Minio.Exceptions.MinioException)
        {
            return null;
        }
    }
}

/// <summary>Chế độ mặc định: file nằm trong DB (bytea ở cột du_lieu) — IFileStorage không làm gì.</summary>
public sealed class DatabaseFileStorage : IFileStorage
{
    public bool DungObjectStorage => false;
    public Task<string> LuuAsync(string thuMuc, string maDinhDanh, string tenFile, byte[] duLieu, string? contentType, CancellationToken cancellationToken = default)
        => Task.FromResult(string.Empty);
    public Task<byte[]?> DocAsync(string? objectKey, CancellationToken cancellationToken = default)
        => Task.FromResult<byte[]?>(null);
}
