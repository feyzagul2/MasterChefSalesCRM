using MasterChefSalesCRM.Data;
using MasterChefSalesCRM.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace MasterChefSalesCRM.Controllers
{
    public class ProductsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IWebHostEnvironment _environment;

        public ProductsController(
            ApplicationDbContext context,
            IWebHostEnvironment environment)
        {
            _context = context;
            _environment = environment;
        }

        // ÃœRÃœN LÄ°STESÄ°
        public async Task<IActionResult> Index()
        {
            List<Product> products = await _context.Products
                .AsNoTracking()
                .Where(p => p.Source != "WooCommerceArchived")
                .OrderBy(p => p.Name)
                .ToListAsync();

            return View(products);
        }

        // YENÄ° ÃœRÃœN SAYFASI
        [HttpGet]
        public IActionResult Create()
        {
            return View(new Product());
        }

        // YENÄ° ÃœRÃœN KAYDET
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            Product product,
            IFormFile? ProductImage)
        {
            if (!ModelState.IsValid)
            {
                return View(product);
            }

            // FOTOÄRAF VARSA KAYDET
            if (ProductImage != null && ProductImage.Length > 0)
            {
                string[] allowedExtensions =
                {
                    ".jpg",
                    ".jpeg",
                    ".png",
                    ".webp"
                };

                string extension =
                    Path.GetExtension(ProductImage.FileName).ToLowerInvariant();

                if (!allowedExtensions.Contains(extension))
                {
                    ModelState.AddModelError(
                        "",
                        "Sadece JPG, JPEG, PNG veya WEBP fotoÄŸraf yÃ¼kleyebilirsiniz."
                    );

                    return View(product);
                }

                // Maksimum 5 MB
                if (ProductImage.Length > 5 * 1024 * 1024)
                {
                    ModelState.AddModelError(
                        "",
                        "ÃœrÃ¼n fotoÄŸrafÄ± en fazla 5 MB olabilir."
                    );

                    return View(product);
                }

                string uploadsFolder = Path.Combine(
                    _environment.WebRootPath,
                    "uploads",
                    "products"
                );

                Directory.CreateDirectory(uploadsFolder);

                string fileName =
                    $"{Guid.NewGuid():N}{extension}";

                string filePath = Path.Combine(
                    uploadsFolder,
                    fileName
                );

                using (FileStream stream = new FileStream(
                    filePath,
                    FileMode.Create))
                {
                    await ProductImage.CopyToAsync(stream);
                }

                product.ImagePath =
                    $"/uploads/products/{fileName}";
            }

            product.Id = 0;
            product.CreatedAt = DateTime.Now;
            product.UpdatedAt = null;

            _context.Products.Add(product);
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }

        // ÃœRÃœN DÃœZENLEME SAYFASI
        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            Product? product = await _context.Products
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.Id == id);

            if (product == null)
            {
                return NotFound();
            }

            return View(product);
        }

        // ÃœRÃœN DEÄÄ°ÅÄ°KLÄ°KLERÄ°NÄ° KAYDET
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(Product product)
        {
            if (!ModelState.IsValid)
            {
                return View(product);
            }

            Product? existingProduct = await _context.Products
                .FirstOrDefaultAsync(p => p.Id == product.Id);

            if (existingProduct == null)
            {
                return NotFound();
            }

            existingProduct.Name = product.Name;
            existingProduct.ProductCode = product.ProductCode;
            existingProduct.Category = product.Category;
            existingProduct.PackageSize = product.PackageSize;
            existingProduct.UnitsPerCase = product.UnitsPerCase;
            existingProduct.SalePrice = product.SalePrice;
            existingProduct.VatRate = product.VatRate;
            existingProduct.Barcode = product.Barcode;
            existingProduct.IsActive = product.IsActive;
            existingProduct.Notes = product.Notes;
            existingProduct.UpdatedAt = DateTime.Now;

            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }
    }
}

