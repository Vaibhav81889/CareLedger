using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using MySql.Data.MySqlClient;
using System.Security.Claims;

namespace PRMS.Pages
{
    public class LoginModel : PageModel
    {
        private readonly MySqlConnection _db;
        private readonly ILogger<LoginModel> _logger;
        public string ErrorMessage { get; set; } = "";

        public LoginModel(MySqlConnection db, ILogger<LoginModel> logger)
        {
            _db = db;
            _logger = logger;
        }

        public static string? HomeFor(string? role) => role switch
        {
            "admin" => "/AdminDashboard",
            "doctor" => "/DoctorDashboard",
            "employee" => "/PatientRegistration",
            "patient" => "/PatientDashboard",
            _ => null
        };

        public IActionResult OnGet() =>
            HomeFor(User.FindFirstValue(ClaimTypes.Role)) is string page
                ? RedirectToPage(page)
                : Redirect("/Index?login=true");

        public async Task<IActionResult> OnPostAsync(string username, string password)
        {
            try
            {
                await _db.OpenAsync();
               int id = 0;
               string role = "", hash = "";
               bool active = false;

               using (var cmd = new MySqlCommand(
                   "SELECT user_id, role, password_hash, is_active FROM tblUser WHERE username=@u", _db))
               {
                   cmd.Parameters.AddWithValue("@u", username);
                   using var r = cmd.ExecuteReader();
                   if (r.Read())
                   {
                      id = r.GetInt32(0);
                      role = r.GetString(1);
                      hash = r.GetString(2);
                      active = r.GetBoolean(3);
                    }
                }

                bool hashed = hash.StartsWith("$2");
                bool valid = id != 0 && (hashed ? BCrypt.Net.BCrypt.Verify(password, hash) : hash == password);
                if (!valid) return Fail("Invalid username or password.");
                if (!active) return Fail(role is "doctor" or "employee"
                   ? "Your account is waiting for admin approval."
                   : "Your account is disabled.");

                if (!hashed)
                {
                    using var upd = new MySqlCommand("UPDATE tblUser SET password_hash=@h WHERE user_id=@id", _db);
                    upd.Parameters.AddWithValue("@h", BCrypt.Net.BCrypt.HashPassword(password));
                    upd.Parameters.AddWithValue("@id", id);
                    upd.ExecuteNonQuery();
                }

                if (HomeFor(role) is not string page) return Fail("This role has no dashboard yet.");

                var identity = new ClaimsIdentity(new[]
                {
                    new Claim(ClaimTypes.Name, username),
                    new Claim(ClaimTypes.Role, role)
                }, CookieAuthenticationDefaults.AuthenticationScheme);

                await HttpContext.SignInAsync(new ClaimsPrincipal(identity),
                    new AuthenticationProperties
                    {
                        IsPersistent = true,
                        ExpiresUtc = DateTimeOffset.UtcNow.AddDays(30)
                    });

                return RedirectToPage(page);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Login error");
                return Fail("Something went wrong. Please try again.");
            }
            finally
            {
                await _db.CloseAsync();
            }
        }

        private IActionResult Fail(string message)
        {
            TempData["LoginError"] = message;
            return Redirect("/Index?login=true");
        }
    }
}