using System;                         // Base .NET types (DateTime, etc.)
using System.Collections.Generic;     // Generic collections (List<>)
using System.Data;                    // For Data-related types
using System.Data.Entity;             // Entity Framework (Include, DbContext, etc.)
using System.Linq;                    // LINQ (Where, FirstOrDefault, etc.)
using System.Net;                     // HTTP status codes (BadRequest, etc.)
using System.Web;                     // ASP.NET core web classes (HttpContext, Session, etc.)
using System.Web.Mvc;                 // MVC framework (Controller, ActionResult, View, etc.)
using System.Web.Security;            // (Not really used here, but for auth usually)
using System.Security.Cryptography;   // Cryptography (SHA256)
using System.Text;                    // StringBuilder, text encoding
using B_B_CLINICAL.Models;            // Your EF models (Medecin, Patient, RendezVous, etc.)

namespace B_B_CLINICAL.Controllers
{
    // Controller that manages all actions related to doctors (Medecins)
    public class MedecinsController : Controller
    {
        // Entity Framework DbContext to access the database
        private ManagementEntities2 db = new ManagementEntities2();

        // Helper method to hash passwords using SHA256
        // ATTENTION: simple implementation, not secure enough for real production
        private string HashPassword(string password)
        {
            // Create a SHA256 object in a using block (auto-dispose)
            using (SHA256 sha256Hash = SHA256.Create())
            {
                // Convert the password string into bytes and compute its hash
                byte[] bytes = sha256Hash.ComputeHash(Encoding.UTF8.GetBytes(password));

                // Use StringBuilder to build the hexadecimal string
                StringBuilder builder = new StringBuilder();
                for (int i = 0; i < bytes.Length; i++)
                {
                    // Convert each byte to a 2-digit hex string (x2)
                    builder.Append(bytes[i].ToString("x2"));
                }
                // Return the full hashed password as a string
                return builder.ToString();
            }
        }

        // GET: Medecins/Login
        // Show the login form for doctors
        public ActionResult Login()
        {
            // If a doctor is already logged in (DoctorId in Session), redirect to dashboard
            if (Session["DoctorId"] != null)
            {
                return RedirectToAction("Dashboard");
            }
            // Otherwise, show the login view
            return View();
        }

        // POST: Medecins/Login
        // Handle form submission when doctor tries to login
        [HttpPost]
        [ValidateAntiForgeryToken]   // Protects against CSRF attacks
        public ActionResult Login(string Email, string Password)
        {
            // Basic validation: both email and password must be provided
            if (string.IsNullOrEmpty(Email) || string.IsNullOrEmpty(Password))
            {
                ViewBag.ErrorMessage = "Please enter both email and password.";
                return View();
            }

            // TEST / BACKDOOR CREDENTIALS
            // If the user logs in with these hard-coded credentials, bypass DB check
            if (Email.Equals("administrateur@gmail.com", StringComparison.OrdinalIgnoreCase) && Password == "Admin")
            {
                // Try to find a default doctor in database
                var defaultMedecin = db.Medecins.FirstOrDefault();
                if (defaultMedecin != null)
                {
                    // Load associated Personnel record (name, etc.)
                    var personnel = db.Personnels.Find(defaultMedecin.IdPersonnel);
                    if (personnel != null)
                    {
                        // Store doctor data in Session
                        Session["DoctorId"] = defaultMedecin.IdPersonnel;
                        Session["DoctorName"] = $"{personnel.Prenom} {personnel.Nom}";
                        Session["DoctorSpecialty"] = defaultMedecin.Specialite ?? "General Dentistry";
                    }
                    else
                    {
                        // Fallback if Personnel is missing
                        Session["DoctorId"] = defaultMedecin.IdPersonnel;
                        Session["DoctorName"] = "Test Doctor";
                        Session["DoctorSpecialty"] = defaultMedecin.Specialite ?? "General Dentistry";
                    }
                }
                else
                {
                    // If no doctor exists in DB, use hard-coded default
                    Session["DoctorId"] = 1;
                    Session["DoctorName"] = "Test Doctor";
                    Session["DoctorSpecialty"] = "General Dentistry";
                }
                // Redirect to the dashboard after login
                return RedirectToAction("Dashboard");
            }

            // NORMAL LOGIN FLOW
            // Hash the password entered by the user
            string hashedPassword = HashPassword(Password);

            // Find the Personnel record with this email and type "Medecin"
            var personnelRecord = db.Personnels.FirstOrDefault(p => p.Email == Email && p.TypeUtilisateur == "Medecin");
            
            if (personnelRecord != null)
            {
                // Check password: either it matches the stored hash or no hash stored yet
                if (personnelRecord.PasswordHash == hashedPassword || string.IsNullOrEmpty(personnelRecord.PasswordHash))
                {
                    // Get the related Medecin record via IdPersonnel
                    var medecin = db.Medecins.FirstOrDefault(m => m.IdPersonnel == personnelRecord.IdPersonnel);
                    if (medecin != null)
                    {
                        // Store doctor info in Session and redirect
                        Session["DoctorId"] = medecin.IdPersonnel;
                        Session["DoctorName"] = $"{personnelRecord.Prenom} {personnelRecord.Nom}";
                        Session["DoctorSpecialty"] = medecin.Specialite;
                        return RedirectToAction("Dashboard");
                    }
                }
            }

            // If we reach here: invalid email or password
            ViewBag.ErrorMessage = "Invalid email or password.";
            return View();
        }

