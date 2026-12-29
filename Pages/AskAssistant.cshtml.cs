using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using MySql.Data.MySqlClient;
using System.Text;

namespace PRMS.Pages
{
    public class AskAssistantModel : PageModel
    {
        private readonly MySqlConnection _connection;
        private readonly GeminiClient _gemini;
        public string Answer { get; set; } = "";
        public string DataShown { get; set; } = "";

        public AskAssistantModel(MySqlConnection connection, GeminiClient gemini)
        {
            _connection = connection;
            _gemini = gemini;
        }

        public void OnGet() { }

        public async Task<IActionResult> OnPostAsync(string question, string? day)
        {
            if (!DateTime.TryParse(day, out var date))
                date = DateTime.Today;

            // Staff and schedule data only. No patient names, IDs, or diagnoses.
            var data = new StringBuilder();
            data.AppendLine($"Date: {date:yyyy-MM-dd}");

            try
            {
                _connection.Open();

                using (var cmd = new MySqlCommand(
                    "SELECT first_name, last_name, specialization, available_days FROM tblDoctor WHERE is_active=1",
                    _connection))
                using (var r = cmd.ExecuteReader())
                {
                    while (r.Read())
                        data.AppendLine($"Doctor: Dr. {r.GetString(0)} {r.GetString(1)}, {r.GetString(2)}, available: {r.GetString(3)}");
                }

                using (var cmd = new MySqlCommand(
                    @"SELECT d.first_name, d.last_name, a.appointment_time, a.type, a.status
                      FROM tblAppointment a JOIN tblDoctor d ON a.doctor_id = d.doctor_id
                      WHERE a.appointment_date = @day ORDER BY a.appointment_time", _connection))
                {
                    cmd.Parameters.AddWithValue("@day", date.Date);
                    using var r = cmd.ExecuteReader();
                    while (r.Read())
                        data.AppendLine($"Booked: Dr. {r.GetString(0)} {r.GetString(1)} at {r.GetTimeSpan(2):hh\\:mm}, {r.GetString(3)}, {r.GetString(4)}");
                }

                _connection.Close();
            }
            catch (Exception)
            {
                if (_connection.State == System.Data.ConnectionState.Open) _connection.Close();
                Answer = "Could not read the schedule right now.";
                return Page();
            }

            DataShown = data.ToString();
            Answer = await _gemini.AskAsync(question, DataShown);
            return Page();
        }
    }
}