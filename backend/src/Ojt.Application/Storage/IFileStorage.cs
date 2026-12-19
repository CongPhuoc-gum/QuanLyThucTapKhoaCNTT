namespace Ojt.Application.Storage;

/// <summary>
/// Lưu trữ file đính kèm (biểu mẫu, bài nộp...). Mặc định dữ liệu nằm trong DB (bytea);
/// khi cấu hình `Storage:Provider=Minio`, file được đẩy lên bucket MinIO/S3 và DB chỉ giữ object key.
/// </summary>
public interface IFileStorage
{
    /// <summary>Đang dùng object storage thật (MinIO/S3) hay vẫn lưu bytea trong DB.</summary>
    bool DungObjectStorage { get; }

    /// <summary>Lưu file và trả object key (rỗng khi ở chế độ DB).</summary>
    Task<string> LuuAsync(string thuMuc, string maDinhDanh, string tenFile, byte[] duLieu, string? contentType, CancellationToken cancellationToken = default);

    /// <summary>Đọc file theo object key; null nếu không có/không đọc được.</summary>
    Task<byte[]?> DocAsync(string? objectKey, CancellationToken cancellationToken = default);
}
