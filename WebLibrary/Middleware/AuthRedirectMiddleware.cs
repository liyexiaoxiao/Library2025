namespace WebLibrary.Middleware
{
    public class AuthRedirectMiddleware(RequestDelegate next)
    {
        private readonly string[] _allow = ["/welcome", "/account/login", "/account/register", "/account/forgotpassword"];

        public async Task InvokeAsync(HttpContext ctx)
        {
            var path = ctx.Request.Path.Value?.ToLower();
            if (!_allow.Any(p => path!.StartsWith(p)) && !ctx.User.Identity!.IsAuthenticated)
            {
                ctx.Response.Redirect("/Welcome");
                return;
            }
            await next(ctx);
        }
    }
}