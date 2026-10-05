using MasterChefSalesCRM.Data;
using MasterChefSalesCRM.Services;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews();

builder.Services.AddHttpClient<OpenStreetMapBusinessService>(client =>
{
    client.Timeout = TimeSpan.FromSeconds(50);

    client.DefaultRequestHeaders.UserAgent.ParseAdd(
        "MasterChefSalesCRM/1.0");
});

builder.Services.AddHttpClient<WooCommerceService>();
builder.Services.AddScoped<WooCommerceSyncService>();
builder.Services.AddScoped<IdeaSoftCustomerImportService>();
builder.Services.AddScoped<IdeaSoftOrderImportService>();
builder.Services.AddScoped<OsmPbfBusinessImportService>();
builder.Services.AddHostedService<WooCommerceSyncBackgroundService>();

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlite(
        builder.Configuration.GetConnectionString("DefaultConnection")
    )
);

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Dashboard/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Dashboard}/{action=Index}/{id?}");

app.Run();





