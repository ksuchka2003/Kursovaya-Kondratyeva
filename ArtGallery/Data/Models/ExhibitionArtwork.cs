using System;
using System.Collections.Generic;

namespace ArtGallery.Data.Models;

public partial class ExhibitionArtwork
{
    public int ExhibitionId { get; set; }

    public int ArtworkId { get; set; }

    public string? Status { get; set; }

    public string? ArtistNotes { get; set; }

    public int AddedByExpertId { get; set; }

    public DateTime AddedAt { get; set; }

    public DateTime? ApprovedAt { get; set; }

    public DateTime? DeclinedAt { get; set; }

    public virtual ExpertProfile AddedByExpert { get; set; } = null!;

    public virtual Artwork Artwork { get; set; } = null!;

    public virtual Exhibition Exhibition { get; set; } = null!;
}
