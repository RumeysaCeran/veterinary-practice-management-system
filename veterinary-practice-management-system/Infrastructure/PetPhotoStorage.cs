namespace VeterinaryPracticeManagementSystem.Infrastructure;

/// <summary>Fotoğraf kaydetme sonucunu taşır: başarılıysa dosyanın yolu, değilse hata mesajı.</summary>
public record PhotoSaveResult(string? RelativePath, string? ErrorMessage)
{
    public bool Succeeded => RelativePath is not null;
}

/// <summary>Evcil hayvan fotoğraflarını wwwroot/uploads/pets klasörüne kaydeder ve siler.</summary>
public interface IPetPhotoStorage
{
    Task<PhotoSaveResult> SaveAsync(IFormFile file);
    void Delete(string? relativePath);
}

public class PetPhotoStorage : IPetPhotoStorage
{
    public const long MaxBytes = 2 * 1024 * 1024;
    private const string Folder = "uploads/pets";

    private readonly IWebHostEnvironment _environment;
    private readonly ILogger<PetPhotoStorage> _logger;

    public PetPhotoStorage(IWebHostEnvironment environment, ILogger<PetPhotoStorage> logger)
    {
        _environment = environment;
        _logger = logger;
    }

    public async Task<PhotoSaveResult> SaveAsync(IFormFile file)
    {
        if (file.Length == 0)
        {
            return new PhotoSaveResult(null, "Seçilen dosya boş.");
        }

        if (file.Length > MaxBytes)
        {
            return new PhotoSaveResult(null, "Fotoğraf en fazla 2 MB olabilir.");
        }

        // Uzantıya güvenilmez: dosyanın ilk baytlarına bakılarak gerçekten resim olduğu doğrulanır.
        var header = new byte[12];
        await using (var stream = file.OpenReadStream())
        {
            _ = await stream.ReadAtLeastAsync(header, header.Length, throwOnEndOfStream: false);
        }

        var extension = DetectImageExtension(header);
        if (extension is null)
        {
            return new PhotoSaveResult(null, "Yalnızca JPEG, PNG veya WEBP fotoğraf yüklenebilir.");
        }

        // Dosya adı kullanıcıdan alınmaz; tahmin edilemeyen yeni bir ad üretilir.
        var fileName = $"{Guid.NewGuid():N}{extension}";
        var directory = Path.Combine(_environment.WebRootPath, "uploads", "pets");
        Directory.CreateDirectory(directory);

        await using (var target = File.Create(Path.Combine(directory, fileName)))
        {
            await file.CopyToAsync(target);
        }

        return new PhotoSaveResult($"{Folder}/{fileName}", null);
    }

    public void Delete(string? relativePath)
    {
        // Yalnızca bu sınıfın ürettiği yollar silinir; başka bir dosyaya erişilemez.
        if (string.IsNullOrEmpty(relativePath) || !relativePath.StartsWith(Folder + "/") ||
            Path.GetFileName(relativePath) != relativePath[(Folder.Length + 1)..])
        {
            return;
        }

        var fullPath = Path.Combine(_environment.WebRootPath, "uploads", "pets", Path.GetFileName(relativePath));
        try
        {
            File.Delete(fullPath);
        }
        catch (IOException ex)
        {
            _logger.LogWarning(ex, "Fotoğraf silinemedi: {Path}", fullPath);
        }
    }

    private static string? DetectImageExtension(byte[] header)
    {
        if (header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF)
        {
            return ".jpg";
        }

        if (header[0] == 0x89 && header[1] == 0x50 && header[2] == 0x4E && header[3] == 0x47)
        {
            return ".png";
        }

        if (header[0] == 'R' && header[1] == 'I' && header[2] == 'F' && header[3] == 'F' &&
            header[8] == 'W' && header[9] == 'E' && header[10] == 'B' && header[11] == 'P')
        {
            return ".webp";
        }

        return null;
    }
}