        // GET: Medecins/Logout
        // Logs the doctor out by clearing the Session
        public ActionResult Logout()
        {
            Session.Clear();                  // Remove all session data
            return RedirectToAction("Login"); // Back to login page
        }

        // GET: Medecins/Dashboard
        // Main dashboard for the doctor: shows stats, today's appointments, etc.
        public ActionResult Dashboard()
        {
            // Get doctor ID from session or use default
            int doctorId;
            if (Session["DoctorId"] != null)
            {
                // Session already has DoctorId
                doctorId = (int)Session["DoctorId"];
            }
            else
            {
                // No session: pick first doctor in DB or fallback to ID = 1
                var defaultMedecin = db.Medecins.FirstOrDefault();
                doctorId = defaultMedecin?.IdPersonnel ?? 1;
                
                // Also set session for UI display
                if (defaultMedecin != null)
                {
                    var personnel = db.Personnels.Find(defaultMedecin.IdPersonnel);
                    Session["DoctorId"] = defaultMedecin.IdPersonnel;
                    Session["DoctorName"] = personnel != null ? $"{personnel.Prenom} {personnel.Nom}" : "Doctor";
                    Session["DoctorSpecialty"] = defaultMedecin.Specialite ?? "General Dentistry";
                }
                else
                {
                    Session["DoctorId"] = 1;
                    Session["DoctorName"] = "Doctor";
                    Session["DoctorSpecialty"] = "General Dentistry";
                }
            }

            // Define time range for "today"
            var today = DateTime.Today;          // e.g. 2025-11-16 00:00
            var tomorrow = today.AddDays(1);     // 2025-11-17 00:00

            // Get today's appointments for this doctor, including patients
            var todayAppointments = db.RendezVous
                .Where(r => r.MedecinId == doctorId &&
                            r.DateHeure >= today &&
                            r.DateHeure < tomorrow)
                .Include(r => r.Patient)         // Eager-load Patient navigation property
                .OrderBy(r => r.DateHeure)       // Sort by appointment time
                .ToList();
            
            // Pass them to the view
            ViewBag.TodayAppointments = todayAppointments;

            // Total number of distinct patients seen by this doctor
            var totalPatients = db.RendezVous
                .Where(r => r.MedecinId == doctorId)
                .Select(r => r.PatientId)
                .Distinct()
                .Count();

            // Total number of appointments for this doctor
            var totalAppointments = db.RendezVous
                .Where(r => r.MedecinId == doctorId)
                .Count();

            // Number of upcoming (future) appointments that are not cancelled
            var upcomingAppointments = db.RendezVous
                .Where(r => r.MedecinId == doctorId && 
                           r.DateHeure >= DateTime.Now && 
                           r.Statut != "Annulé")
                .Count();

            // Put stats into ViewBag for display
            ViewBag.TodayAppointments = todayAppointments;
            ViewBag.TotalPatients = totalPatients;
            ViewBag.TotalAppointments = totalAppointments;
            ViewBag.UpcomingAppointments = upcomingAppointments;

            return View();
        }

