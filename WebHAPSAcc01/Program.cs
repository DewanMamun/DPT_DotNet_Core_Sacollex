
// In Program.cs
using Microsoft.Extensions.DependencyInjection;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.FileProviders;

var builder = WebApplication.CreateBuilder(args);

// Register the MenuItemService with the dependency injection system
builder.Services.AddScoped<WebHAPSAcc01.Data.MenuItemService>(sp => new WebHAPSAcc01.Data.MenuItemService(builder.Configuration.GetConnectionString("MyConnectionSting")));

// Add services to the container.
builder.Services.AddControllersWithViews();


builder.Services.AddHttpContextAccessor();
builder.Services.AddSession();


builder.Services.AddRazorPages();
builder.Services.AddControllers();
builder.Services.AddSignalR();


// Add seession

builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(30); // Session timeout
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});


var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();


// 👇 Register external folder E:\Uploads mapped to /uploads
app.UseStaticFiles(new StaticFileOptions
{
	FileProvider = new PhysicalFileProvider(@"E:\HAPSUploads"),
	RequestPath = "/uploads"
});




app.UseRouting();

app.MapDefaultControllerRoute(); // MVC

app.UseSession();  // ✅ Add this before MapControllerRoute

app.UseAuthorization();

app.MapRazorPages();
app.MapControllers();
app.MapHub<WebSacollex.Hubs.CallCenterHub>("/callCenterHub");

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Login}/{id?}");

app.Run();
