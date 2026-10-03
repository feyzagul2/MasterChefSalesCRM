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

        // ÜRÜN LİSTESİ
        public async Task<IActionResult> Index()
        {
            List<Product> products = await _context.Products
                .AsNoTracking()
                .OrderBy(p => p.Name)
                .ToListAsync();

            return View(products);
        }

        // YENİ ÜRÜN SAYFASI
        [HttpGet]
        public IActionResult Create()
        {
            return View(new Product());
        }

        // YENİ ÜRÜN KAYDET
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

            // FOTOĞRAF VARSA KAYDET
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
                        "Sadece JPG, JPEG, PNG veya WEBP fotoğraf yükleyebilirsiniz."
                    );

                    return View(product);
                }

                // Maksimum 5 MB
                if (ProductImage.Length > 5 * 1024 * 1024)
                {
                    ModelState.AddModelError(
                        "",
                        "Ürün fotoğrafı en fazla 5 MB olabilir."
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

        // ÜRÜN DÜZENLEME SAYFASI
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

        // ÜRÜN DEĞİŞİKLİKLERİNİ KAYDET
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