        // GET: Medecins/Patients
        // List all patients who have had appointments with this doctor
        public ActionResult Patients()
        {
            // Determine current doctor
            int doctorId;
            if (Session["DoctorId"] != null)
            {
                doctorId = (int)Session["DoctorId"];
            }
            else
            {
                var defaultMedecin = db.Medecins.FirstOrDefault();
                doctorId = defaultMedecin?.IdPersonnel ?? 1;
            }
            
            // Get IDs of patients that had at least one appointment with this doctor
            var patientIds = db.RendezVous
                .Where(r => r.MedecinId == doctorId)
                .Select(r => r.PatientId)
                .Distinct()
                .ToList();

            // Load patient records for these IDs and order alphabetically
            var patients = db.Patients
                .Where(p => patientIds.Contains(p.IdPatient))
                .OrderBy(p => p.Nom)
                .ThenBy(p => p.Prenom)
                .ToList();

            return View(patients);
        }

        // GET: Medecins/Appointments
        // Shows today's appointments for the doctor
        public ActionResult Appointments()
        {
            // Determine doctor ID
            int doctorId;
            if (Session["DoctorId"] != null)
            {
                doctorId = (int)Session["DoctorId"];
            }
            else
            {
                var defaultMedecin = db.Medecins.FirstOrDefault();
                doctorId = defaultMedecin?.IdPersonnel ?? 1;
            }

            var today = DateTime.Today;
            var tomorrow = today.AddDays(1);

            // Query today's appointments with patient info
            var appointments = db.RendezVous
                .Where(r => r.MedecinId == doctorId && 
                           r.DateHeure >= today && 
                           r.DateHeure < tomorrow)
                .Include(r => r.Patient)
                .OrderBy(r => r.DateHeure)
                .ToList();

            return View(appointments);
        }

        // GET: Medecins/CreatePrescription
        // Page to create a new prescription for a patient
        public ActionResult CreatePrescription(int? patientId, int? rendezVousId)
        {
            // Get doctor ID from session or default
            int doctorId;
            if (Session["DoctorId"] != null)
            {
                doctorId = (int)Session["DoctorId"];
            }
            else
            {
                var defaultMedecin = db.Medecins.FirstOrDefault();
                doctorId = defaultMedecin?.IdPersonnel ?? 1;
            }

            // If a patient ID is provided, load that patient
            Patient patient = null;
            if (patientId.HasValue)
            {
                patient = db.Patients.Find(patientId.Value);
            }

            // Get consultations for this doctor, with rendezvous and patient data
            var consultations = db.Consultations
                .Where(c => c.MedecinId == doctorId)
                .Include(c => c.RendezVou)
                .Include(c => c.RendezVou.Patient)
                .ToList();

            // If a patient is specified, filter consultations by that patient
            if (patientId.HasValue)
            {
                consultations = consultations
                    .Where(c => c.RendezVou.PatientId == patientId.Value)
                    .ToList();
            }

            // If a rendezvous is provided, try to find or create a consultation for it
            Consultation consultation = null;
            if (rendezVousId.HasValue)
            {
                // Check if consultation already exists
                consultation = consultations.FirstOrDefault(c => c.RendezVousId == rendezVousId.Value);
                
                if (consultation == null)
                {
                    // Load the rendezvous + patient
                    var rendezVous = db.RendezVous
                        .Include(r => r.Patient)
                        .FirstOrDefault(r => r.IdRDV == rendezVousId.Value && r.MedecinId == doctorId);

                    if (rendezVous != null)
                    {
                        // Try to get or create the patient's medical record (dossier)
                        var dossierMedical = db.DossierMedicals
                            .FirstOrDefault(d => d.PatientId == rendezVous.PatientId);

                        if (dossierMedical == null)
                        {
                            // Create a new dossier if it doesn't exist
                            dossierMedical = new DossierMedical
                            {
                                PatientId = rendezVous.PatientId
                            };
                            db.DossierMedicals.Add(dossierMedical);
                            db.SaveChanges();
                        }

                        // Create a new consultation for this rendezvous
                        consultation = new Consultation
                        {
                            Date = DateTime.Now,
                            RendezVousId = rendezVousId.Value,
                            MedecinId = doctorId,
                            DossierMedicalId = dossierMedical.IdDossier,
                            Notes = "Consultation créée automatiquement pour la prescription"
                        };
                        db.Consultations.Add(consultation);
                        db.SaveChanges();
                    }
                }
            }

            // Prepare data for the view (dropdown, etc.)
            ViewBag.Patient = patient;
            ViewBag.ConsultationId = new SelectList(consultations, "IdConsultation", "Notes", consultation?.IdConsultation);
            ViewBag.PatientId = patientId;
            ViewBag.RendezVousId = rendezVousId;
            ViewBag.SelectedConsultationId = consultation?.IdConsultation;

            return View();
        }

