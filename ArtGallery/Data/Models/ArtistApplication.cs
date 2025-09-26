using System;
using System.Collections.Generic;

namespace ArtGallery.Data.Models;

public partial class ArtistApplication
{
    public int ApplicationId { get; set; }

    public int UserId { get; set; }

    public int ArtistId { get; set; }

    public string? Status { get; set; }

    public DateTime? ApplicationDate { get; set; }

    public DateTime? CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public virtual ArtistProfile Artist { get; set; } = null!;

    public virtual User User { get; set; } = null!;
}
