using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using MySql.Data.MySqlClient;

namespace PRMS.Pages
{
    public class ApprovalsModel : PageModel
    {
        private readonly MySqlConnection _db;
        public List<(int Id, string Name, string Role)> Pending { get; } = new();
        public ApprovalsModel(MySqlConnection db) => _db = db;

        public async Task OnGetAsync()
        {
            await _db.OpenAsync();
            using var r = new MySqlCommand(
                "SELECT user_id,username,role FROM tblUser WHERE is_active=0 AND role IN ('doctor','employee')", _db).ExecuteReader();
            while (r.Read()) Pending.Add((r.GetInt32(0), r.GetString(1), r.GetString(2)));
        }

        public async Task<IActionResult> OnPostAsync(int id, bool approve)
        {
            await _db.OpenAsync();
            var sql = approve ? "UPDATE tblUser SET is_active=1" : "DELETE FROM tblUser";
            var cmd = new MySqlCommand(sql + " WHERE user_id=@id AND is_active=0 AND role IN ('doctor','employee')", _db);
            cmd.Parameters.AddWithValue("@id", id);
            cmd.ExecuteNonQuery();
            return RedirectToPage();
        }
    }
}