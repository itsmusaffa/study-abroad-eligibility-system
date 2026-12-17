using Microsoft.AspNetCore.Identity;

namespace StudyAbroad.Models;

/// <summary>Application user. Role: "Student" or "Admin".</summary>
public class ApplicationUser : IdentityUser
{
    public string FullName { get; set; } = "";
    public StudentProfile? Profile { get; set; }
}
