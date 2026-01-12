using BookZone.Data;
using BookZone.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using Vereyon.Web;
using BookZone.Services;

namespace BookZone.Controllers
{
    public class BooksController : Controller
    {
        private readonly ApplicationDbContext db;
        private readonly UserManager<ApplicationUser> userManager;
        private readonly IWebHostEnvironment env;
        private readonly RoleManager<IdentityRole> roleManager;
        private readonly IAIService _aiService;

        public BooksController(ApplicationDbContext db, UserManager<ApplicationUser> userManager, IWebHostEnvironment env, RoleManager<IdentityRole> roleManager, IAIService aiService)
        {
            this.db = db;
            this.userManager = userManager;
            this.env = env;
            this.roleManager = roleManager;
            _aiService = aiService;
        }

        [Authorize(Roles = "User,Contributor,Admin")]
        public IActionResult Index()
        {
            var books = db.Books
                .Where(a => a.Approved == true)
                        .Include(b => b.Category)
                        .Include(c => c.AuthorBooks)
                            .ThenInclude(ab => ab.Author)
                        .Include(p => p.Publisher)
                        .OrderBy(b => b.Title);
            ViewBag.Books = books;
            if (TempData.ContainsKey("message"))
            {
                ViewBag.Message = TempData["message"];
                ViewBag.Alert = TempData["messageType"];
            }

            // MOTOR DE CAUTARE

            var search = "";

            if (Convert.ToString(HttpContext.Request.Query["search"]) != null)
            {
                search = Convert.ToString(HttpContext.Request.Query["search"]).Trim(); // eliminam spatiile libere 

                // Cautare in articol (Title si Description)

                List<int> articleIds = db.Books.Where
                                        (
                                         at => at.Title.Contains(search)
                                         || at.Description.Contains(search)
                                        ).Select(a => a.Id).ToList();

                // Cautare in comentarii (Content)
                List<int> articleIdsOfCommentsWithSearchString = db.Reviews
                                        .Where
                                        (
                                         c => c.Content.Contains(search)
                                        ).Select(c => (int)c.BookId).ToList();

                // Se formeaza o singura lista formata din toate id-urile selectate anterior
                List<int> mergedIds = articleIds.Union(articleIdsOfCommentsWithSearchString).ToList();


                // Lista articolelor care contin cuvantul cautat
                // fie in articol -> Title si Content
                // fie in descriere
                books = db.Books
                        .Where(book => mergedIds.Contains(book.Id))
                        .Include(b => b.Category)
                        .Include(b => b.AuthorBooks)
                            .ThenInclude(ab => ab.Author)
                        .Include(b => b.Publisher)
                        .OrderByDescending(b => b.PublishDate);


            }

            ViewBag.SearchString = search;

            // AFISARE PAGINATA

            // Alegem sa afisam 3 articole pe pagina
            int _perPage = 3;

            // Fiind un numar variabil de articole, verificam de fiecare data utilizand 
            // metoda Count()

            int totalItems = books.Count();

            // Se preia pagina curenta din View-ul asociat
            // Numarul paginii este valoarea parametrului page din ruta
            // /Articles/Index?page=valoare

            var currentPage = Convert.ToInt32(HttpContext.Request.Query["page"]);

            // Pentru prima pagina offsetul o sa fie zero
            // Pentru pagina 2 o sa fie 3 
            // Asadar offsetul este egal cu numarul de articole care au fost deja afisate pe paginile anterioare
            var offset = 0;

            // Se calculeaza offsetul in functie de numarul paginii la care suntem

            if (!currentPage.Equals(0))
            {
                offset = (currentPage - 1) * _perPage;
            }

            // Se preiau articolele corespunzatoare pentru fiecare pagina la care ne aflam 
            // in functie de offset
            var paginatedArticles = books.Skip(offset).Take(_perPage);


            // Preluam numarul ultimei pagini
            ViewBag.lastPage = Math.Ceiling((float)totalItems / (float)_perPage);

            // Trimitem articolele cu ajutorul unui ViewBag catre View-ul corespunzator
            ViewBag.Books = paginatedArticles;


            if (search != "")
            {
                ViewBag.PaginationBaseUrl = "/Books/Index/?search=" + search + "&page";
            }
            else
            {
                ViewBag.PaginationBaseUrl = "/Books/Index/?page";
            }


            return View();
        }

