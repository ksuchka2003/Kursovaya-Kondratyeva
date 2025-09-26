using System;
using System.Collections.Generic;

namespace ArtGallery.Data.Models;

public partial class Artwork
{
    public int ArtworkId { get; set; }

    public int ArtistId { get; set; }

    public string Title { get; set; } = null!;

    public string? Description { get; set; }

    public int? CreationYear { get; set; }

    public decimal? WidthCm { get; set; }

    public decimal? HeightCm { get; set; }

    public int? TechniqueId { get; set; }

    public int? StyleId { get; set; }

    public int? GenreId { get; set; }

    public string? ColorPalette { get; set; }

    public string ImageUrl { get; set; } = null!;

    public bool IsForSale { get; set; }

    public decimal? Price { get; set; }

    public bool? CanBeExhibited { get; set; }

    public bool? IsSold { get; set; }

    public DateTime CreatedAt { get; set; }

    public int? ViewCount { get; set; }

    public virtual ArtistProfile Artist { get; set; } = null!;

    public virtual ICollection<CartItem> CartItems { get; set; } = new List<CartItem>();

    public virtual ICollection<ExhibitionArtwork> ExhibitionArtworks { get; set; } = new List<ExhibitionArtwork>();

    public virtual ICollection<Favorite> Favorites { get; set; } = new List<Favorite>();

    public virtual Genre? Genre { get; set; }

    public virtual Purchase? Purchase { get; set; }

    public virtual Style? Style { get; set; }

    public virtual Technique? Technique { get; set; }
}
