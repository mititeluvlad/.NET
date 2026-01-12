using BookZone.Data;
using BookZone.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BookZone.Controllers
{
    [Authorize]
    public class OrdersController : Controller
    {

        private readonly UserManager<ApplicationUser> _userManager;
        private readonly RoleManager<IdentityRole> _roleManager;
        private readonly ApplicationDbContext db;

    public OrdersController(ApplicationDbContext db,
        RoleManager<IdentityRole> role, UserManager<ApplicationUser> user)
        {
            this.db = db;
            _userManager = user;
            _roleManager = role;
        }

        public async Task<IActionResult> Index()
        {
            var currentUser = await _userManager.GetUserAsync(User);
            IQueryable<Order> orders;
            //Cos curent
            var currentCart = await db.Orders
                .Where(o => o.UserId == currentUser.Id && o.Status == false)
                .FirstOrDefaultAsync();
            //Comenzi deja plasate
            if(User.IsInRole("Admin"))
            {
                orders = db.Orders.Include(u => u.User);
            }
            else
            {
                orders = db.Orders
                    .Where(o => o.UserId == currentUser.Id && o.Status == true);
            }
            ViewBag.CurrentCart = currentCart;
            ViewBag.Orders = await orders.ToListAsync();

            return View();
        }

        public async Task<IActionResult> Cart()
        {
            var currentUser = await _userManager.GetUserAsync(User);
            var currentCart = await db.Orders
                .Where(o => o.UserId == currentUser.Id && o.Status == false)
                .Include(ob => ob.OrderBooks)
                .ThenInclude(b => b.Book)
                .FirstOrDefaultAsync();
            if (currentCart == null)
            {
                return RedirectToAction("Index", "Books");
            }
            return View(currentCart);
        }

        public async Task<IActionResult> Show(int id)
        {
            var currentUser  = await _userManager.GetUserAsync(User);
            var order = await db.Orders
                .Where(o => o.Id == id)
                .Include(ob => ob.OrderBooks)
                    .ThenInclude(b => b.Book)
                .Where(o => o.UserId == currentUser.Id || User.IsInRole("Admin"))
                .FirstOrDefaultAsync();

            if(order == null)
            {
                TempData["message"] = "Comanda nu exista sau nu aveti permisiunea sa o vizualizati";
                return RedirectToAction("Index");
            }
            else
            {
                TempData["message"] = "Comanda exista";
                return View(order);
            }
        }

        [HttpPost]
        public async Task<IActionResult> Checkout(Order requestOrder)
        {
            var currentUser = await _userManager.GetUserAsync(User);
            var currentCart = await db.Orders
                .Where(o => o.UserId == currentUser.Id && o.Status == false)
                .Include(ob => ob.OrderBooks)
                    .ThenInclude(b => b.Book)
                .FirstOrDefaultAsync();
            if (currentCart == null)
            {
                TempData["message"] = "Cosul este gol!";
                return RedirectToAction("Index", "Books");
            }
            if(ModelState.IsValid == false)
            {
                TempData["message"] = "Date invalide!";
                return View("Cart",currentCart);
            }
            foreach (var item in currentCart.OrderBooks)
            {
                var book = item.Book;

                if (book.Stock < item.Quantity)
                {
                    TempData["message"] = "Stoc insuficient";
                    TempData["messageType"] = "alert-danger";
                    return RedirectToAction("Cart");
                }
                book.Stock -= item.Quantity;
            }
            currentCart.Address = requestOrder.Address;
            currentCart.Date = DateTime.Now;
            currentCart.Status = true;
            currentCart.TotalAmount = currentCart.OrderBooks.Sum(ob => ob.Book.Price * ob.Quantity);
            await db.SaveChangesAsync();
            return RedirectToAction("Show",new {id = currentCart.Id});
        }

        [HttpPost]
        public async Task<IActionResult> RemoveItem(int orderBookId)
        {
            var orderItem = await db.OrderBooks
                                    .Include(ob => ob.Order)
                                    .FirstOrDefaultAsync(ob => ob.Id == orderBookId);
            if (orderItem == null || orderItem.Order.UserId != _userManager.GetUserId(User))
            {
                TempData["message"] = "Elementul nu poate fi șters.";
                TempData["messageType"] = "alert-danger";
                return RedirectToAction("Cart");
            }
            db.OrderBooks.Remove(orderItem);
            await db.SaveChangesAsync();

            TempData["message"] = "Cartea a fost eliminată din coș.";
            TempData["messageType"] = "success";
            return RedirectToAction("Cart");
        }
    }
}
