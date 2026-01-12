using BookZone.Data;
using BookZone.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace BookZone.Controllers
{
    [Authorize(Roles = "Admin")]
    public class UsersController1cs : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly RoleManager<IdentityRole> _roleManager;
        private readonly ApplicationDbContext db;

        public UsersController1cs(ApplicationDbContext db,
            RoleManager<IdentityRole> role, UserManager<ApplicationUser> user)
        {
            this.db = db; 
            user = _userManager;
            role = _roleManager;
        }
        public IActionResult Index()
        {
            var users = db.Users.OrderBy(u => u.UserName);
            ViewBag.Users = users;
            return View();
        }

        public async Task<IActionResult> ShowAsync(string id)
        {
            ApplicationUser? user = db.Users.Find(id);
            if(user == null)
            {
                return NotFound();
            }
            else 
            {
                var roles = await _userManager.GetRolesAsync(user);
                ViewBag.Roles = roles;
                ViewBag.UserCurent = await _userManager.GetUserAsync(User);
                return View(user);
            }
        }

        public async Task<ActionResult> Edit(string id)
        {
            ApplicationUser? user = db.Users.Find(id);
            if (user == null)
            {
                return NotFound();
            }
            else
            {
                ViewBag.AllRoles = GetAllRoles();
                var roleNames= await _userManager.GetRolesAsync(user);
                ViewBag.UserRole = _roleManager.Roles
                                    .Where(r => roleNames.Contains(r.Name))
                                    .Select(r => r.Id)
                                    .First();
                return View(user);
            }
        }

        [HttpPost]
        public async Task<ActionResult> Edit(string id, ApplicationUser newData, [FromForm] string newRole)
        {
            ApplicationUser? user = db.Users.Find(id);
            if(user is null)
            {
                return NotFound();
            }
            else
            {
                if (ModelState.IsValid)
                {
                    user.UserName = newData.UserName;
                    user.Email = newData.Email;
                    user.FirstName = newData.FirstName;
                    user.LastName = newData.LastName;
                    
                    var roles = db.Roles.ToList();

                    foreach (var role in roles)
                    {
                        await _userManager.RemoveFromRoleAsync(user, role.Name);
                    }

                    var roleNme = await _roleManager.FindByIdAsync(newRole);
                    await _userManager.AddToRoleAsync(user, roleNme.Name);
                    db.SaveChanges();
                }
                user.AllRoles = GetAllRoles();
                return RedirectToAction("Index");

            }
        }

        [HttpPost]
        public IActionResult Delete(string id)
        {
            var user = db.ApplicationUsers
                        .Include(u => u.Reviews)
                        .Include(u => u.Orders)
                        .Include(u => u.Books)
                        .Where(u => u.Id == id)
                        .First();

            if (user is null)
            {
                return NotFound();
            }
            else
            {
                if(user.Reviews.Count() > 0)
                {
                    foreach (var rev in user.Reviews)
                    {
                        db.Reviews.Remove(rev);
                    }
                }
                if (user.Orders.Count() > 0)
                {
                    foreach (var ord in user.Orders)
                    {
                        db.Orders.Remove(ord);
                    }
                }
                if (user.Books.Count() > 0)
                {
                    foreach (var book in user.Books)
                    {
                        db.Books.Remove(book);
                    }
                }

                db.ApplicationUsers.Remove(user);
                db.SaveChanges();
                return RedirectToAction("Index");
            }
        }

        [NonAction]
        public IEnumerable<SelectListItem> GetAllRoles()
        {
            var selectList = new List<SelectListItem>();

            var roles = from role in db.Roles
                        select role;

            foreach (var role in roles)
            {
                selectList.Add(new SelectListItem
                {
                    Value = role.Id.ToString(),
                    Text = role.Name.ToString()
                });
            }
            return selectList;
        }
    }
}
