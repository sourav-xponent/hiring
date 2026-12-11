using System.ComponentModel.DataAnnotations;

namespace JobFlow.Web.Models;

public sealed class JobApplication
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid JobId { get; set; }
    public Job Job { get; set; } = null!;
    [Required, StringLength(100)] public string FirstName { get; set; } = "";
    [Required, StringLength(100)] public string LastName { get; set; } = "";
    [Required, EmailAddress, StringLength(254)] public string Email { get; set; } = "";
    [Phone, StringLength(40)] public string? PhoneNumber { get; set; }
    [Url, StringLength(500)] public string? LinkedInUrl { get; set; }
    [Required, StringLength(260)] public string ResumeFileName { get; set; } = "";
    public DateTime AppliedAt { get; set; } = DateTime.UtcNow;
}
