using System;
using System.Collections.Generic;
using GroceryMart.Web.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace GroceryMart.Web.Data;

public partial class GroceryMartDbContext : DbContext
{
    public GroceryMartDbContext(DbContextOptions<GroceryMartDbContext> options)
        : base(options)
    {
    }

    public virtual DbSet<Cart> Carts { get; set; }

    public virtual DbSet<CartItem> CartItems { get; set; }

    public virtual DbSet<Category> Categories { get; set; }

    public virtual DbSet<Order> Orders { get; set; }

    public virtual DbSet<OrderItem> OrderItems { get; set; }

    public virtual DbSet<OrderReview> OrderReviews { get; set; }

    public virtual DbSet<OrderReviewItem> OrderReviewItems { get; set; }

    public virtual DbSet<OrderTaxDetail> OrderTaxDetails { get; set; }

    public virtual DbSet<OtpRequest> OtpRequests { get; set; }

    public virtual DbSet<PageView> PageViews { get; set; }

    public virtual DbSet<Product> Products { get; set; }

    public virtual DbSet<TaxConfig> TaxConfigs { get; set; }

    public virtual DbSet<UserAddress> UserAddresses { get; set; }

    public virtual DbSet<WalletTransaction> WalletTransactions { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Cart>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("pk_carts");

            entity.ToTable("carts");

            entity.HasIndex(e => e.SessionId, "idx_carts_session_id");

            entity.HasIndex(e => e.UserId, "idx_carts_user_id");

            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("now()")
                .HasColumnType("timestamp without time zone")
                .HasColumnName("created_at");
            entity.Property(e => e.SessionId)
                .HasMaxLength(200)
                .HasColumnName("session_id");
            entity.Property(e => e.UpdatedAt)
                .HasDefaultValueSql("now()")
                .HasColumnType("timestamp without time zone")
                .HasColumnName("updated_at");
            entity.Property(e => e.UserId)
                .HasMaxLength(450)
                .HasColumnName("user_id");
        });

        modelBuilder.Entity<CartItem>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("pk_cart_items");

            entity.ToTable("cart_items");

            entity.HasIndex(e => new { e.CartId, e.ProductId }, "uq_cart_items_cart_product").IsUnique();

            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.AddedAt)
                .HasDefaultValueSql("now()")
                .HasColumnType("timestamp without time zone")
                .HasColumnName("added_at");
            entity.Property(e => e.CartId).HasColumnName("cart_id");
            entity.Property(e => e.ProductId).HasColumnName("product_id");
            entity.Property(e => e.Quantity)
                .HasDefaultValue(1)
                .HasColumnName("quantity");
            entity.Property(e => e.UnitPrice)
                .HasPrecision(10, 2)
                .HasColumnName("unit_price");

            entity.HasOne(d => d.Cart).WithMany(p => p.CartItems)
                .HasForeignKey(d => d.CartId)
                .HasConstraintName("fk_cart_items_cart");

            entity.HasOne(d => d.Product).WithMany(p => p.CartItems)
                .HasForeignKey(d => d.ProductId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_cart_items_product");
        });

        modelBuilder.Entity<Category>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("pk_categories");

            entity.ToTable("categories");

            entity.HasIndex(e => e.Slug, "idx_categories_slug").IsUnique();

            entity.HasIndex(e => e.Slug, "uq_categories_slug").IsUnique();

            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("now()")
                .HasColumnType("timestamp without time zone")
                .HasColumnName("created_at");
            entity.Property(e => e.DisplayOrder)
                .HasDefaultValue(0)
                .HasColumnName("display_order");
            entity.Property(e => e.ImagePath)
                .HasMaxLength(300)
                .HasColumnName("image_path");
            entity.Property(e => e.IsActive)
                .HasDefaultValue(true)
                .HasColumnName("is_active");
            entity.Property(e => e.Name)
                .HasMaxLength(100)
                .HasColumnName("name");
            entity.Property(e => e.Slug)
                .HasMaxLength(120)
                .HasColumnName("slug");
        });

        modelBuilder.Entity<Order>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("pk_orders");

            entity.ToTable("orders");

            entity.HasIndex(e => new { e.DeliveryAgentId, e.Status }, "idx_orders_delivery_agent");

            entity.HasIndex(e => e.RazorpayOrderId, "idx_orders_razorpay_order_id");

            entity.HasIndex(e => e.Status, "idx_orders_status");

            entity.HasIndex(e => e.UserId, "idx_orders_user_id");

            entity.HasIndex(e => e.OrderNumber, "uq_orders_order_number").IsUnique();

            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.CancelReason)
                .HasMaxLength(300)
                .HasColumnName("cancel_reason");
            entity.Property(e => e.CancelledAt)
                .HasColumnType("timestamp without time zone")
                .HasColumnName("cancelled_at");
            entity.Property(e => e.DeliveredAt)
                .HasColumnType("timestamp without time zone")
                .HasColumnName("delivered_at");
            entity.Property(e => e.DeliveryAgentId)
                .HasMaxLength(450)
                .HasColumnName("delivery_agent_id");
            entity.Property(e => e.GrandTotal)
                .HasPrecision(10, 2)
                .HasColumnName("grand_total");
            entity.Property(e => e.OrderNumber)
                .HasMaxLength(30)
                .HasColumnName("order_number");
            entity.Property(e => e.PlacedAt)
                .HasDefaultValueSql("now()")
                .HasColumnType("timestamp without time zone")
                .HasColumnName("placed_at");
            entity.Property(e => e.RazorpayOrderId)
                .HasMaxLength(100)
                .HasColumnName("razorpay_order_id");
            entity.Property(e => e.RazorpayPaymentId)
                .HasMaxLength(100)
                .HasColumnName("razorpay_payment_id");
            entity.Property(e => e.RazorpaySignature)
                .HasMaxLength(300)
                .HasColumnName("razorpay_signature");
            entity.Property(e => e.ReceiptPath)
                .HasMaxLength(300)
                .HasColumnName("receipt_path");
            entity.Property(e => e.ShippingAddress)
                .HasMaxLength(500)
                .HasColumnName("shipping_address");
            entity.Property(e => e.ShippingCity)
                .HasMaxLength(100)
                .HasColumnName("shipping_city");
            entity.Property(e => e.ShippingPincode)
                .HasMaxLength(10)
                .HasColumnName("shipping_pincode");
            entity.Property(e => e.Status)
                .HasDefaultValue(0)
                .HasColumnName("status");
            entity.Property(e => e.SubTotal)
                .HasPrecision(10, 2)
                .HasColumnName("sub_total");
            entity.Property(e => e.TaxTotal)
                .HasPrecision(10, 2)
                .HasColumnName("tax_total");
            entity.Property(e => e.UpdatedAt)
                .HasDefaultValueSql("now()")
                .HasColumnType("timestamp without time zone")
                .HasColumnName("updated_at");
            entity.Property(e => e.UserId)
                .HasMaxLength(450)
                .HasColumnName("user_id");
            entity.Property(e => e.WalletUsed)
                .HasPrecision(12, 2)
                .HasColumnName("wallet_used");
        });

        modelBuilder.Entity<OrderItem>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("pk_order_items");

            entity.ToTable("order_items");

            entity.HasIndex(e => e.OrderId, "idx_order_items_order_id");

            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.LineTotal)
                .HasPrecision(10, 2)
                .HasColumnName("line_total");
            entity.Property(e => e.OrderId).HasColumnName("order_id");
            entity.Property(e => e.ProductId).HasColumnName("product_id");
            entity.Property(e => e.ProductName)
                .HasMaxLength(200)
                .HasColumnName("product_name");
            entity.Property(e => e.Quantity).HasColumnName("quantity");
            entity.Property(e => e.Unit)
                .HasMaxLength(50)
                .HasColumnName("unit");
            entity.Property(e => e.UnitPrice)
                .HasPrecision(10, 2)
                .HasColumnName("unit_price");

            entity.HasOne(d => d.Order).WithMany(p => p.OrderItems)
                .HasForeignKey(d => d.OrderId)
                .HasConstraintName("fk_order_items_order");

            entity.HasOne(d => d.Product).WithMany(p => p.OrderItems)
                .HasForeignKey(d => d.ProductId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_order_items_product");
        });

        modelBuilder.Entity<OrderReview>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("pk_order_reviews");

            entity.ToTable("order_reviews");

            entity.HasIndex(e => new { e.OverallRating, e.CreatedAt }, "idx_order_reviews_best")
                .IsDescending()
                .HasFilter("((is_hidden = false) AND (comment IS NOT NULL))");

            entity.HasIndex(e => e.OrderId, "uq_order_reviews_order").IsUnique();

            entity.Property(e => e.Id)
                .UseIdentityAlwaysColumn()
                .HasColumnName("id");
            entity.Property(e => e.Comment)
                .HasMaxLength(500)
                .HasColumnName("comment");
            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("now()")
                .HasColumnType("timestamp without time zone")
                .HasColumnName("created_at");
            entity.Property(e => e.DeliveryRating).HasColumnName("delivery_rating");
            entity.Property(e => e.IsHidden)
                .HasDefaultValue(false)
                .HasColumnName("is_hidden");
            entity.Property(e => e.OrderId).HasColumnName("order_id");
            entity.Property(e => e.OverallRating)
                .HasPrecision(3, 2)
                .HasColumnName("overall_rating");
            entity.Property(e => e.UserId)
                .HasMaxLength(450)
                .HasColumnName("user_id");

            entity.HasOne(d => d.Order).WithOne(p => p.OrderReview)
                .HasForeignKey<OrderReview>(d => d.OrderId)
                .HasConstraintName("fk_order_reviews_order");
        });

        modelBuilder.Entity<OrderReviewItem>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("pk_order_review_items");

            entity.ToTable("order_review_items");

            entity.HasIndex(e => e.ProductId, "idx_order_review_items_product");

            entity.HasIndex(e => new { e.ReviewId, e.ProductId }, "uq_order_review_items").IsUnique();

            entity.Property(e => e.Id)
                .UseIdentityAlwaysColumn()
                .HasColumnName("id");
            entity.Property(e => e.ProductId).HasColumnName("product_id");
            entity.Property(e => e.Rating).HasColumnName("rating");
            entity.Property(e => e.ReviewId).HasColumnName("review_id");

            entity.HasOne(d => d.Product).WithMany(p => p.OrderReviewItems)
                .HasForeignKey(d => d.ProductId)
                .HasConstraintName("fk_order_review_items_product");

            entity.HasOne(d => d.Review).WithMany(p => p.OrderReviewItems)
                .HasForeignKey(d => d.ReviewId)
                .HasConstraintName("fk_order_review_items_review");
        });

        modelBuilder.Entity<OrderTaxDetail>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("pk_order_tax_details");

            entity.ToTable("order_tax_details");

            entity.HasIndex(e => e.OrderId, "idx_order_tax_details_order_id");

            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.OrderId).HasColumnName("order_id");
            entity.Property(e => e.TaxAmount)
                .HasPrecision(10, 2)
                .HasColumnName("tax_amount");
            entity.Property(e => e.TaxName)
                .HasMaxLength(100)
                .HasColumnName("tax_name");
            entity.Property(e => e.TaxRate)
                .HasPrecision(5, 2)
                .HasColumnName("tax_rate");

            entity.HasOne(d => d.Order).WithMany(p => p.OrderTaxDetails)
                .HasForeignKey(d => d.OrderId)
                .HasConstraintName("fk_order_tax_details_order");
        });

        modelBuilder.Entity<OtpRequest>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("pk_otp_requests");

            entity.ToTable("otp_requests");

            entity.HasIndex(e => new { e.UserId, e.Purpose, e.CreatedAt }, "idx_otp_requests_user_purpose").IsDescending(false, false, true);

            entity.Property(e => e.Id)
                .UseIdentityAlwaysColumn()
                .HasColumnName("id");
            entity.Property(e => e.Attempts)
                .HasDefaultValue(0)
                .HasColumnName("attempts");
            entity.Property(e => e.CodeHash)
                .HasMaxLength(100)
                .HasColumnName("code_hash");
            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("now()")
                .HasColumnType("timestamp without time zone")
                .HasColumnName("created_at");
            entity.Property(e => e.ExpiresAt)
                .HasColumnType("timestamp without time zone")
                .HasColumnName("expires_at");
            entity.Property(e => e.IsUsed)
                .HasDefaultValue(false)
                .HasColumnName("is_used");
            entity.Property(e => e.NewValue)
                .HasMaxLength(256)
                .HasColumnName("new_value");
            entity.Property(e => e.Purpose).HasColumnName("purpose");
            entity.Property(e => e.UserId)
                .HasMaxLength(450)
                .HasColumnName("user_id");
        });

        modelBuilder.Entity<PageView>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("pk_page_views");

            entity.ToTable("page_views");

            entity.HasIndex(e => e.Timestamp, "idx_page_views_timestamp");

            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.IpAddress)
                .HasMaxLength(50)
                .HasColumnName("ip_address");
            entity.Property(e => e.Path)
                .HasMaxLength(500)
                .HasColumnName("path");
            entity.Property(e => e.SessionId)
                .HasMaxLength(200)
                .HasColumnName("session_id");
            entity.Property(e => e.Timestamp)
                .HasDefaultValueSql("now()")
                .HasColumnType("timestamp without time zone")
                .HasColumnName("timestamp");
            entity.Property(e => e.UserId)
                .HasMaxLength(450)
                .HasColumnName("user_id");
        });

        modelBuilder.Entity<Product>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("pk_products");

            entity.ToTable("products");

            entity.HasIndex(e => new { e.IsActive, e.CategoryId }, "idx_products_active_cat");

            entity.HasIndex(e => e.CategoryId, "idx_products_category_id");

            entity.HasIndex(e => e.Slug, "idx_products_slug").IsUnique();

            entity.HasIndex(e => e.Slug, "uq_products_slug").IsUnique();

            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.CategoryId).HasColumnName("category_id");
            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("now()")
                .HasColumnType("timestamp without time zone")
                .HasColumnName("created_at");
            entity.Property(e => e.Description).HasColumnName("description");
            entity.Property(e => e.ImagePath)
                .HasMaxLength(300)
                .HasColumnName("image_path");
            entity.Property(e => e.IsActive)
                .HasDefaultValue(true)
                .HasColumnName("is_active");
            entity.Property(e => e.Name)
                .HasMaxLength(200)
                .HasColumnName("name");
            entity.Property(e => e.PricePerUnit)
                .HasPrecision(10, 2)
                .HasColumnName("price_per_unit");
            entity.Property(e => e.Slug)
                .HasMaxLength(220)
                .HasColumnName("slug");
            entity.Property(e => e.StockQty)
                .HasDefaultValue(0)
                .HasColumnName("stock_qty");
            entity.Property(e => e.Unit)
                .HasMaxLength(50)
                .HasColumnName("unit");
            entity.Property(e => e.UpdatedAt)
                .HasDefaultValueSql("now()")
                .HasColumnType("timestamp without time zone")
                .HasColumnName("updated_at");

            entity.HasOne(d => d.Category).WithMany(p => p.Products)
                .HasForeignKey(d => d.CategoryId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_products_category");
        });

        modelBuilder.Entity<TaxConfig>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("pk_tax_configs");

            entity.ToTable("tax_configs");

            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.AppliesTo)
                .HasDefaultValue(0)
                .HasColumnName("applies_to");
            entity.Property(e => e.CategoryId).HasColumnName("category_id");
            entity.Property(e => e.IsActive)
                .HasDefaultValue(true)
                .HasColumnName("is_active");
            entity.Property(e => e.Name)
                .HasMaxLength(100)
                .HasColumnName("name");
            entity.Property(e => e.Rate)
                .HasPrecision(5, 2)
                .HasColumnName("rate");
            entity.Property(e => e.Type)
                .HasDefaultValue(0)
                .HasColumnName("type");

            entity.HasOne(d => d.Category).WithMany(p => p.TaxConfigs)
                .HasForeignKey(d => d.CategoryId)
                .OnDelete(DeleteBehavior.SetNull)
                .HasConstraintName("fk_tax_configs_category");
        });

        modelBuilder.Entity<UserAddress>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("pk_user_addresses");

            entity.ToTable("user_addresses");

            entity.HasIndex(e => e.UserId, "idx_user_addresses_user_id");

            entity.HasIndex(e => new { e.UserId, e.Type }, "ux_user_addresses_home_work")
                .IsUnique()
                .HasFilter("(type = ANY (ARRAY[0, 1]))");

            entity.Property(e => e.Id)
                .UseIdentityAlwaysColumn()
                .HasColumnName("id");
            entity.Property(e => e.AddressLine)
                .HasMaxLength(500)
                .HasColumnName("address_line");
            entity.Property(e => e.City)
                .HasMaxLength(100)
                .HasColumnName("city");
            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("now()")
                .HasColumnType("timestamp without time zone")
                .HasColumnName("created_at");
            entity.Property(e => e.Label)
                .HasMaxLength(50)
                .HasColumnName("label");
            entity.Property(e => e.Pincode)
                .HasMaxLength(10)
                .HasColumnName("pincode");
            entity.Property(e => e.RecipientName)
                .HasMaxLength(200)
                .HasColumnName("recipient_name");
            entity.Property(e => e.Type).HasColumnName("type");
            entity.Property(e => e.UpdatedAt)
                .HasDefaultValueSql("now()")
                .HasColumnType("timestamp without time zone")
                .HasColumnName("updated_at");
            entity.Property(e => e.UserId)
                .HasMaxLength(450)
                .HasColumnName("user_id");
        });

        modelBuilder.Entity<WalletTransaction>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("pk_wallet_transactions");

            entity.ToTable("wallet_transactions");

            entity.HasIndex(e => new { e.UserId, e.CreatedAt }, "idx_wallet_transactions_user").IsDescending(false, true);

            entity.HasIndex(e => e.OrderId, "ux_wallet_one_refund_per_order")
                .IsUnique()
                .HasFilter("((type = 0) AND (order_id IS NOT NULL))");

            entity.HasIndex(e => e.OrderId, "ux_wallet_one_spend_per_order")
                .IsUnique()
                .HasFilter("((type = 1) AND (order_id IS NOT NULL))");

            entity.Property(e => e.Id)
                .UseIdentityAlwaysColumn()
                .HasColumnName("id");
            entity.Property(e => e.Amount)
                .HasPrecision(12, 2)
                .HasColumnName("amount");
            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("now()")
                .HasColumnType("timestamp without time zone")
                .HasColumnName("created_at");
            entity.Property(e => e.Note)
                .HasMaxLength(300)
                .HasColumnName("note");
            entity.Property(e => e.OrderId).HasColumnName("order_id");
            entity.Property(e => e.Type).HasColumnName("type");
            entity.Property(e => e.UserId)
                .HasMaxLength(450)
                .HasColumnName("user_id");

            entity.HasOne(d => d.Order).WithOne(p => p.WalletTransaction)
                .HasForeignKey<WalletTransaction>(d => d.OrderId)
                .OnDelete(DeleteBehavior.SetNull)
                .HasConstraintName("fk_wallet_transactions_order");
        });

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
