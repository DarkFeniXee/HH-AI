using System;
using System.Collections.Generic;

namespace hr_api.Models;

public partial class Candidate
{
    public int Id { get; set; }

    public string FullName { get; set; } = null!;

    public string? Email { get; set; }

    public string? Telegram { get; set; }

    public string? Whatsapp { get; set; }

    public string? HhResumeUrl { get; set; }

    public string RawResume { get; set; } = null!;

    public DateTime? CreatedAt { get; set; }

    public virtual ICollection<Evaluation> Evaluations { get; set; } = new List<Evaluation>();
}