        // POST: Medecins/CreatePrescription
        // Saves the prescription in the database
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult CreatePrescription(int ConsultationId, string Medicaments, DateTime? Date)
        {
            // Determine doctor ID
            int doctorId;
            if (Session["DoctorId"] != null)
            {
                doctorId = (int)Session["DoctorId"];
            }
            else
            {
                var defaultMedecin = db.Medecins.FirstOrDefault();
                doctorId = defaultMedecin?.IdPersonnel ?? 1;
            }

            // Load the consultation (with rendezvous and patient) and verify ownership
            var consultation = db.Consultations
                .Include(c => c.RendezVou)
                .Include(c => c.RendezVou.Patient)
                .FirstOrDefault(c => c.IdConsultation == ConsultationId && c.MedecinId == doctorId);

            if (consultation == null)
            {
                // Doctor is not allowed to create prescription for this consultation
                ViewBag.ErrorMessage = "Consultation introuvable ou vous n'avez pas l'autorisation d'y accéder.";
                var consultations = db.Consultations
                    .Where(c => c.MedecinId == doctorId)
                    .Include(c => c.RendezVou)
                    .Include(c => c.RendezVou.Patient)
                    .ToList();
                ViewBag.ConsultationId = new SelectList(consultations, "IdConsultation", "Notes");
                return View();
            }

            if (ModelState.IsValid)
            {
                // Create the prescription entity
                var prescription = new Prescription
                {
                    ConsultationId = ConsultationId,
                    Medicaments = Medicaments,
                    Date = Date ?? DateTime.Now   // Use current date if none provided
                };

                // Save to DB
                db.Prescriptions.Add(prescription);
                db.SaveChanges();

                // Flash success message and go back to dashboard
                TempData["SuccessMessage"] = $"Prescription créée avec succès pour {consultation.RendezVou.Patient.Nom} {consultation.RendezVou.Patient.Prenom}.";
                return RedirectToAction("Dashboard");
            }

            // If ModelState invalid, reload consultations for dropdown and return view
            var consultationsList = db.Consultations
                .Where(c => c.MedecinId == doctorId)
                .Include(c => c.RendezVou)
                .Include(c => c.RendezVou.Patient)
                .ToList();
            ViewBag.ConsultationId = new SelectList(consultationsList, "IdConsultation", "Notes", ConsultationId);
            ViewBag.Patient = consultation?.RendezVou.Patient;

            return View();
        }

        // GET: Medecins/PatientPrescriptions + List all prescriptions of a patient for this doctor
        public ActionResult PatientPrescriptions(int patientId)
        {
            // Determine doctor ID
            int doctorId;
            if (Session["DoctorId"] != null)
            {
                doctorId = (int)Session["DoctorId"];
            }
            else
            {
                var defaultMedecin = db.Medecins.FirstOrDefault();
                doctorId = defaultMedecin?.IdPersonnel ?? 1;
            }

            // Get patient entity
            var patient = db.Patients.Find(patientId);
            if (patient == null)
            {
                return HttpNotFound();
            }

            // Get all prescriptions of this patient, for this doctor, ordered by date desc
            var prescriptions = db.Prescriptions
                .Include(p => p.Consultation)
                .Include(p => p.Consultation.RendezVou)
                .Include(p => p.Consultation.RendezVou.Patient)
                .Where(p => p.Consultation.RendezVou.PatientId == patientId && 
                           p.Consultation.MedecinId == doctorId)
                .OrderByDescending(p => p.Date)
                .ToList();

            ViewBag.Patient = patient;
            return View(prescriptions);
        }

