using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace SiteDiary.Data.Entities;

public class ApplicationUser : IdentityUser
{
    [Required]
    [MaxLength(100)]
    public string FullName { get; set; } = string.Empty;
}