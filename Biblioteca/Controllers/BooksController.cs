using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Biblioteca.Data;
using Biblioteca.Models;

namespace Biblioteca.Controllers;

public class BooksController : Controller
{
    private readonly BibliotecaContext _context;
    private readonly ILogger<BooksController> _logger;

    public BooksController(BibliotecaContext context, ILogger<BooksController> logger)
    {
        _context = context;
        _logger = logger;
    }

    // GET: Books (Keresés + Szűrés + Rendezés + Projekció)
    public async Task<IActionResult> Index(string? search, int? genreId, string? sort)
    {
        var sw = Stopwatch.StartNew();

        var query = _context.Book.AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(b => b.Title.Contains(search) || (b.Author != null && (b.Author.FirstName + " " + b.Author.LastName).Contains(search)));

        if (genreId.HasValue)
            query = query.Where(b => b.GenreID == genreId);

        query = sort switch
        {
            "orders" => query.OrderByDescending(b => b.Orders.Count),
            "author" => query.OrderBy(b => b.Author != null ? b.Author.LastName : ""),
            _ => query.OrderBy(b => b.Title)
        };

        ViewBag.Genres = new SelectList(await _context.Genre.OrderBy(g => g.Name).ToListAsync(), "ID", "Name", genreId);
        ViewBag.Search = search;
        ViewBag.Sort = sort;

        var rows = await query
            .Select(b => new BookRow(
                b.ID,
                b.Title,
                b.Author != null ? b.Author.FirstName + " " + b.Author.LastName : "(gol)",
                b.Orders.Count,
                b.IsFeatured))
            .ToListAsync();

        _logger.LogInformation("Index: {Ms} ms", sw.ElapsedMilliseconds);
        return View(rows);
    }

    // POST: Books/ToggleFeatured/5 (Misiunea 3 egyéni funkció)
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleFeatured(int id)
    {
        var book = await _context.Book.FindAsync(id);
        if (book == null) return NotFound();

        book.IsFeatured = !book.IsFeatured;
        await _context.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    // GET: Books/Details/5
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null) return NotFound();

        var book = await _context.Book
            .Include(b => b.Author)
            .Include(b => b.Genre)
            .FirstOrDefaultAsync(m => m.ID == id);
        if (book == null) return NotFound();

        return View(book);
    }

    // GET: Books/Create
    public IActionResult Create()
    {
        ViewData["AuthorID"] = new SelectList(_context.Author, "ID", "FullName");
        ViewData["GenreID"] = new SelectList(_context.Genre, "ID", "Name");
        return View();
    }

    // POST: Books/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("ID,Title,Year,Price,Description,AuthorID,GenreID")] Book book)
    {
        if (ModelState.IsValid)
        {
            _context.Add(book);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }
        ViewData["AuthorID"] = new SelectList(_context.Author, "ID", "FullName", book.AuthorID);
        ViewData["GenreID"] = new SelectList(_context.Genre, "ID", "Name", book.GenreID);
        return View(book);
    }

    // GET: Books/Edit/5
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null) return NotFound();

        var book = await _context.Book.FindAsync(id);
        if (book == null) return NotFound();

        var vm = new BookEditViewModel
        {
            ID = book.ID,
            Title = book.Title,
            Year = book.Year,
            Price = book.Price,
            Description = book.Description,
            AuthorID = book.AuthorID,
            GenreID = book.GenreID
        };
        ViewData["AuthorID"] = new SelectList(_context.Author, "ID", "FullName", book.AuthorID);
        ViewData["GenreID"] = new SelectList(_context.Genre, "ID", "Name", book.GenreID);
        return View(vm);
    }

    // POST: Books/Edit/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, BookEditViewModel vm)
    {
        if (id != vm.ID) return NotFound();

        if (!ModelState.IsValid)
        {
            ViewData["AuthorID"] = new SelectList(_context.Author, "ID", "FullName", vm.AuthorID);
            ViewData["GenreID"] = new SelectList(_context.Genre, "ID", "Name", vm.GenreID);
            return View(vm);
        }

        var book = await _context.Book.FindAsync(id);
        if (book is null) return NotFound();

        book.Title = vm.Title;
        book.Year = vm.Year;
        book.Price = vm.Price;
        book.Description = vm.Description;
        book.AuthorID = vm.AuthorID;
        book.GenreID = vm.GenreID;

        await _context.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    // GET: Books/Delete/5
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null) return NotFound();

        var book = await _context.Book
            .Include(b => b.Author)
            .Include(b => b.Genre)
            .FirstOrDefaultAsync(m => m.ID == id);
        if (book == null) return NotFound();

        return View(book);
    }

    // POST: Books/Delete/5
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var book = await _context.Book.FindAsync(id);
        if (book != null) _context.Book.Remove(book);

        await _context.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }
}