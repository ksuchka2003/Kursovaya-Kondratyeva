using System;
using System.Collections.Generic;
using ArtGallery.Data.Models;
using Microsoft.EntityFrameworkCore;

namespace ArtGallery.Data;

public partial class ApplicationDbContext : DbContext
{
    public ApplicationDbContext()
    {
    }

    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public virtual DbSet<ArtistApplication> ArtistApplications { get; set; }

    public virtual DbSet<ArtistProfile> ArtistProfiles { get; set; }

    public virtual DbSet<Artwork> Artworks { get; set; }

    public virtual DbSet<CartItem> CartItems { get; set; }

    public virtual DbSet<Exhibition> Exhibitions { get; set; }

    public virtual DbSet<ExhibitionArtwork> ExhibitionArtworks { get; set; }

    public virtual DbSet<ExpertProfile> ExpertProfiles { get; set; }

    public virtual DbSet<Favorite> Favorites { get; set; }

    public virtual DbSet<Genre> Genres { get; set; }

    public virtual DbSet<Order> Orders { get; set; }

    public virtual DbSet<Purchase> Purchases { get; set; }

    public virtual DbSet<Role> Roles { get; set; }

    public virtual DbSet<Style> Styles { get; set; }

    public virtual DbSet<Technique> Techniques { get; set; }

    public virtual DbSet<TicketPurchase> TicketPurchases { get; set; }

    public virtual DbSet<User> Users { get; set; }

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
#warning To protect potentially sensitive information in your connection string, you should move it out of source code. You can avoid scaffolding the connection string by using the Name= syntax to read it from configuration - see https://go.microsoft.com/fwlink/?linkid=2131148. For more guidance on storing connection strings, see https://go.microsoft.com/fwlink/?LinkId=723263.
        => optionsBuilder.UseNpgsql("Host=localhost;Port=5432;Database=Gallery;Username=postgres;Password=123");

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ArtistApplication>(entity =>
        {
            entity.HasKey(e => e.ApplicationId).HasName("artist_applications_pkey");

            entity.ToTable("artist_applications");

            entity.Property(e => e.ApplicationId).HasColumnName("application_id");
            entity.Property(e => e.ApplicationDate)
                .HasDefaultValueSql("now()")
                .HasColumnName("application_date");
            entity.Property(e => e.ArtistId).HasColumnName("artist_id");
            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("now()")
                .HasColumnName("created_at");
            entity.Property(e => e.Status)
                .HasMaxLength(20)
                .HasDefaultValueSql("'pending'::character varying")
                .HasColumnName("status");
            entity.Property(e => e.UpdatedAt)
                .HasDefaultValueSql("now()")
                .HasColumnName("updated_at");
            entity.Property(e => e.UserId).HasColumnName("user_id");

            entity.HasOne(d => d.Artist).WithMany(p => p.ArtistApplications)
                .HasForeignKey(d => d.ArtistId)
                .HasConstraintName("artist_applications_artist_id_fkey");

            entity.HasOne(d => d.User).WithMany(p => p.ArtistApplications)
                .HasForeignKey(d => d.UserId)
                .HasConstraintName("artist_applications_user_id_fkey");
        });

        modelBuilder.Entity<ArtistProfile>(entity =>
        {
            entity.HasKey(e => e.ArtistId).HasName("artist_profiles_pkey");

            entity.ToTable("artist_profiles");

            entity.HasIndex(e => e.UserId, "artist_profiles_user_id_key").IsUnique();

            entity.Property(e => e.ArtistId).HasColumnName("artist_id");
            entity.Property(e => e.AdminNotes).HasColumnName("admin_notes");
            entity.Property(e => e.ApprovedAt).HasColumnName("approved_at");
            entity.Property(e => e.Bio).HasColumnName("bio");
            entity.Property(e => e.BirthYear).HasColumnName("birth_year");
            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("now()")
                .HasColumnName("created_at");
            entity.Property(e => e.DeathYear).HasColumnName("death_year");
            entity.Property(e => e.Education).HasColumnName("education");
            entity.Property(e => e.FullName)
                .HasMaxLength(255)
                .HasColumnName("full_name");
            entity.Property(e => e.Nationality)
                .HasMaxLength(100)
                .HasColumnName("nationality");
            entity.Property(e => e.PaintingStyle)
                .HasMaxLength(200)
                .HasColumnName("painting_style");
            entity.Property(e => e.PhotoUrl).HasColumnName("photo_url");
            entity.Property(e => e.Pseudonym)
                .HasMaxLength(255)
                .HasColumnName("pseudonym");
            entity.Property(e => e.Status)
                .HasMaxLength(20)
                .HasDefaultValueSql("'approved'::character varying")
                .HasColumnName("status");
            entity.Property(e => e.Techniques).HasColumnName("techniques");
            entity.Property(e => e.UserId).HasColumnName("user_id");

            entity.HasOne(d => d.User).WithOne(p => p.ArtistProfile)
                .HasForeignKey<ArtistProfile>(d => d.UserId)
                .HasConstraintName("artist_profiles_user_id_fkey");
        });

