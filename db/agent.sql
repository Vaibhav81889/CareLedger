
CREATE TABLE IF NOT EXISTS tblReminder (
    reminder_id INT AUTO_INCREMENT PRIMARY KEY,
    patient_id INT NOT NULL,
    due_date DATE NOT NULL,
    note VARCHAR(200) NOT NULL,
    status ENUM('pending','approved','rejected') DEFAULT 'pending',
    created_by VARCHAR(80) NOT NULL,
    decided_by VARCHAR(80) NULL,
    FOREIGN KEY (patient_id) REFERENCES tblPatient(patient_id)
);
CREATE TABLE IF NOT EXISTS tblAgentLog (
    log_id INT AUTO_INCREMENT PRIMARY KEY,
    username VARCHAR(80) NOT NULL,
    action VARCHAR(50) NOT NULL,
    details TEXT,
    created_at DATETIME DEFAULT CURRENT_TIMESTAMP
);