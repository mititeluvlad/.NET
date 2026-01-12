using BookZone.Data;
using BookZone.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BookZone.Controllers
{
    [Authorize]
    public class WishlistsController : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly RoleManager<IdentityRole> _roleManager;
        private readonly ApplicationDbContext db;

        public WishlistsController(ApplicationDbContext db,
    RoleManager<IdentityRole> role, UserManager<ApplicationUser> user)
        {
            this.db = db;
            _userManager = user;
            _roleManager = role;
        }

        public async Task<IActionResult> Index()
        {
            var currentUser = await _userManager.GetUserAsync(User);
            var currentWishlist = await db.Wishlists
                .Where(w => w.UserId == currentUser.Id)
                .Include(wb => wb.WishlistBooks)
                .ThenInclude(b => b.Book)
                .FirstOrDefaultAsync();
            return View(currentWishlist);
        }

        [HttpPost]
        public async Task<IActionResult> Delete(int bookId)
        {
            var currentUser = await _userManager.GetUserAsync(User);
            var currentItem = await db.WishlistBooks
                .Include(wb => wb.Wishlist)
                .FirstOrDefaultAsync(wb => wb.BookId == bookId && wb.Wishlist.UserId == currentUser.Id);
            if (currentItem == null || currentItem.Wishlist.UserId != _userManager.GetUserId(User))
            {
                TempData["message"] = "Elementul nu poate fi șters.";
                TempData["messageType"] = "alert-danger";
                return RedirectToAction("Index");
            }
            else
            {
                db.WishlistBooks.Remove(currentItem);
                await db.SaveChangesAsync();

                TempData["message"] = "Cartea a fost eliminată din wishlist.";
                TempData["messageType"] = "success";
                return RedirectToAction("Index");
            }
        }

        [HttpPost]
        public async Task<IActionResult> MoveToCart(int bookId)
        {
            var userId = _userManager.GetUserId(User);

            //Gasim cartea din wishlist
            var wishlistItem = await db.WishlistBooks
                .Include(wb => wb.Wishlist)
                .FirstOrDefaultAsync(wb =>
                    wb.BookId == bookId &&
                    wb.Wishlist.UserId == userId);

            if (wishlistItem == null)
            {
                TempData["message"] = "Cartea nu există în wishlist.";
                TempData["messageType"] = "danger";
                return RedirectToAction("Index");
            }

            //Gasim cartea
            var book = await db.Books.FindAsync(bookId);
            if (book == null || book.Stock == 0)
            {
                TempData["message"] = "Cartea nu este disponibilă.";
                TempData["messageType"] = "danger";
                return RedirectToAction("Index");
            }

            //Gasim sau cream cosul
            var order = await db.Orders
                .Include(o => o.OrderBooks)
                .FirstOrDefaultAsync(o =>
                    o.UserId == userId &&
                    o.Status == false);

            if (order == null)
            {
                order = new Order
                {
                    UserId = userId,
                    Date = DateTime.Now,
                    Address = "Not set",
                    Status = false,
                    TotalAmount = 0
                };

                db.Orders.Add(order);
                await db.SaveChangesAsync();
            }

            //Adaugam cartea in cos
            var orderBook = order.OrderBooks
                .FirstOrDefault(ob => ob.BookId == bookId);

            if (orderBook == null)
            {
                orderBook = new OrderBooks
                {
                    BookId = book.Id,
                    OrderId = order.Id,
                    Quantity = 1
                };

                db.OrderBooks.Add(orderBook);
            }
            else
            {
                orderBook.Quantity += 1;
            }

            order.TotalAmount += book.Price;

            //Stergem din wishlist
            db.WishlistBooks.Remove(wishlistItem);

            await db.SaveChangesAsync();

            TempData["message"] = "Cartea a fost mutată în coș 🛒";
            TempData["messageType"] = "success";

            return RedirectToAction("Index");
        }


    }
}
