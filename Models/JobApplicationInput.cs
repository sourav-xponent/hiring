using System.ComponentModel.DataAnnotations;

namespace JobFlow.Web.Models;

public sealed class JobApplicationInput
{
    public Guid JobId { get; set; }
    [Required, StringLength(100)] public string FirstName { get; set; } = "";
    [Required, StringLength(100)] public string LastName { get; set; } = "";
    [Required, EmailAddress, StringLength(254)] public string Email { get; set; } = "";
    [Phone, StringLength(40)] public string? PhoneNumber { get; set; }
    [Url, StringLength(500)] public string? LinkedInUrl { get; set; }
    [Required] public IFormFile? Resume { get; set; }
}
