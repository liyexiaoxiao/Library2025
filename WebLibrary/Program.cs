using Microsoft.AspNetCore.Authentication.Cookies;

var builder = WebApplication.CreateBuilder(args);

// 1. 基础服务
builder.Services.AddRazorPages();

// 2. Cookie 认证
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
       .AddCookie(options =>
       {
           options.LoginPath = "/Account/Login";
           options.LoginPath = "/Welcome";   
       });
// 3. 后台更新借阅状态
builder.Services.AddScoped<WebLibrary.Services.BorrowService>();
builder.Services.AddHostedService<WebLibrary.Services.BorrowStatusUpdateService>();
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

// 4. 根路径 → 欢迎页
app.MapGet("/", () => Results.Redirect("/Welcome"));

app.Run();