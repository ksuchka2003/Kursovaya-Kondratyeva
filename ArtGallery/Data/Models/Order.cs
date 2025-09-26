using System;
using System.Collections.Generic;

namespace ArtGallery.Data.Models;

public partial class Order
{
    public int OrderId { get; set; }

    public int UserId { get; set; }

    public int ArtistId { get; set; }

    public string Title { get; set; } = null!;

    public string? Description { get; set; }

    public DateOnly? DesiredCompletionDate { get; set; }

    public string? Status { get; set; }

    public decimal? PriceQuote { get; set; }

    public string? ArtistNotes { get; set; }

    public decimal? WidthCm { get; set; }

    public decimal? HeightCm { get; set; }

    public int? TechniqueId { get; set; }

    public int? StyleId { get; set; }

    public List<string>? ReferenceImages { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public DateTime? CompletedAt { get; set; }

    public virtual ArtistProfile Artist { get; set; } = null!;

    public virtual Style? Style { get; set; }

    public virtual Technique? Technique { get; set; }

    public virtual User User { get; set; } = null!;
}
