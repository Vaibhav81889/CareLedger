using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;
using MySql.Data.MySqlClient;

namespace PRMS.Pages
{
    [Authorize(Roles = "admin,doctor")]
    public class AddReportModel : PageModel
    {
        private readonly MySqlConnection _db;
        public List<(int Id, string Name)> Patients { get; } = new();
        public string Message { get; set; } = "";
        public AddReportModel(MySqlConnection db) => _db = db;

        public async Task OnGetAsync() => await LoadAsync();

        public async Task OnPostAsync(int patientId, string type, DateTime date, string content)
        {
            await LoadAsync();
            if (!ModelState.IsValid || string.IsNullOrWhiteSpace(type) || string.IsNullOrWhiteSpace(content))
            {
                Message = "Please fill in all fields.";
                return;
            }
            var cmd = new MySqlCommand(
                "INSERT INTO tblReport (patient_id,report_type,report_date,content,created_by) VALUES (@p,@t,@d,@c,@u)", _db);
            cmd.Parameters.AddWithValue("@p", patientId);
            cmd.Parameters.AddWithValue("@t", type);
            cmd.Parameters.AddWithValue("@d", date);
            cmd.Parameters.AddWithValue("@c", content);
            cmd.Parameters.AddWithValue("@u", User.Identity!.Name);
            cmd.ExecuteNonQuery();
            Message = "Report saved.";
        }

        private async Task LoadAsync()
        {
            await _db.OpenAsync();
            using var r = new MySqlCommand(
                "SELECT patient_id, CONCAT(first_name,' ',last_name,' (P-',patient_id,')') FROM tblPatient", _db).ExecuteReader();
            while (r.Read()) Patients.Add((r.GetInt32(0), r.GetString(1)));
        }
    }
}