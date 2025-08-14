using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace WebLibrary.Pages
{
    public class homeModel : PageModel
    {
        private readonly ILogger<homeModel> _logger;

        public homeModel(ILogger<homeModel> logger)
        {
            _logger = logger;
        }

        public void OnGet()
        {
            ViewData["BodyClass"] = "home-page";
        }
    }
}
