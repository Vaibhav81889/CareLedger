using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Authentication.Cookies;
using MySql.Data.MySqlClient;
using PRMS;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorPages(o =>
{
    o.Conventions.AuthorizeFolder("/");
    foreach (var p in new[] { "/Index", "/Login", "/Logout", "/Privacy", "/Error", "/Signup" })
        o.Conventions.AllowAnonymousToPage(p);

    foreach (var p in new[] { "/AdminDashboard", "/DoctorRegistration","/Approvals" })
        o.Conventions.AuthorizePage(p, "Admin");
    foreach (var p in new[] { "/DoctorDashboard", "/PatientRegistration", "/ViewPatients",
                              "/BookAppointment", "/GenerateBilling", "/PayBill" })
        o.Conventions.AuthorizePage(p, "Staff");
    o.Conventions.AuthorizePage("/PatientDashboard", "Patient");
});

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(o => { o.LoginPath = "/Login"; o.AccessDeniedPath = "/Login"; });

builder.Services.AddAuthorization(o =>
{
    o.AddPolicy("Admin", p => p.RequireRole("admin"));
    o.AddPolicy("Staff", p => p.RequireRole("admin", "doctor", "employee"));
    o.AddPolicy("Patient", p => p.RequireRole("patient"));
});

builder.Services.AddHealthChecks();
builder.Services.AddTransient(_ =>
    new MySqlConnection(builder.Configuration.GetConnectionString("PRMSConnection")));
builder.Services.AddSingleton(new GeminiClient(Environment.GetEnvironmentVariable("GEMINI_API_KEY")));

if (builder.Environment.IsEnvironment("Docker"))
    builder.Services.AddDataProtection().PersistKeysToFileSystem(new DirectoryInfo("/keys"));

builder.Services.AddScoped(sp => new AgentService(
    sp.GetRequiredService<MySqlConnection>(), Environment.GetEnvironmentVariable("GEMINI_API_KEY")));

var app = builder.Build();

if (!app.Environment.IsDevelopment()) app.UseExceptionHandler("/Error");
if (!app.Environment.IsEnvironment("Docker")) app.UseHttpsRedirection();

app.UseStaticFiles();
app.Use(async (ctx, next) =>
{
    ctx.Response.Headers.CacheControl = "no-store";
    await next();
});
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

app.MapRazorPages();
app.MapHealthChecks("/health");

app.MapPost("/api/ask", async (AskRequest req, MySqlConnection db, GeminiClient ai) =>
{
    string[] formats = { "dd-MM-yyyy", "d-M-yyyy", "dd/MM/yyyy", "d/M/yyyy", "yyyy-MM-dd" };
    if (!DateTime.TryParseExact(req.Date?.Trim(), formats,
            System.Globalization.CultureInfo.InvariantCulture,
            System.Globalization.DateTimeStyles.None, out var day))
        return Results.Ok(new { answer = "Please type the date as DD-MM-YYYY." });

    if (string.IsNullOrWhiteSpace(req.Question) || req.Question.Length > 300)
        return Results.Ok(new { answer = "Please ask a question of up to 300 characters." });

    var data = await ScheduleData.ReadAsync(db, day);
    return Results.Ok(new { answer = await ai.AskAsync(req.Question, data) });
}).RequireAuthorization("Staff");

app.MapPost("/api/report-ask", async (ReportQuestion req, HttpContext ctx, MySqlConnection db, GeminiClient ai) =>
{
    if (string.IsNullOrWhiteSpace(req.Question) || req.Question.Length > 300)
        return Results.Ok(new { answer = "Please ask a question of up to 300 characters." });

    try
    {
        await db.OpenAsync();
        var cmd = new MySqlCommand(
            @"SELECT r.report_type, r.report_date, r.content, p.first_name, p.last_name
              FROM tblReport r
              JOIN tblPatient p ON p.patient_id = r.patient_id
              JOIN tblUser u ON u.user_id = p.user_id
              WHERE u.username = @u ORDER BY r.report_date DESC LIMIT 3", db);
        cmd.Parameters.AddWithValue("@u", ctx.User.Identity!.Name);

        var reports = new System.Text.StringBuilder();
        using (var r = cmd.ExecuteReader())
            while (r.Read())
            {
                var text = r.GetString(2);
                foreach (var name in new[] { r.GetString(3), r.GetString(4) })
                    if (name.Length > 1)
                        text = text.Replace(name, "[name]", StringComparison.OrdinalIgnoreCase);
                reports.AppendLine($"{r.GetString(0)} on {r.GetDateTime(1):dd-MM-yyyy}: {text}");
            }

        if (reports.Length == 0)
            return Results.Ok(new { answer = "You have no reports yet." });

        return Results.Ok(new { answer = await ai.AskReportAsync(req.Question, reports.ToString()) });
    }
    catch (Exception ex)
    {
        app.Logger.LogError(ex, "Report question failed");
        return Results.Ok(new { answer = "Something went wrong. Please try again." });
    }
}).RequireAuthorization("Patient");
app.Run();

record AskRequest(string? Date, string? Question);
record ReportQuestion(string? Question);