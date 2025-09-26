using System;
using System.Collections.Generic;

namespace ArtGallery.Data.Models;

public partial class ExpertProfile
{
    public int ExpertId { get; set; }

    public int UserId { get; set; }

    public string FullName { get; set; } = null!;

    public string? PhotoUrl { get; set; }

    public string? Bio { get; set; }

    public string? Credentials { get; set; }

    public string? Specialization { get; set; }

    public int? ExperienceYears { get; set; }

    public string? Education { get; set; }

    public string? Status { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime? ApprovedAt { get; set; }

    public virtual ICollection<ExhibitionArtwork> ExhibitionArtworks { get; set; } = new List<ExhibitionArtwork>();

    public virtual ICollection<Exhibition> Exhibitions { get; set; } = new List<Exhibition>();

    public virtual User User { get; set; } = null!;
}
