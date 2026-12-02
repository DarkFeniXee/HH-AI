using System;
using System.Collections.Generic;

namespace hr_api.Models;

public partial class Vacancy
{
    public int Id { get; set; }

    public string Title { get; set; } = null!;

    public string RawDescription { get; set; } = null!;

    public string? ParsedCriteria { get; set; }

    public string? Language { get; set; }

    public DateTime? CreatedAt { get; set; }

    public virtual ICollection<Evaluation> Evaluations { get; set; } = new List<Evaluation>();
}
