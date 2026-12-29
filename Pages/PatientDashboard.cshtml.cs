using Microsoft.AspNetCore.Mvc.RazorPages;
using MySql.Data.MySqlClient;

namespace PRMS.Pages
{
    public class PatientDashboardModel : PageModel
    {
        private readonly MySqlConnection _db;
        public List<(string Type, DateTime Date, string Content)> Reports { get; } = new();
        public PatientDashboardModel(MySqlConnection db) => _db = db;

        public async Task OnGetAsync()
        {
            await _db.OpenAsync();
            // Filtered by the signed-in username, never by an ID from the browser
            var cmd = new MySqlCommand(
                @"SELECT r.report_type, r.report_date, r.content FROM tblReport r
                  JOIN tblPatient p ON p.patient_id = r.patient_id
                  JOIN tblUser u ON u.user_id = p.user_id
                  WHERE u.username = @u ORDER BY r.report_date DESC", _db);
            cmd.Parameters.AddWithValue("@u", User.Identity!.Name);
            using var r = cmd.ExecuteReader();
            while (r.Read()) Reports.Add((r.GetString(0), r.GetDateTime(1), r.GetString(2)));
        }
    }
}