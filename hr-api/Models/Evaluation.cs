using System;
using System.Collections.Generic;

namespace hr_api.Models;

public partial class Evaluation
{
    public int Id { get; set; }

    public int VacancyId { get; set; }

    public int CandidateId { get; set; }

    public int? RelevanceScore { get; set; }

    public string? AiSummary { get; set; }

    public string? RecruiterNotes { get; set; }

    public string? CoverLetter { get; set; }

    public string? Status { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public virtual Candidate Candidate { get; set; } = null!;

    public virtual Vacancy Vacancy { get; set; } = null!;
}
