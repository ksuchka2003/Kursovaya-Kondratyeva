using System;
using System.Collections.Generic;

namespace ArtGallery.Data.Models;

public partial class Style
{
    public int StyleId { get; set; }

    public string StyleName { get; set; } = null!;

    public virtual ICollection<Artwork> Artworks { get; set; } = new List<Artwork>();

    public virtual ICollection<Order> Orders { get; set; } = new List<Order>();
}
