using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace CRUD1.Models;

public enum UserRole
{
    Admin = 0,
    User = 1
}

[Index(nameof(Username), IsUnique = true)]
public class User
{
    [Key]
    public int Id { get; set; }

    [Required]
    [StringLength(20, MinimumLength = 3)]
    [RegularExpression("^[a-zA-Z0-9]+$", ErrorMessage = "Username must be alphanumeric (3-20 chars)")]
    public string Username { get; set; } = string.Empty;

    [Required]
    [StringLength(20, MinimumLength = 4)]
    [RegularExpression("^[a-zA-Z0-9&^!@#]+$", ErrorMessage = "Password must be 4-20 chars: letters, digits, &^!@#")]
    public string Password { get; set; } = string.Empty;

    [Required]
    public UserRole Role { get; set; } = UserRole.User;

    public Progression? Progression { get; set; }

    public ICollection<InventoryEntry> InventoryEntries { get; set; } = new List<InventoryEntry>();
}