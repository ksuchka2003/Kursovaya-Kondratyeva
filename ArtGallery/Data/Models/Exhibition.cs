using System;
using System.Collections.Generic;

namespace ArtGallery.Data.Models;

public partial class Exhibition
{
    public int ExhibitionId { get; set; }

    public int ExpertId { get; set; }

    public string Title { get; set; } = null!;

    public string? Description { get; set; }

    public string? ShortDescription { get; set; }

    public string? CoverImageUrl { get; set; }

    public DateOnly StartDate { get; set; }

    public DateOnly EndDate { get; set; }

    public string? Location { get; set; }

    public bool? IsVirtual { get; set; }

    public bool? IsPublished { get; set; }

    public decimal? TicketPrice { get; set; }

    public int? MaxVisitors { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public virtual ICollection<ExhibitionArtwork> ExhibitionArtworks { get; set; } = new List<ExhibitionArtwork>();

    public virtual ExpertProfile Expert { get; set; } = null!;

    public virtual ICollection<TicketPurchase> TicketPurchases { get; set; } = new List<TicketPurchase>();
}
