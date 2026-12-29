using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Security.Claims;

namespace PRMS.Pages
{
    public class IndexModel : PageModel
    {
        public IActionResult OnGet() =>
            LoginModel.HomeFor(User.FindFirstValue(ClaimTypes.Role)) is string page
                ? RedirectToPage(page)
                : Page();
    }
}
