
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.FileProviders;

var builder = WebApplication.CreateBuilder(args);

// --------------------------------------------------
// 1. Dependency Injection
// --------------------------------------------------

builder.Services.AddScoped<WebHAPSAcc01.Data.MenuItemService>(sp =>
{
    var connectionString = builder.Configuration
        .GetConnectionString("MyConnectionSting");

    return new WebHAPSAcc01.Data.MenuItemService(connectionString);
});

// --------------------------------------------------
// 2. MVC and Razor Pages
// --------------------------------------------------

builder.Services.AddControllersWithViews();
builder.Services.AddRazorPages();

// --------------------------------------------------
// 3. Blazor Server
// --------------------------------------------------

builder.Services.AddServerSideBlazor();

// --------------------------------------------------
// 4. Session Configuration
// --------------------------------------------------

builder.Services.AddHttpContextAccessor();

builder.Services.AddDistributedMemoryCache();

builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(30);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});

// --------------------------------------------------
// 5. Build Application
// --------------------------------------------------

var app = builder.Build();

// --------------------------------------------------
// 6. Middleware Configuration
// --------------------------------------------------

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();

app.UseStaticFiles();

// External Upload Folder
app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = new PhysicalFileProvider(@"E:\HAPSUploads"),
    RequestPath = "/uploads"
});

app.UseRouting();

app.UseSession();

app.UseAuthorization();

// --------------------------------------------------
// 7. Endpoint Configuration
// --------------------------------------------------

app.MapRazorPages();

app.MapControllers();


// Default MVC Route
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Login}/{id?}");

// Blazor Server Hub
app.MapBlazorHub();

// Call Center SignalR Hub
app.MapHub<WebSacollex.Hubs.CallCenterHub>("/callCenterHub");

// --------------------------------------------------

app.Run();
