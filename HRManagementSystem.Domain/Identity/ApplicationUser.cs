using HRManagementSystem.Domain.Entities;
using Microsoft.AspNetCore.Identity;

namespace HRManagementSystem.Domain.Identity;

public class ApplicationUser : IdentityUser
{
    public bool IsActive { get; set; } = true;

    public Employee? Employee { get; set; }
}
