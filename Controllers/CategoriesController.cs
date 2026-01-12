using BookZone.Data;
using BookZone.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BookZone.Controllers
{
    public class CategoriesController : Controller
    {
        private readonly ApplicationDbContext db;
        private readonly UserManager<ApplicationUser> userManager;
        private readonly RoleManager<IdentityRole> roleManager;

        public CategoriesController(ApplicationDbContext context, UserManager<ApplicationUser> userManager, RoleManager<IdentityRole> roleManager)
        {
            db = context;
            this.userManager = userManager;
            this.roleManager = roleManager;
        }
        public ActionResult Index()
        {
            if (TempData.ContainsKey("message"))
            {
                ViewBag.message = TempData["message"].ToString();
            }

            var categories = from Category in db.Categories
                             orderby Category.Name 
                             select Category;

            ViewBag.categories = categories.ToList();

            return View();
        }

        public ActionResult Show(int id)
        {
            Category? category = db.Categories
                .Include(c => c.Books.Where(a => a.Approved == true))
                    .ThenInclude(b => b.AuthorBooks)
                        .ThenInclude(ab => ab.Author)
                    .Include(b => b.Books)
                        .ThenInclude(b => b.Publisher)
                .FirstOrDefault(c => c.Id == id);

            if (category == null)
                return NotFound();

            return View(category);
        }

        [Authorize(Roles = "Admin")]
        public ActionResult New()
        {
            return View();
        }

        [Authorize(Roles = "Admin")]
        [HttpPost]
        public ActionResult New(Category category)
        {
            if(ModelState.IsValid == false)
            {
                return View(category);
            }
            else
            {
                try
                {
                    db.Categories.Add(category);
                    db.SaveChanges();
                    TempData["message"] = "Categoria a fost adaugata cu succes";
                    return RedirectToAction("Index");
                }
                catch (Exception e)
                {
                    return View(category);
                }
            }
                
        }
        [Authorize(Roles = "Admin")]
        public ActionResult Edit(int id)
        {
            Category category = db.Categories.Find(id);
            return View(category);
        }

        [HttpPost]
        public ActionResult Edit(int id, Category requestCategory)
        {
            if(ModelState.IsValid == false)
            {
                return View(requestCategory);
            }
            else
            {
                Category category = db.Categories.Find(id);
                try
                {
                    category.Name = requestCategory.Name;
                    db.SaveChanges();
                    TempData["message"] = "Categoria a fost modificata cu suuces";
                    return RedirectToAction("Index");
                }
                catch (Exception e)
                {
                    return View(category);
                }
            }
        }

        [Authorize(Roles = "Admin")]
        [HttpPost] 
        public ActionResult Delete(int id) 
        {
            if(ModelState.IsValid == false)
            {
                return View();
            }
            else
            {
                Category? category = db.Categories.Find(id);
                if (category == null)
                {
                    return NotFound();
                }
                else
                {
                    db.Remove(category);
                    db.SaveChanges();
                    TempData["message"] = "Categoria a fost stearsa cu succes";
                    return RedirectToAction("Index");
                }
            }
        }
    }
}
