using System;
using System.Collections.Generic;

namespace ArtGallery.Data.Models;

public partial class Technique
{
    public int TechniqueId { get; set; }

    public string TechniqueName { get; set; } = null!;

    public virtual ICollection<Artwork> Artworks { get; set; } = new List<Artwork>();

    public virtual ICollection<Order> Orders { get; set; } = new List<Order>();
}
