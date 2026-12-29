using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using MySql.Data.MySqlClient;

namespace PRMS.Pages
{
    [Authorize(Roles = "admin,doctor")]
    public class AgentModel : PageModel
    {
        private readonly MySqlConnection _db;
        private readonly AgentService _agent;
        public string Answer { get; set; } = "";
        public List<(int Id, int Patient, DateTime Due, string Note)> Pending { get; } = new();

        public AgentModel(MySqlConnection db, AgentService agent)
        {
            _db = db;
            _agent = agent;
        }

        public async Task OnGetAsync() => await LoadAsync();

        public async Task OnPostAskAsync(string question)
        {
            try { Answer = await _agent.RunAsync(question, User.Identity!.Name!); }
            catch (Exception ex)
            {
                Console.WriteLine(ex.Message);
                Answer = "Something went wrong. Please try again.";
            }
            await LoadAsync();
        }

        public async Task<IActionResult> OnPostDecideAsync(int id, bool approve)
        {
            await _db.OpenAsync();
            var cmd = new MySqlCommand(
                "UPDATE tblReminder SET status=@s, decided_by=@u WHERE reminder_id=@id AND status='pending'", _db);
            cmd.Parameters.AddWithValue("@s", approve ? "approved" : "rejected");
            cmd.Parameters.AddWithValue("@u", User.Identity!.Name);
            cmd.Parameters.AddWithValue("@id", id);
            cmd.ExecuteNonQuery();
            return RedirectToPage();
        }

        private async Task LoadAsync()
        {
            if (_db.State != System.Data.ConnectionState.Open) await _db.OpenAsync();
            using var r = new MySqlCommand(
                "SELECT reminder_id,patient_id,due_date,note FROM tblReminder WHERE status='pending'", _db).ExecuteReader();
            while (r.Read()) Pending.Add((r.GetInt32(0), r.GetInt32(1), r.GetDateTime(2), r.GetString(3)));
        }
    }
}