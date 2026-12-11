using System.ComponentModel.DataAnnotations;

namespace JobFlow.Web.Models;

public sealed class BlogPost
{
    public Guid Id { get; set; } = Guid.NewGuid();
    [Required, StringLength(220)] public string Title { get; set; } = "";
    [Required, StringLength(220)] public string Slug { get; set; } = "";
    [Required, StringLength(500)] public string Excerpt { get; set; } = "";
    [Required] public string Content { get; set; } = "";
    [Url, StringLength(1000)] public string? CoverImage { get; set; }
    [Required, StringLength(120)] public string Author { get; set; } = "";
    public DateTime? PublishedAt { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