        [Authorize(Roles = "Contributor")]
        public IActionResult MyBooks()
        {
            var currentUserId = userManager.GetUserId(User);

            var books = db.Books
                .Where(b => b.UserId == currentUserId && b.Approved == true)
                .Include(b => b.Category)
                .Include(b => b.AuthorBooks)
                    .ThenInclude(ab => ab.Author)
                .Include(b => b.Publisher)
                .OrderByDescending(b => b.PublishDate)
                .ToList();

            if (TempData.ContainsKey("message"))
            {
                ViewBag.Message = TempData["message"];
                ViewBag.Alert = TempData["messageType"];
            }

            ViewBag.SearchString = Convert.ToString(HttpContext.Request.Query["search"])?.Trim() ?? "";

            return View(books);
        }


        [Authorize(Roles = "User,Contributor,Admin")]
        public IActionResult Show(int id)
        {
            Book? book = db.Books
                        .Include(b => b.Category)
                        .Include(c => c.AuthorBooks)
                            .ThenInclude(ab => ab.Author)
                        .Include(p => p.Publisher)
                        .Include(r => r.Reviews)
                            .ThenInclude(rv => rv.User)
                        .FirstOrDefault(b => b.Id == id);
            if (book == null)
            {
                return NotFound();
            }
            if (book.Reviews != null && book.Reviews.Any())
            {
                ViewBag.AverageRating = book.Reviews.Average(r => r.Rating);
            }
            else
            {
                ViewBag.AverageRating = 0;
            }
            SetAccessRights();
            return View(book);
        }

        [HttpPost]
        [Authorize(Roles = "User,Contributor,Admin")]
        public async Task<IActionResult> Show(int id, string question)
        {
            Book? book = db.Books
                .Include(b => b.Category)
                .Include(c => c.AuthorBooks)
                    .ThenInclude(ab => ab.Author)
                .Include(p => p.Publisher)
                .Include(r => r.Reviews)
                    .ThenInclude(rv => rv.User)
                .FirstOrDefault(b => b.Id == id);

            if (book == null)
            {
                return NotFound();
            }

            if (!string.IsNullOrWhiteSpace(question))
            {
                var bookContext = $"""
                Titlu: {book.Title}
                Categoria: {book.Category.Name}
                Reviews: {(book.Reviews != null && book.Reviews.Any() ? string.Join("; ", book.Reviews.Select(r => r.Content)) : "N/A")}
                Descriere: {book.Description}
                Pret: {book.Price}
                Data publicarii: {book.PublishDate:yyyy-MM-dd}
                """;

                var aiResult = await _aiService.AskAsync(bookContext, question);

                if (aiResult.Success)
                {
                    book.Question = question;
                    book.Answer = aiResult.Answer;
                    book.AnswerDate = DateTime.Now;

                    db.SaveChanges();
                }
            }
            if (book.Reviews != null && book.Reviews.Any())
            {
                ViewBag.AverageRating = book.Reviews.Average(r => r.Rating);
            }
            else
            {
                ViewBag.AverageRating = 0;
            }

            SetAccessRights();
            return View(book);
        }


        private void SetAccessRights()
        {
            ViewBag.AfisareButoane = false;

            if (User.IsInRole("Contributor"))
            {
                ViewBag.AfisareButoane = true;

            }
            ViewBag.UserCurent = userManager.GetUserId(User);

            ViewBag.EsteAdmin = User.IsInRole("Admin");


        }

        [Authorize(Roles = "Contributor")]
        public IActionResult New()
        {
            Book book = new Book();

            ViewBag.Categories = new SelectList(db.Categories.OrderBy(c => c.Name), "Id", "Name");

            return View(book);
        }


        [HttpPost]
        [Authorize(Roles = "Contributor")]
        public async Task<IActionResult> New(Book book, IFormFile Image, [FromForm] string AuthorNames, [FromForm] string PublisherName,
            [FromForm] string PublisherEmail)
        {
            book.PublishDate = DateTime.Now;
            book.UserId = userManager.GetUserId(User);
            var sanitizer = new HtmlSanitizer();
            //book.Description = sanitizer.Sanitize(book.Description);
            book.Approved = false;

            if (Image == null || Image.Length == 0)
            {
                ModelState.AddModelError("Image", "Image is required");
            }
            else
            {
                var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".gif", ".mp4", ".mov" };
                var fileExtension = Path.GetExtension(Image.FileName).ToLower();

                if (!allowedExtensions.Contains(fileExtension))
                {
                    ModelState.AddModelError("Image", "Invalid file type");
                }
                else
                {
                    var fileName = Guid.NewGuid() + fileExtension;
                    var storagePath = Path.Combine(env.WebRootPath, "images", fileName);
                    var databaseFileName = "/images/" + fileName;

                    using (var fileStream = new FileStream(storagePath, FileMode.Create))
                    {
                        await Image.CopyToAsync(fileStream);
                    }

                    book.Image = databaseFileName;
                    ModelState.Remove(nameof(book.Image));
                }
            }
            if (!string.IsNullOrWhiteSpace(PublisherName))
            {
                if (string.IsNullOrWhiteSpace(PublisherEmail))
                {
                    ModelState.AddModelError("PublisherEmail", "Publisher email is required");
                }
                else
                {
                    var emailValidator = new EmailAddressAttribute();

                    if (!emailValidator.IsValid(PublisherEmail))
                    {
                        ModelState.AddModelError("PublisherEmail", "Invalid email format");
                    }
                    else
                    {
                        var publisher = db.Publishers.FirstOrDefault(p => p.Name == PublisherName);

                        if (publisher == null)
                        {
                            publisher = new Publisher
                            {
                                Name = PublisherName,
                                Email = PublisherEmail
                            };
                            db.Publishers.Add(publisher);
                            await db.SaveChangesAsync();
                        }

                        book.PublisherId = publisher.Id;
                    }
                }
            }
            if (!ModelState.IsValid)
            {
                ViewBag.Categories = new SelectList(
                    db.Categories.OrderBy(c => c.Name),
                    "Id", "Name");

                return View(book);
            }

