using System.ComponentModel.DataAnnotations;

namespace JobFlow.Web.Models;

public sealed class Job
{
    public Guid Id { get; set; } = Guid.NewGuid();
    [Required, StringLength(180)] public string Title { get; set; } = "";
    [StringLength(120)] public string? Department { get; set; }
    [StringLength(100)] public string? SalaryRange { get; set; }
    public string RequiredSkills { get; set; } = "";
    public string? AboutCompany { get; set; }
    [Required, StringLength(80)] public string Type { get; set; } = "Full-time";
    [Required, StringLength(180)] public string Location { get; set; } = "";
    [Required] public string JobSummary { get; set; } = "";
    public string Responsibilities { get; set; } = "";
    public string Qualifications { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    public bool IsActive { get; set; } = true;
    [Url, StringLength(1000)] public string? ApplyUrl { get; set; }
    public List<JobApplication> Applications { get; set; } = [];
    public string[] SkillList => SplitLines(RequiredSkills);
    public string[] ResponsibilityList => SplitLines(Responsibilities);
    public string[] QualificationList => SplitLines(Qualifications);
    private static string[] SplitLines(string value) => value.Split([',', '\n', '\r'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
}
