using System;
using System.Collections.Generic;

namespace hr_api.Models;

public partial class Template
{
    public int Id { get; set; }

    public string Type { get; set; } = null!;

    public string Language { get; set; } = null!;

    public string Title { get; set; } = null!;

    public string Content { get; set; } = null!;

    public DateTime? UpdatedAt { get; set; }
}