        modelBuilder.Entity<Artwork>(entity =>
        {
            entity.HasKey(e => e.ArtworkId).HasName("artworks_pkey");

            entity.ToTable("artworks");

            entity.Property(e => e.ArtworkId).HasColumnName("artwork_id");
            entity.Property(e => e.ArtistId).HasColumnName("artist_id");
            entity.Property(e => e.CanBeExhibited)
                .HasDefaultValue(false)
                .HasColumnName("can_be_exhibited");
            entity.Property(e => e.ColorPalette)
                .HasMaxLength(200)
                .HasColumnName("color_palette");
            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("now()")
                .HasColumnName("created_at");
            entity.Property(e => e.CreationYear).HasColumnName("creation_year");
            entity.Property(e => e.Description).HasColumnName("description");
            entity.Property(e => e.GenreId).HasColumnName("genre_id");
            entity.Property(e => e.HeightCm)
                .HasPrecision(6, 2)
                .HasColumnName("height_cm");
            entity.Property(e => e.ImageUrl)
                .HasMaxLength(500)
                .HasColumnName("image_url");
            entity.Property(e => e.IsForSale)
                .HasDefaultValue(false)
                .HasColumnName("is_for_sale");
            entity.Property(e => e.IsSold)
                .HasDefaultValue(false)
                .HasColumnName("is_sold");
            entity.Property(e => e.Price)
                .HasPrecision(10, 2)
                .HasColumnName("price");
            entity.Property(e => e.StyleId).HasColumnName("style_id");
            entity.Property(e => e.TechniqueId).HasColumnName("technique_id");
            entity.Property(e => e.Title)
                .HasMaxLength(255)
                .HasColumnName("title");
            entity.Property(e => e.ViewCount)
                .HasDefaultValue(0)
                .HasColumnName("view_count");
            entity.Property(e => e.WidthCm)
                .HasPrecision(6, 2)
                .HasColumnName("width_cm");

            entity.HasOne(d => d.Artist).WithMany(p => p.Artworks)
                .HasForeignKey(d => d.ArtistId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("artworks_artist_id_fkey");

            entity.HasOne(d => d.Genre).WithMany(p => p.Artworks)
                .HasForeignKey(d => d.GenreId)
                .HasConstraintName("artworks_genre_id_fkey");

            entity.HasOne(d => d.Style).WithMany(p => p.Artworks)
                .HasForeignKey(d => d.StyleId)
                .HasConstraintName("artworks_style_id_fkey");

            entity.HasOne(d => d.Technique).WithMany(p => p.Artworks)
                .HasForeignKey(d => d.TechniqueId)
                .HasConstraintName("artworks_technique_id_fkey");
        });

        modelBuilder.Entity<CartItem>(entity =>
        {
            entity.HasKey(e => e.CartItemId).HasName("cart_items_pkey");

            entity.ToTable("cart_items");

            entity.HasIndex(e => new { e.UserId, e.ArtworkId }, "cart_items_user_id_artwork_id_key").IsUnique();

            entity.Property(e => e.CartItemId).HasColumnName("cart_item_id");
            entity.Property(e => e.AddedAt)
                .HasDefaultValueSql("now()")
                .HasColumnName("added_at");
            entity.Property(e => e.ArtworkId).HasColumnName("artwork_id");
            entity.Property(e => e.IsSelected)
                .HasDefaultValue(false)
                .HasColumnName("isselected");
            entity.Property(e => e.UserId).HasColumnName("user_id");

            entity.HasOne(d => d.Artwork).WithMany(p => p.CartItems)
                .HasForeignKey(d => d.ArtworkId)
                .HasConstraintName("cart_items_artwork_id_fkey");

            entity.HasOne(d => d.User).WithMany(p => p.CartItems)
                .HasForeignKey(d => d.UserId)
                .HasConstraintName("cart_items_user_id_fkey");
        });

        modelBuilder.Entity<Exhibition>(entity =>
        {
            entity.HasKey(e => e.ExhibitionId).HasName("exhibitions_pkey");

            entity.ToTable("exhibitions");

            entity.Property(e => e.ExhibitionId).HasColumnName("exhibition_id");
            entity.Property(e => e.CoverImageUrl)
                .HasMaxLength(500)
                .HasColumnName("cover_image_url");
            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("now()")
                .HasColumnName("created_at");
            entity.Property(e => e.Description).HasColumnName("description");
            entity.Property(e => e.EndDate).HasColumnName("end_date");
            entity.Property(e => e.ExpertId).HasColumnName("expert_id");
            entity.Property(e => e.IsPublished)
                .HasDefaultValue(false)
                .HasColumnName("is_published");
            entity.Property(e => e.IsVirtual)
                .HasDefaultValue(true)
                .HasColumnName("is_virtual");
            entity.Property(e => e.Location)
                .HasMaxLength(255)
                .HasColumnName("location");
            entity.Property(e => e.MaxVisitors).HasColumnName("max_visitors");
            entity.Property(e => e.ShortDescription)
                .HasMaxLength(500)
                .HasColumnName("short_description");
            entity.Property(e => e.StartDate).HasColumnName("start_date");
            entity.Property(e => e.TicketPrice)
                .HasPrecision(10, 2)
                .HasDefaultValueSql("0")
                .HasColumnName("ticket_price");
            entity.Property(e => e.Title)
                .HasMaxLength(255)
                .HasColumnName("title");
            entity.Property(e => e.UpdatedAt).HasColumnName("updated_at");

            entity.HasOne(d => d.Expert).WithMany(p => p.Exhibitions)
                .HasForeignKey(d => d.ExpertId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("exhibitions_expert_id_fkey");
        });

        modelBuilder.Entity<ExhibitionArtwork>(entity =>
        {
            entity.HasKey(e => new { e.ExhibitionId, e.ArtworkId }).HasName("exhibition_artworks_pkey");

            entity.ToTable("exhibition_artworks");

            entity.Property(e => e.ExhibitionId).HasColumnName("exhibition_id");
            entity.Property(e => e.ArtworkId).HasColumnName("artwork_id");
            entity.Property(e => e.AddedAt)
                .HasDefaultValueSql("now()")
                .HasColumnName("added_at");
            entity.Property(e => e.AddedByExpertId).HasColumnName("added_by_expert_id");
            entity.Property(e => e.ApprovedAt).HasColumnName("approved_at");
            entity.Property(e => e.ArtistNotes).HasColumnName("artist_notes");
            entity.Property(e => e.DeclinedAt).HasColumnName("declined_at");
            entity.Property(e => e.Status)
                .HasMaxLength(20)
                .HasDefaultValueSql("'pending'::character varying")
                .HasColumnName("status");

            entity.HasOne(d => d.AddedByExpert).WithMany(p => p.ExhibitionArtworks)
                .HasForeignKey(d => d.AddedByExpertId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("exhibition_artworks_added_by_expert_id_fkey");

            entity.HasOne(d => d.Artwork).WithMany(p => p.ExhibitionArtworks)
                .HasForeignKey(d => d.ArtworkId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("exhibition_artworks_artwork_id_fkey");

            entity.HasOne(d => d.Exhibition).WithMany(p => p.ExhibitionArtworks)
                .HasForeignKey(d => d.ExhibitionId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("exhibition_artworks_exhibition_id_fkey");
        });

        modelBuilder.Entity<ExpertProfile>(entity =>
        {
            entity.HasKey(e => e.ExpertId).HasName("expert_profiles_pkey");

            entity.ToTable("expert_profiles");

            entity.HasIndex(e => e.UserId, "expert_profiles_user_id_key").IsUnique();

            entity.Property(e => e.ExpertId).HasColumnName("expert_id");
            entity.Property(e => e.ApprovedAt).HasColumnName("approved_at");
            entity.Property(e => e.Bio).HasColumnName("bio");
            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("now()")
                .HasColumnName("created_at");
            entity.Property(e => e.Credentials).HasColumnName("credentials");
            entity.Property(e => e.Education).HasColumnName("education");
            entity.Property(e => e.ExperienceYears).HasColumnName("experience_years");
            entity.Property(e => e.FullName)
                .HasMaxLength(255)
                .HasColumnName("full_name");
            entity.Property(e => e.PhotoUrl)
                .HasMaxLength(500)
                .HasColumnName("photo_url");
            entity.Property(e => e.Specialization).HasColumnName("specialization");
            entity.Property(e => e.Status)
                .HasMaxLength(20)
                .HasDefaultValueSql("'pending'::character varying")
                .HasColumnName("status");
            entity.Property(e => e.UserId).HasColumnName("user_id");

            entity.HasOne(d => d.User).WithOne(p => p.ExpertProfile)
                .HasForeignKey<ExpertProfile>(d => d.UserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("expert_profiles_user_id_fkey");
        });

        modelBuilder.Entity<Favorite>(entity =>
        {
            entity.HasKey(e => e.FavoriteId).HasName("favorites_pkey");

            entity.ToTable("favorites");

            entity.Property(e => e.FavoriteId).HasColumnName("favorite_id");
            entity.Property(e => e.ArtworkId).HasColumnName("artwork_id");
            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("now()")
                .HasColumnType("timestamp without time zone")
                .HasColumnName("created_at");
            entity.Property(e => e.UserId).HasColumnName("user_id");

            entity.HasOne(d => d.Artwork).WithMany(p => p.Favorites)
                .HasForeignKey(d => d.ArtworkId)
                .HasConstraintName("favorites_artwork_id_fkey");

            entity.HasOne(d => d.User).WithMany(p => p.Favorites)
                .HasForeignKey(d => d.UserId)
                .HasConstraintName("favorites_user_id_fkey");
        });

        modelBuilder.Entity<Genre>(entity =>
        {
            entity.HasKey(e => e.GenreId).HasName("genres_pkey");

            entity.ToTable("genres");

            entity.HasIndex(e => e.GenreName, "genres_genre_name_key").IsUnique();

            entity.Property(e => e.GenreId).HasColumnName("genre_id");
            entity.Property(e => e.GenreName)
                .HasMaxLength(100)
                .HasColumnName("genre_name");
        });

        modelBuilder.Entity<Order>(entity =>
        {
            entity.HasKey(e => e.OrderId).HasName("orders_pkey");

            entity.ToTable("orders");

            entity.Property(e => e.OrderId).HasColumnName("order_id");
            entity.Property(e => e.ArtistId).HasColumnName("artist_id");
            entity.Property(e => e.ArtistNotes).HasColumnName("artist_notes");
            entity.Property(e => e.CompletedAt).HasColumnName("completed_at");
            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("now()")
                .HasColumnName("created_at");
            entity.Property(e => e.Description).HasColumnName("description");
            entity.Property(e => e.DesiredCompletionDate).HasColumnName("desired_completion_date");
            entity.Property(e => e.HeightCm)
                .HasPrecision(6, 2)
                .HasColumnName("height_cm");
            entity.Property(e => e.PriceQuote)
                .HasPrecision(10, 2)
                .HasColumnName("price_quote");
            entity.Property(e => e.ReferenceImages).HasColumnName("reference_images");
            entity.Property(e => e.Status)
                .HasMaxLength(20)
                .HasDefaultValueSql("'pending'::character varying")
                .HasColumnName("status");
            entity.Property(e => e.StyleId).HasColumnName("style_id");
            entity.Property(e => e.TechniqueId).HasColumnName("technique_id");
            entity.Property(e => e.Title)
                .HasMaxLength(255)
                .HasColumnName("title");
            entity.Property(e => e.UpdatedAt)
                .HasDefaultValueSql("now()")
                .HasColumnName("updated_at");
            entity.Property(e => e.UserId).HasColumnName("user_id");
            entity.Property(e => e.WidthCm)
                .HasPrecision(6, 2)
                .HasColumnName("width_cm");

            entity.HasOne(d => d.Artist).WithMany(p => p.Orders)
                .HasForeignKey(d => d.ArtistId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("orders_artist_id_fkey");

            entity.HasOne(d => d.Style).WithMany(p => p.Orders)
                .HasForeignKey(d => d.StyleId)
                .HasConstraintName("orders_style_id_fkey");

            entity.HasOne(d => d.Technique).WithMany(p => p.Orders)
                .HasForeignKey(d => d.TechniqueId)
                .HasConstraintName("orders_technique_id_fkey");

            entity.HasOne(d => d.User).WithMany(p => p.Orders)
                .HasForeignKey(d => d.UserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("orders_user_id_fkey");
        });

        modelBuilder.Entity<Purchase>(entity =>
        {
            entity.HasKey(e => e.PurchaseId).HasName("purchases_pkey");

            entity.ToTable("purchases");

            entity.HasIndex(e => e.ArtworkId, "purchases_artwork_id_key").IsUnique();

            entity.Property(e => e.PurchaseId).HasColumnName("purchase_id");
            entity.Property(e => e.ArtistId).HasColumnName("artist_id");
            entity.Property(e => e.ArtworkId).HasColumnName("artwork_id");
            entity.Property(e => e.CommissionAmount)
                .HasPrecision(10, 2)
                .HasDefaultValueSql("0")
                .HasColumnName("commission_amount");
            entity.Property(e => e.CommissionPercentage)
                .HasPrecision(5, 2)
                .HasDefaultValueSql("0")
                .HasColumnName("commission_percentage");
            entity.Property(e => e.CompletedAt).HasColumnName("completed_at");
            entity.Property(e => e.FinalAmount)
                .HasPrecision(10, 2)
                .HasColumnName("final_amount");
            entity.Property(e => e.PaymentMethod)
                .HasMaxLength(50)
                .HasColumnName("payment_method");
            entity.Property(e => e.PaymentStatus)
                .HasMaxLength(20)
                .HasDefaultValueSql("'pending'::character varying")
                .HasColumnName("payment_status");
            entity.Property(e => e.PurchasedAt)
                .HasDefaultValueSql("now()")
                .HasColumnName("purchased_at");
            entity.Property(e => e.SalePrice)
                .HasPrecision(10, 2)
                .HasColumnName("sale_price");
            entity.Property(e => e.UserId).HasColumnName("user_id");

            entity.HasOne(d => d.Artist).WithMany(p => p.Purchases)
                .HasForeignKey(d => d.ArtistId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("purchases_artist_id_fkey");

            entity.HasOne(d => d.Artwork).WithOne(p => p.Purchase)
                .HasForeignKey<Purchase>(d => d.ArtworkId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("purchases_artwork_id_fkey");

            entity.HasOne(d => d.User).WithMany(p => p.Purchases)
                .HasForeignKey(d => d.UserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("purchases_user_id_fkey");
        });

        modelBuilder.Entity<Role>(entity =>
        {
            entity.HasKey(e => e.RoleId).HasName("roles_pkey");

            entity.ToTable("roles");

            entity.HasIndex(e => e.RoleName, "roles_role_name_key").IsUnique();

            entity.Property(e => e.RoleId).HasColumnName("role_id");
            entity.Property(e => e.Description).HasColumnName("description");
            entity.Property(e => e.RoleName)
                .HasMaxLength(50)
                .HasColumnName("role_name");
        });

        modelBuilder.Entity<Style>(entity =>
        {
            entity.HasKey(e => e.StyleId).HasName("styles_pkey");

            entity.ToTable("styles");

            entity.HasIndex(e => e.StyleName, "styles_style_name_key").IsUnique();

            entity.Property(e => e.StyleId).HasColumnName("style_id");
            entity.Property(e => e.StyleName)
                .HasMaxLength(100)
                .HasColumnName("style_name");
        });

        modelBuilder.Entity<Technique>(entity =>
        {
            entity.HasKey(e => e.TechniqueId).HasName("techniques_pkey");

            entity.ToTable("techniques");

            entity.HasIndex(e => e.TechniqueName, "techniques_technique_name_key").IsUnique();

            entity.Property(e => e.TechniqueId).HasColumnName("technique_id");
            entity.Property(e => e.TechniqueName)
                .HasMaxLength(100)
                .HasColumnName("technique_name");
        });

        modelBuilder.Entity<TicketPurchase>(entity =>
        {
            entity.HasKey(e => e.TicketPurchaseId).HasName("ticket_purchases_pkey");

            entity.ToTable("ticket_purchases");

            entity.HasIndex(e => e.TicketCode, "ticket_purchases_ticket_code_key").IsUnique();

            entity.Property(e => e.TicketPurchaseId).HasColumnName("ticket_purchase_id");
            entity.Property(e => e.ExhibitionId).HasColumnName("exhibition_id");
            entity.Property(e => e.PaymentMethod)
                .HasMaxLength(50)
                .HasColumnName("payment_method");
            entity.Property(e => e.PaymentStatus)
                .HasMaxLength(20)
                .HasDefaultValueSql("'pending'::character varying")
                .HasColumnName("payment_status");
            entity.Property(e => e.PurchasedAt)
                .HasDefaultValueSql("now()")
                .HasColumnName("purchased_at");
            entity.Property(e => e.Quantity)
                .HasDefaultValue(1)
                .HasColumnName("quantity");
            entity.Property(e => e.TicketCode)
                .HasMaxLength(100)
                .HasColumnName("ticket_code");
            entity.Property(e => e.TotalPrice)
                .HasPrecision(10, 2)
                .HasColumnName("total_price");
            entity.Property(e => e.UserId).HasColumnName("user_id");

            entity.HasOne(d => d.Exhibition).WithMany(p => p.TicketPurchases)
                .HasForeignKey(d => d.ExhibitionId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("ticket_purchases_exhibition_id_fkey");

            entity.HasOne(d => d.User).WithMany(p => p.TicketPurchases)
                .HasForeignKey(d => d.UserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("ticket_purchases_user_id_fkey");
        });

        modelBuilder.Entity<User>(entity =>
        {
            entity.HasKey(e => e.UserId).HasName("users_pkey");

            entity.ToTable("users");

            entity.HasIndex(e => e.Email, "users_email_key").IsUnique();

            entity.Property(e => e.UserId).HasColumnName("user_id");
            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("now()")
                .HasColumnName("created_at");
            entity.Property(e => e.Email)
                .HasMaxLength(255)
                .HasColumnName("email");
            entity.Property(e => e.FavoritesCount)
                .HasDefaultValue(0)
                .HasColumnName("favorites_count");
            entity.Property(e => e.FirstName)
                .HasMaxLength(100)
                .HasColumnName("first_name");
            entity.Property(e => e.LastName)
                .HasMaxLength(100)
                .HasColumnName("last_name");
            entity.Property(e => e.OrdersCount)
                .HasDefaultValue(0)
                .HasColumnName("orders_count");
            entity.Property(e => e.PasswordHash)
                .HasMaxLength(255)
                .HasColumnName("password_hash");
            entity.Property(e => e.PaymentCredentials).HasColumnName("payment_credentials");
            entity.Property(e => e.PhotoUrl).HasColumnName("photo_url");
            entity.Property(e => e.RoleId).HasColumnName("role_id");
            entity.Property(e => e.TicketsCount)
                .HasDefaultValue(0)
                .HasColumnName("tickets_count");
            entity.Property(e => e.Username)
                .HasMaxLength(200)
                .HasColumnName("username");

            entity.HasOne(d => d.Role).WithMany(p => p.Users)
                .HasForeignKey(d => d.RoleId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("users_role_id_fkey");
        });

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
