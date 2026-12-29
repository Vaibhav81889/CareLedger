
CREATE TABLE IF NOT EXISTS tblReport (
    report_id INT AUTO_INCREMENT PRIMARY KEY,
    patient_id INT NOT NULL,
    report_type VARCHAR(100) NOT NULL,
    report_date DATE NOT NULL,
    content TEXT NOT NULL,
    created_by VARCHAR(80) NOT NULL,
    FOREIGN KEY (patient_id) REFERENCES tblPatient(patient_id)
);