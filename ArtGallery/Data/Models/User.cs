using System;
using System.Collections.Generic;

namespace ArtGallery.Data.Models;

public partial class User
{
    public int UserId { get; set; }

    public string Email { get; set; } = null!;

    public string PasswordHash { get; set; } = null!;

    public int RoleId { get; set; }

    public DateTime CreatedAt { get; set; }

    public string? PaymentCredentials { get; set; }

    public int FavoritesCount { get; set; }

    public int OrdersCount { get; set; }

    public int TicketsCount { get; set; }

    public string? PhotoUrl { get; set; }

    public string Username { get; set; } = null!;

    public string? FirstName { get; set; }

    public string? LastName { get; set; }

    public virtual ICollection<ArtistApplication> ArtistApplications { get; set; } = new List<ArtistApplication>();

    public virtual ArtistProfile? ArtistProfile { get; set; }

    public virtual ICollection<CartItem> CartItems { get; set; } = new List<CartItem>();

    public virtual ExpertProfile? ExpertProfile { get; set; }

    public virtual ICollection<Favorite> Favorites { get; set; } = new List<Favorite>();

    public virtual ICollection<Order> Orders { get; set; } = new List<Order>();

    public virtual ICollection<Purchase> Purchases { get; set; } = new List<Purchase>();

    public virtual Role Role { get; set; } = null!;

    public virtual ICollection<TicketPurchase> TicketPurchases { get; set; } = new List<TicketPurchase>();
}
