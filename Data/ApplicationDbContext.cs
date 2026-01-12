using BookZone.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace BookZone.Data
{
    public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<Book>? Books { get; set; }
        public DbSet<Category>? Categories { get; set; }

        public DbSet<Publisher>? Publishers { get; set; }
        public DbSet<Author>? Authors { get; set; } 
        public DbSet<AuthorBooks>? AuthorBooks { get; set; }
        public DbSet<Review>? Reviews { get; set; }
        public DbSet<Order>? Orders { get; set; }
        public DbSet<OrderBooks>? OrderBooks { get; set; }
        public DbSet<ApplicationUser> ApplicationUsers { get; set; }

        public DbSet<Wishlist>? Wishlists { get; set; }

        public DbSet<WishlistBooks>? WishlistBooks { get; set; }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);
            builder.Entity<AuthorBooks>()
                .HasOne(ab => ab.Author)
                .WithMany(a => a.AuthorBooks)
                .HasForeignKey(ab => ab.AuthorId);
            builder.Entity<AuthorBooks>()
                .HasOne(ab => ab.Book)
                .WithMany(b => b.AuthorBooks)
                .HasForeignKey(ab => ab.BookId);
            builder.Entity<OrderBooks>()
                .HasOne(ob => ob.Order)
                .WithMany(o => o.OrderBooks)
                .HasForeignKey(ob => ob.OrderId);
            builder.Entity<OrderBooks>()
                .HasOne(ob => ob.Book)
                .WithMany(b => b.OrderBooks)
                .HasForeignKey(ob => ob.BookId);
            builder.Entity<WishlistBooks>()
                .HasOne(wb => wb.Wishlist)
                .WithMany(w => w.WishlistBooks)
                .HasForeignKey(wb => wb.WishlistId);
            builder.Entity<WishlistBooks>()
                .HasOne(wb => wb.Book)
                .WithMany(b => b.WishlistBooks)
                .HasForeignKey(wb => wb.BookId);
        }

    }
}