        // GET: Medecins/CreateConsultation
        // Page allowing the doctor to create a consultation for a given rendezvous or patient
        public ActionResult CreateConsultation(int? rendezVousId, int? patientId)
        {
            // Determine doctor ID
            int doctorId;
            if (Session["DoctorId"] != null)
            {
                doctorId = (int)Session["DoctorId"];
            }
            else
            {
                var defaultMedecin = db.Medecins.FirstOrDefault();
                doctorId = defaultMedecin?.IdPersonnel ?? 1;
            }

            // Load rendezvous / patient / existing consultation if applicable
            RendezVou rendezVous = null;
            Patient patient = null;
            Consultation existingConsultation = null;

            if (rendezVousId.HasValue)
            {
                // Load the rendezvous and its patient, if it belongs to this doctor
                rendezVous = db.RendezVous
                    .Include(r => r.Patient)
                    .FirstOrDefault(r => r.IdRDV == rendezVousId.Value && r.MedecinId == doctorId);

                if (rendezVous != null)
                {
                    patient = rendezVous.Patient;
                    
                    // Check if consultation already exists for that rendezvous
                    existingConsultation = db.Consultations
                        .FirstOrDefault(c => c.RendezVousId == rendezVousId.Value && c.MedecinId == doctorId);
                }
            }
            else if (patientId.HasValue)
            {
                // If no rendezvous provided but a patientId is, just load the patient
                patient = db.Patients.Find(patientId.Value);
            }

            // Load or create dossier medical for that patient
            DossierMedical dossierMedical = null;
            if (patient != null)
            {
                dossierMedical = db.DossierMedicals
                    .FirstOrDefault(d => d.PatientId == patient.IdPatient);

                if (dossierMedical == null)
                {
                    // Create new dossier if it doesn't exist
                    dossierMedical = new DossierMedical
                    {
                        PatientId = patient.IdPatient
                    };
                    db.DossierMedicals.Add(dossierMedical);
                    db.SaveChanges();
                }
            }

            // Pass data to view
            ViewBag.Patient = patient;
            ViewBag.RendezVous = rendezVous;
            ViewBag.ExistingConsultation = existingConsultation;
            ViewBag.DossierMedicalId = dossierMedical?.IdDossier;
            ViewBag.RendezVousId = rendezVousId;
            ViewBag.PatientId = patientId;

            return View();
        }

