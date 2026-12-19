using System.ComponentModel.DataAnnotations;

namespace PhotoTagger.Models;

public class Photo
{
    [Key]
    public int Id { get; set; }

    [Required]
    [MaxLength(255)]
    public string FileName { get; set; } = string.Empty;

    [Required]
    [MaxLength(500)]
    public string FilePath { get; set; } = string.Empty;

    public DateTime UploadedAt { get; set; }

    public ICollection<PhotoTag> PhotoTags { get; set; } = new List<PhotoTag>();
}