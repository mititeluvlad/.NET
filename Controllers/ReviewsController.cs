using BookZone.Data;
using BookZone.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BookZone.Controllers
{
    public class ReviewsController : Controller
    {
        private readonly ApplicationDbContext db;
        private readonly UserManager<ApplicationUser> userManager;
        private readonly RoleManager<IdentityRole> roleManager;


        public ReviewsController(ApplicationDbContext db, UserManager<ApplicationUser> userManager, RoleManager<IdentityRole> roleManager)
        {
            this.db = db;
            this.userManager = userManager;
            this.roleManager = roleManager;
        }
        public IActionResult Index()
        {
            if (TempData.ContainsKey("message"))
            {
                ViewBag.message = TempData["message"].ToString();
            }
            var reviews = db.Reviews
                .Include(r => r.User)
                .Include(r => r.Book)
                .OrderByDescending(r => r.Date)
                .ToList();
            ViewBag.reviews = reviews;
            ViewBag.CurrentUserId = userManager.GetUserId(User);
            return View();
        }

        [HttpPost]
        [Authorize(Roles = "User")]
        public IActionResult New(Review review)
        {
            review.Date = DateTime.Now;
            review.UserId = userManager.GetUserId(User);

            if (!ModelState.IsValid)
            {
                return RedirectToAction("Index");
            }

            db.Reviews.Add(review);
            db.SaveChanges();

            return RedirectToAction("Index");
        }


        [HttpPost]
        [Authorize(Roles = "User")]
        public IActionResult Delete(int id)
        {
            Review review = db.Reviews.Find(id);
            if (review == null)
            {
                return NotFound();
            }
            else
            {
                if (review.UserId == userManager.GetUserId(User))
                {
                    db.Reviews.Remove(review);
                    db.SaveChanges();
                    TempData["message"] = "Review-ul a fost sters cu succes!";
                    return RedirectToAction("Index");
                }
                else
                {
                    TempData["message"] = "Nu aveti permisiunea de a sterge review-uri!";
                    TempData["messageType"] = "alert-danger";
                    return RedirectToAction("Index", "Books");
                }
            }
        }

        [Authorize(Roles = "User")]
        public IActionResult Edit(int id)
        {
            Review review = db.Reviews.Find(id);
            if (review == null)
            {
                return NotFound();
            }
            else
            {
                if (review.UserId == userManager.GetUserId(User))
                {
                    return View(review);
                }
                else
                {
                    TempData["message"] = "Nu aveti permisiunea de a edita review-uri!";
                    TempData["messageType"] = "alert-danger";
                    return RedirectToAction("Index", "Books");
                }
            }
        }

        [HttpPost]
        [Authorize(Roles = "User")]
        public IActionResult Edit(int id, Review review)
        {
            Review? rev = db.Reviews.Find(id);
            if (rev == null)
            {
                return NotFound();
            }

            else
            {
                if (rev.UserId == userManager.GetUserId(User))
                {
                    if (ModelState.IsValid)
                    {
                        rev.Content = review.Content;
                        rev.Rating = review.Rating;
                        db.SaveChanges();
                        TempData["message"] = "Review-ul a fost editat cu succes!";
                        return RedirectToAction("Index");
                    }
                    else
                    {
                        return View(review);
                    }
                }
                else
                {
                    TempData["message"] = "Nu aveti permisiunea de a edita review-uri!";
                    TempData["messageType"] = "alert-danger";
                    return RedirectToAction("Index", "Books");
                }
            }
        }
    }
}
