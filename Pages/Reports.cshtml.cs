using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using MySql.Data.MySqlClient;

namespace PRMS.Pages
{
    [Authorize(Roles = "admin,doctor")]
    public class ReportsModel : PageModel
    {
        private readonly MySqlConnection _db;
        private readonly ILogger<ReportsModel> _logger;
        public List<(int Id, string Patient, string Type, DateTime Date, string Content, string By)> Items { get; } = new();

        public ReportsModel(MySqlConnection db, ILogger<ReportsModel> logger)
        {
            _db = db;
            _logger = logger;
        }

        public async Task OnGetAsync()
        {
            await _db.OpenAsync();
            using var r = new MySqlCommand(
                @"SELECT r.report_id, CONCAT(p.first_name,' ',p.last_name,' (P-',p.patient_id,')'),
                         r.report_type, r.report_date, r.content, r.created_by
                  FROM tblReport r JOIN tblPatient p ON p.patient_id = r.patient_id
                  ORDER BY r.report_date DESC", _db).ExecuteReader();
            while (r.Read())
                Items.Add((r.GetInt32(0), r.GetString(1), r.GetString(2), r.GetDateTime(3), r.GetString(4), r.GetString(5)));
        }

        public async Task<IActionResult> OnPostAsync(int id, string type, DateTime date, string content)
        {
            if (ModelState.IsValid && !string.IsNullOrWhiteSpace(type) && !string.IsNullOrWhiteSpace(content))
            {
                await _db.OpenAsync();
                var cmd = new MySqlCommand(
                    "UPDATE tblReport SET report_type=@t, report_date=@d, content=@c WHERE report_id=@id", _db);
                cmd.Parameters.AddWithValue("@t", type);
                cmd.Parameters.AddWithValue("@d", date);
                cmd.Parameters.AddWithValue("@c", content);
                cmd.Parameters.AddWithValue("@id", id);
                cmd.ExecuteNonQuery();
                _logger.LogInformation("Report {ReportId} edited by {User}", id, User.Identity!.Name);
            }
            return RedirectToPage();
        }
    }
}