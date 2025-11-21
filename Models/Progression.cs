using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CRUD1.Models;

public class Progression
{
    [Key]
    public int Id { get; set; }

    [Required]
    public int UserId { get; set; }

    [Range(0, int.MaxValue)]
    public int Count { get; set; }

    [Range(0, int.MaxValue)]
    public int TotalClickValue { get; set; }

    [Range(1, int.MaxValue)]
    public int Multiplier { get; set; } = 1;

    [Range(0, int.MaxValue)]
    public int BestScore { get; set; }

    public User User { get; set; } = null!;
}