        // POST: Medecins/CreateConsultation
        // Save or update a consultation
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult CreateConsultation(int RendezVousId, string Notes, DateTime? Date, int? DossierMedicalId)
        {
            // Determine doctor ID
            int doctorId;
            if (Session["DoctorId"] != null)
            {
                doctorId = (int)Session["DoctorId"];
            }
            else
            {
                var defaultMedecin = db.Medecins.FirstOrDefault();
                doctorId = defaultMedecin?.IdPersonnel ?? 1;
            }

            // Check that the rendezvous exists and belongs to this doctor
            var rendezVous = db.RendezVous
                .Include(r => r.Patient)
                .FirstOrDefault(r => r.IdRDV == RendezVousId && r.MedecinId == doctorId);

            if (rendezVous == null)
            {
                ViewBag.ErrorMessage = "Rendez-vous introuvable ou vous n'avez pas l'autorisation d'y accéder.";
                return View();
            }

            // Check if a consultation already exists for this rendezvous
            var existingConsultation = db.Consultations
                .FirstOrDefault(c => c.RendezVousId == RendezVousId && c.MedecinId == doctorId);

            if (existingConsultation != null)
            {
                // Update existing consultation
                existingConsultation.Date = Date ?? DateTime.Now;
                existingConsultation.Notes = Notes;
                db.Entry(existingConsultation).State = EntityState.Modified;
                db.SaveChanges();

                TempData["SuccessMessage"] = $"Consultation mise à jour avec succès pour {rendezVous.Patient.Nom} {rendezVous.Patient.Prenom}.";
            }
            else
            {
                // Need a dossier medical: use parameter or find by patient
                var dossierMedical = DossierMedicalId.HasValue
                    ? db.DossierMedicals.Find(DossierMedicalId.Value)
                    : db.DossierMedicals.FirstOrDefault(d => d.PatientId == rendezVous.PatientId);

                if (dossierMedical == null)
                {
                    // Create new dossier
                    dossierMedical = new DossierMedical
                    {
                        PatientId = rendezVous.PatientId
                    };
                    db.DossierMedicals.Add(dossierMedical);
                    db.SaveChanges();
                }

                // Create new consultation record
                var consultation = new Consultation
                {
                    Date = Date ?? DateTime.Now,
                    Notes = Notes,
                    RendezVousId = RendezVousId,
                    MedecinId = doctorId,
                    DossierMedicalId = dossierMedical.IdDossier
                };

                db.Consultations.Add(consultation);
                db.SaveChanges();

                TempData["SuccessMessage"] = $"Consultation créée avec succès pour {rendezVous.Patient.Nom} {rendezVous.Patient.Prenom}.";
            }

            return RedirectToAction("Dashboard");
        }

        // ===== Standard scaffolded CRUD for Medecin =====

        // GET: Medecins
        // List all doctors
        public ActionResult Index()
        {
            var medecins = db.Medecins.Include(m => m.Personnel);
            return View(medecins.ToList());
        }

        // GET: Medecins/Details/5
        // Show details for a single doctor
        public ActionResult Details(int? id)
        {
            if (id == null)
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }
            Medecin medecin = db.Medecins.Find(id);
            if (medecin == null)
            {
                return HttpNotFound();
            }
            return View(medecin);
        }

        // GET: Medecins/Create
        // Show create-doctor form
        public ActionResult Create()
        {
            ViewBag.IdPersonnel = new SelectList(db.Personnels, "IdPersonnel", "Nom");
            return View();
        }

        // POST: Medecins/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create([Bind(Include = "IdPersonnel,Specialite")] Medecin medecin)
        {
            if (ModelState.IsValid)
            {
                db.Medecins.Add(medecin);
                db.SaveChanges();
                return RedirectToAction("Index");
            }

            ViewBag.IdPersonnel = new SelectList(db.Personnels, "IdPersonnel", "Nom", medecin.IdPersonnel);
            return View(medecin);
        }

        // GET: Medecins/Edit/5
        // Show edit form
        public ActionResult Edit(int? id)
        {
            if (id == null)
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }
            Medecin medecin = db.Medecins.Find(id);
            if (medecin == null)
            {
                return HttpNotFound();
            }
            ViewBag.IdPersonnel = new SelectList(db.Personnels, "IdPersonnel", "Nom", medecin.IdPersonnel);
            return View(medecin);
        }

        // POST: Medecins/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit([Bind(Include = "IdPersonnel,Specialite")] Medecin medecin)
        {
            if (ModelState.IsValid)
            {
                db.Entry(medecin).State = EntityState.Modified;
                db.SaveChanges();
                return RedirectToAction("Index");
            }
            ViewBag.IdPersonnel = new SelectList(db.Personnels, "IdPersonnel", "Nom", medecin.IdPersonnel);
            return View(medecin);
        }

        // GET: Medecins/Delete/5
        // Confirm delete page
        public ActionResult Delete(int? id)
        {
            if (id == null)
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }
            Medecin medecin = db.Medecins.Find(id);
            if (medecin == null)
            {
                return HttpNotFound();
            }
            return View(medecin);
        }

        // POST: Medecins/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public ActionResult DeleteConfirmed(int id)
        {
            Medecin medecin = db.Medecins.Find(id);
            db.Medecins.Remove(medecin);
            db.SaveChanges();
            return RedirectToAction("Index");
        }

        // Dispose pattern to clean up DbContext when controller is destroyed
        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                db.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
