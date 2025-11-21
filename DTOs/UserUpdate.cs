using System.ComponentModel.DataAnnotations;

namespace CRUD1.DTOs;

public record UserUpdate(
    [param: Required]
    [param: StringLength(20, MinimumLength = 3)]
    [param: RegularExpression("^[a-zA-Z0-9]+$", ErrorMessage = "Username must be alphanumeric (3-20 chars)")]
    string Username,

    [param: Required]
    [param: StringLength(20, MinimumLength = 4)]
    [param: RegularExpression("^[a-zA-Z0-9&^!@#]+$", ErrorMessage = "Password must be 4-20 chars: letters, digits, &^!@#")]
    string Password,

    [param: Range(0, 1)]
    int Role);
