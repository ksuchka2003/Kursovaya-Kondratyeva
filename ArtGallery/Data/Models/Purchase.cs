using System;
using System.Collections.Generic;

namespace ArtGallery.Data.Models;

public partial class Purchase
{
    public int PurchaseId { get; set; }

    public int ArtworkId { get; set; }

    public int UserId { get; set; }

    public int ArtistId { get; set; }

    public decimal SalePrice { get; set; }

    public decimal? CommissionPercentage { get; set; }

    public decimal? CommissionAmount { get; set; }

    public decimal FinalAmount { get; set; }

    public string? PaymentMethod { get; set; }

    public string? PaymentStatus { get; set; }

    public DateTime PurchasedAt { get; set; }

    public DateTime? CompletedAt { get; set; }

    public virtual ArtistProfile Artist { get; set; } = null!;

    public virtual Artwork Artwork { get; set; } = null!;

    public virtual User User { get; set; } = null!;
}
