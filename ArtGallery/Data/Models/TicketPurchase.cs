using System;
using System.Collections.Generic;

namespace ArtGallery.Data.Models;

public partial class TicketPurchase
{
    public int TicketPurchaseId { get; set; }

    public int UserId { get; set; }

    public int ExhibitionId { get; set; }

    public int Quantity { get; set; }

    public decimal TotalPrice { get; set; }

    public string? PaymentMethod { get; set; }

    public string? PaymentStatus { get; set; }

    public DateTime PurchasedAt { get; set; }

    public string? TicketCode { get; set; }

    public virtual Exhibition Exhibition { get; set; } = null!;

    public virtual User User { get; set; } = null!;
}