            db.Books.Add(book);
            await db.SaveChangesAsync();

            if (!string.IsNullOrWhiteSpace(AuthorNames))
            {
                var names = AuthorNames.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

                foreach (var name in names)
                {
                    var parts = name.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                    if (parts.Length >= 2)
                    {
                        var lastName = parts[0];
                        var firstName = parts[1];

                        var author = db.Authors.FirstOrDefault(a =>
                            a.FirstName == firstName && a.LastName == lastName);

                        if (author != null)
                        {
                            db.AuthorBooks.Add(new AuthorBooks
                            {
                                BookId = book.Id,
                                AuthorId = author.Id
                            });
                        }
                    }
                }

                await db.SaveChangesAsync();
            }

            TempData["message"] = "Cartea a fost trimisă către admin";
            TempData["messageType"] = "success";

            return RedirectToAction("Index");
        }

        [Authorize(Roles = "Contributor")]
        public IActionResult Edit(int id)
        {
            Book? book = db.Books
                .Include(b => b.Publisher)
                .Include(b => b.Category)
                .FirstOrDefault(b => b.Id == id);

            if (book == null)
            {
                TempData["message"] = "Cartea nu a fost găsită.";
                TempData["messageType"] = "danger";
                return RedirectToAction("Index");
            }

            ViewBag.Categories = new SelectList(
                db.Categories.OrderBy(c => c.Name),
                "Id", "Name", book.CategoryId);

            ViewBag.Publishers = new SelectList(
                db.Publishers.OrderBy(p => p.Name),
                "Id", "Name", book.PublisherId);

            return View(book);
        }
        [HttpPost]
        [Authorize(Roles = "Contributor")]
        public IActionResult Edit(int id, Book requestBook, [FromForm] string? PublisherName, [FromForm] string? PublisherEmail)
        {
            Book? book = db.Books
                .Include(b => b.Publisher)
                .FirstOrDefault(b => b.Id == id);

            if (book == null)
            {
                TempData["message"] = "Cartea nu a fost găsită.";
                TempData["messageType"] = "danger";
                return RedirectToAction("Index");
            }

            var currentUserId = userManager.GetUserId(User);
            if (book.UserId != currentUserId)
            {
                TempData["message"] = "Nu aveți permisiunea de a edita această carte.";
                TempData["messageType"] = "danger";
                return RedirectToAction("Index");
            }

            if (!string.IsNullOrWhiteSpace(requestBook.Title))
                book.Title = requestBook.Title;

            if (!string.IsNullOrWhiteSpace(requestBook.Description))
                book.Description = requestBook.Description;

            if (requestBook.CategoryId != 0)
                book.CategoryId = requestBook.CategoryId;

            if (requestBook.Stock != 0)
                book.Stock = requestBook.Stock;

            if (requestBook.Price != 0)
                book.Price = requestBook.Price;

            if (!string.IsNullOrWhiteSpace(PublisherName))
            {
                var publisher = db.Publishers
                    .FirstOrDefault(p => p.Name == PublisherName);

                if (publisher == null && !string.IsNullOrWhiteSpace(PublisherEmail))
                {
                    publisher = new Publisher
                    {
                        Name = PublisherName,
                        Email = PublisherEmail
                    };

                    db.Publishers.Add(publisher);
                    db.SaveChanges();
                }

                if (publisher != null)
                    book.PublisherId = publisher.Id;
            }
            else if (requestBook.PublisherId != 0)
            {
                book.PublisherId = requestBook.PublisherId;
            }

            db.SaveChanges();

            TempData["message"] = "Cartea a fost actualizată cu succes.";
            TempData["messageType"] = "success";

            return RedirectToAction("Index");
        }



