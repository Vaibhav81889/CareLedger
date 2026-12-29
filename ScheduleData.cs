using MySql.Data.MySqlClient;
using System.Text;

namespace PRMS
{
    public static class ScheduleData
    {
        public static async Task<string> ReadAsync(MySqlConnection db, DateTime day)
        {
            var data = new StringBuilder($"Date: {day:dd-MM-yyyy} ({day.DayOfWeek})\n");
            await db.OpenAsync();

            using (var cmd = new MySqlCommand(
                "SELECT first_name, last_name, specialization, IFNULL(available_days,'not recorded') FROM tblDoctor WHERE is_active=1", db))
            using (var r = cmd.ExecuteReader())
                while (r.Read())
                    data.AppendLine($"Doctor: Dr. {r.GetString(0)} {r.GetString(1)}, {r.GetString(2)}, available days: {r.GetString(3)}");

            using (var cmd = new MySqlCommand(
                @"SELECT d.first_name, d.last_name, a.appointment_time, a.status
                  FROM tblAppointment a JOIN tblDoctor d ON a.doctor_id=d.doctor_id
                  WHERE a.appointment_date=@day ORDER BY a.appointment_time", db))
            {
                cmd.Parameters.AddWithValue("@day", day.Date);
                using var r = cmd.ExecuteReader();
                while (r.Read())
                    data.AppendLine($"Appointment: Dr. {r.GetString(0)} {r.GetString(1)} at {r["appointment_time"]}, {r["status"]}");
            }

            await db.CloseAsync();
            return data.ToString();
        }
    }
}