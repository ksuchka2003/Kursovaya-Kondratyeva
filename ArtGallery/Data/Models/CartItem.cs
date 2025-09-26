using System;
using System.Collections.Generic;

namespace ArtGallery.Data.Models;

public partial class CartItem
{
    public int CartItemId { get; set; }

    public int UserId { get; set; }

    public int ArtworkId { get; set; }

    public DateTime AddedAt { get; set; }

    public bool IsSelected { get; set; }

    public virtual Artwork Artwork { get; set; } = null!;

    public virtual User User { get; set; } = null!;
}