        [HttpPost]
        [Authorize(Roles = "Contributor,Admin")]
        public IActionResult Delete(int id)
        {
            Book? book = db.Books.Find(id);
            if (book == null)
            {
                TempData["message"] = "Cartea nu a fost găsită.";
                TempData["messageType"] = "danger";
                return RedirectToAction("Index");
            }
            try
            {
                db.Reviews.RemoveRange(book.Reviews);
                db.AuthorBooks.RemoveRange(book.AuthorBooks);
                db.Books.Remove(book);
                db.SaveChanges();
                TempData["message"] = "Cartea a fost ștearsă cu succes.";
                TempData["messageType"] = "success";
            }
            catch (Exception e)
            {
                TempData["message"] = "A apărut o eroare la ștergerea cărții: " + e.Message;
                TempData["messageType"] = "danger";
            }
            return RedirectToAction("Index");
        }

        [HttpPost]
        [Authorize(Roles = "User,Contributor,Admin")]
        public async Task<IActionResult> AddToOrder(int bookId)
        {
            var userId = userManager.GetUserId(User);
            var book = await db.Books.FindAsync(bookId);

            if (book == null || book.Stock == 0)
            {
                return RedirectToAction("Index");
            }

            var currentOrder = await db.Orders
                .Include(o => o.OrderBooks)
                .FirstOrDefaultAsync(o => o.UserId == userId && o.Status == false);
            //Daca n avem comanda
            if (currentOrder == null)
            {
                currentOrder = new Order
                {
                    UserId = userId,
                    Date = DateTime.Now,
                    Address = "Not set",
                    Status = false,
                    TotalAmount = 0
                };

                db.Orders.Add(currentOrder);
                await db.SaveChangesAsync();

                var orderBook = new OrderBooks
                {
                    BookId = book.Id,
                    OrderId = currentOrder.Id,
                    Quantity = 1
                };

                db.OrderBooks.Add(orderBook);
            }
            else
            {
                //Cautam daca avem deja cartea in comanda
                var orderBook = currentOrder.OrderBooks.FirstOrDefault(o => o.BookId == bookId);

                //Daca nu avem cartea in comanda o adaugam
                if (orderBook == null)
                {
                    orderBook = new OrderBooks
                    {
                        BookId = book.Id,
                        OrderId = currentOrder.Id,
                        Quantity = 1
                    };

                    db.OrderBooks.Add(orderBook);
                }
                //Marim cantitatea
                else
                {
                    orderBook.Quantity += 1;
                }
            }

            currentOrder.TotalAmount += book.Price;
            await db.SaveChangesAsync();

            return RedirectToAction("Index", "Books");
        }

        [Authorize(Roles = "Admin,Contributor")]
        public IActionResult Requests()
        {
            var pendingBooks = db.Books
                .Where(b => b.Seen == false)
                .Include(b => b.Category)
                .Include(b => b.User)
                .OrderByDescending(b => b.PublishDate)
                .ToList();

            return View(pendingBooks);
        }

        [HttpPost]
        [Authorize(Roles = "Admin")]
        public IActionResult Approve(int id)
        {
            var book = db.Books.Find(id);
            if (book == null) return NotFound();

            book.Approved = true;
            book.Seen = true;
            db.SaveChanges();

            return RedirectToAction("Requests");
        }
        [HttpPost]
        [Authorize(Roles = "Admin")]
        public IActionResult Reject(int id)
        {
            var book = db.Books.Find(id);
            if (book == null) return NotFound();

            book.Approved = false;
            book.Seen = true; 
            db.SaveChanges();

            return RedirectToAction("Requests");
        }

        [HttpPost]
        public async Task<IActionResult> AddToWishlist(int bookId)
        {
            var currentUser = await userManager.GetUserAsync(User);
            var currentWishlist = await db.Wishlists
                .Where(w => w.UserId == currentUser.Id)
                .Include(wb => wb.WishlistBooks)
                .FirstOrDefaultAsync();
            if (currentWishlist == null)
            {
                currentWishlist = new Wishlist
                {
                    UserId = currentUser.Id
                };
                db.Wishlists.Add(currentWishlist);
                await db.SaveChangesAsync();
            }
            if (!currentWishlist.WishlistBooks.Any(wb => wb.BookId == bookId))
            {
                var wishlistBook = new WishlistBooks
                {
                    WishlistId = currentWishlist.Id,
                    BookId = bookId
                };
                db.WishlistBooks.Add(wishlistBook);
                await db.SaveChangesAsync();
            }
            return RedirectToAction("Index","Wishlists");
        }


    }
}
