using System;
using System.Collections.Generic;

namespace ArtGallery.Data.Models;

public partial class ArtistProfile
{
    public int ArtistId { get; set; }

    public int? UserId { get; set; }

    public string FullName { get; set; } = null!;

    public string? Pseudonym { get; set; }

    public int? BirthYear { get; set; }

    public int? DeathYear { get; set; }

    public string? Nationality { get; set; }

    public string? PaintingStyle { get; set; }

    public string? Bio { get; set; }

    public string? Education { get; set; }

    public string? Techniques { get; set; }

    public string? Status { get; set; }

    public string? AdminNotes { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime? ApprovedAt { get; set; }

    public string? PhotoUrl { get; set; }

    public virtual ICollection<ArtistApplication> ArtistApplications { get; set; } = new List<ArtistApplication>();

    public virtual ICollection<Artwork> Artworks { get; set; } = new List<Artwork>();

    public virtual ICollection<Order> Orders { get; set; } = new List<Order>();

    public virtual ICollection<Purchase> Purchases { get; set; } = new List<Purchase>();

    public virtual User? User { get; set; }
}
