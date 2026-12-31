# CareLedger - Secure Patient Records and Billing

![CI](https://github.com/Vaibhav81889/CareLedger/actions/workflows/ci.yml/badge.svg)

**Live demo:** https://careledger-drab.vercel.app

> Demo project. Do not enter real personal or medical information.

A web application for patient records, appointments, billing and AI-assisted report explanations. It began as my MCA project and was extended with AI features, Docker and CI.

## Features

- Role-based login for admin, doctor, employee and patient
- Patient signup, with admin approval for doctor and employee accounts
- Patient and doctor registration, appointment booking
- Itemised billing and payment recording
- Medical reports, with side-by-side comparison for patients
- BCrypt password hashing

## AI Features (synthetic data only)

- Staff chat for doctor availability and appointments
- Patient chat that explains and summarises the patient's own reports
- Agent that reads reports and drafts follow-up reminders for staff approval
- Agent requests and tool calls are logged

Report text and questions are sent to Google's Gemini API.

## Tech Stack

| Layer | Technology |
|---|---|
| Web | ASP.NET Core 8 (Razor Pages), C# |
| Database | MySQL 8 (local), TiDB Cloud (demo) |
| AI | Google Gemini API |
| Testing | xUnit |
| DevOps | Docker, Docker Compose, GitHub Actions, GHCR |
| Hosting | Vercel (container) |

## Screenshots

| Login | Admin dashboard |
|---|---|
| ![Login](docs/screenshots/login.png) | ![Dashboard](docs/screenshots/dashboard.png) |

| Patient list | Pay bills |
|---|---|
| ![Patients](docs/screenshots/patients.png) | ![Pay bills](docs/screenshots/paybill.png) |

## Run Locally

```bash
copy .env.example .env   # set MYSQL_ROOT_PASSWORD and GEMINI_API_KEY
docker compose up --build
```

Create the first admin (enter your MySQL password when asked):

```bash
docker compose exec db mysql -uroot -p prms -e "INSERT INTO tblUser (username,password_hash,role,is_active) VALUES ('admin','ChooseAPassword1','admin',1)"
```

Open http://localhost:8080. The password is hashed on first login.

## CI/CD

GitHub Actions builds and tests every push, then builds the Docker image. On `main`, the image is published to GitHub Container Registry.

## Database

15 tables.

```mermaid
erDiagram
    tblUser ||--o| tblPatient : "login"
    tblPatient ||--o{ tblAppointment : "books"
    tblDoctor ||--o{ tblAppointment : "attends"
    tblPatient ||--o{ tblBilling : "billed"
    tblBilling ||--o{ tblBillingItem : "contains"
    tblPatient ||--o{ tblReport : "has"
    tblPatient ||--o{ tblReminder : "follow-up"
```

The diagram shows the main relationships.

## Known Limitations

- Every doctor can access every patient's reports.
- Only the agent writes to the audit log.
- Name removal before AI calls is basic, not true anonymisation.
- Payments are recorded only. There is no payment gateway.
- On the demo, you may be signed out after the app has been idle.