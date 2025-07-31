using Microsoft.AspNetCore.Authentication.Cookies;
using Scroll;

// >>> Scroll >>>
using Scroll.Database;
using Scroll.Services;
// <<< Scroll <<<

var builder = WebApplication.CreateBuilder(args);

// 1. 基础服务
builder.Services.AddRazorPages();

// 2. Cookie 认证
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
       .AddCookie(options =>
       {
           options.LoginPath = "/Welcome";   
       });

// 添加服务到容器
builder.Services.AddControllers();

// 注册数据库相关服务
// >>> Scroll >>>
builder.Services.AddScoped<DatabaseContext>();
builder.Services.AddScoped<IScrollDB, ScrollDB>();
builder.Services.AddScoped<ICurated, Curated>();
builder.Services.AddScoped<IPreference, Preference>();
builder.Services.AddScoped<ITop, Top>();
// <<< Scroll <<<

//
builder.Services.AddScoped(provider =>
{
    var configuration = provider.GetService<IConfiguration>();
    return new DatabaseContext(configuration);
});
//builder.Services.AddSingleton(provider =>
//{
//    var configuration = provider.GetService<IConfiguration>();
//    return new DatabaseContext(configuration);
//});

var app = builder.Build();


if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();

app.UseAuthentication();   // 认证
app.UseAuthorization();    // 授权

app.MapRazorPages();
app.MapControllers();      // Attention Here!

// 4. 根路径 → 欢迎页
app.MapGet("/", () => Results.Redirect("/Welcome"));

app.Run();