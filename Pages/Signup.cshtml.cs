using Microsoft.AspNetCore.Mvc.RazorPages;
using MySql.Data.MySqlClient;

namespace PRMS.Pages
{
    public class SignupModel : PageModel
    {
        private readonly MySqlConnection _db;
        public string Message { get; set; } = "";
        public SignupModel(MySqlConnection db) => _db = db;

        public void OnGet() { }

        public async Task OnPostAsync(string role, string username, string password,
            string? firstName, string? lastName, string? gender, DateTime? dob, string? phone)
        {
            bool patient = role == "patient";
            if ((!patient && role != "doctor" && role != "employee")
                || string.IsNullOrWhiteSpace(username) || (password?.Length ?? 0) < 8
                || (patient && (firstName == null || lastName == null || gender == null || dob == null || phone == null)))
            {
                Message = "Please fill in all fields correctly.";
                return;
            }

            try
            {
                await _db.OpenAsync();
                using var tx = _db.BeginTransaction();
                if (patient)
                {
                     var check = new MySqlCommand(
                         "SELECT COUNT(*) FROM tblPatient WHERE first_name=@f AND date_of_birth=@d AND phone=@ph", _db, tx);
                     check.Parameters.AddWithValue("@f", firstName);
                     check.Parameters.AddWithValue("@d", dob);
                     check.Parameters.AddWithValue("@ph", phone);
                     if (Convert.ToInt32(check.ExecuteScalar()) > 0)
                     {
                         Message = "This patient is already registered. Please contact the hospital.";
                         return;
                     }
                }

                var user = new MySqlCommand(
                    "INSERT INTO tblUser (username,password_hash,role,is_active) VALUES (@u,@p,@r,@a)", _db, tx);
                user.Parameters.AddWithValue("@u", username.Trim());
                user.Parameters.AddWithValue("@p", BCrypt.Net.BCrypt.HashPassword(password));
                user.Parameters.AddWithValue("@r", role);
                user.Parameters.AddWithValue("@a", patient);
                user.ExecuteNonQuery();

                if (patient)
                {
                    var p = new MySqlCommand(
                        @"INSERT INTO tblPatient (user_id,first_name,last_name,gender,date_of_birth,phone)
                          VALUES (@id,@f,@l,@g,@d,@ph)", _db, tx);
                    p.Parameters.AddWithValue("@id", user.LastInsertedId);
                    p.Parameters.AddWithValue("@f", firstName);
                    p.Parameters.AddWithValue("@l", lastName);
                    p.Parameters.AddWithValue("@g", gender);
                    p.Parameters.AddWithValue("@d", dob);
                    p.Parameters.AddWithValue("@ph", phone);
                    p.ExecuteNonQuery();
                }

                tx.Commit();
                Message = patient ? "Account created. You can log in now."
                                  : "Account created. Wait for admin approval.";
            }
            catch (MySqlException ex) when (ex.Number == 1062)
            {
                Message = "That username is already taken.";
            }
        }
    }
}