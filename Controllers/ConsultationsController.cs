using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Entity;
using System.Linq;
using System.Net;
using System.Web;
using System.Web.Mvc;
using B_B_CLINICAL.Models;

namespace B_B_CLINICAL.Controllers
{
    public class ConsultationsController : Controller
    {
        private ManagementEntities2 db = new ManagementEntities2();

        // GET: Consultations
        public ActionResult Index()
        {
            var consultations = db.Consultations.Include(c => c.DossierMedical).Include(c => c.Medecin).Include(c => c.RendezVou);
            return View(consultations.ToList());
        }

        // GET: Consultations/Details/5
        public ActionResult Details(int? id)
        {
            if (id == null)
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }
            Consultation consultation = db.Consultations.Find(id);
            if (consultation == null)
            {
                return HttpNotFound();
            }
            return View(consultation);
        }

        // GET: Consultations/Create
        public ActionResult Create()
        {
            ViewBag.DossierMedicalId = new SelectList(db.DossierMedicals, "IdDossier", "IdDossier");
            ViewBag.MedecinId = new SelectList(db.Medecins, "IdPersonnel", "Specialite");
            ViewBag.RendezVousId = new SelectList(db.RendezVous, "IdRDV", "Motif");
            return View();
        }

        // POST: Consultations/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to, for 
        // more details see https://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create([Bind(Include = "IdConsultation,Date,Notes,RendezVousId,MedecinId,DossierMedicalId")] Consultation consultation)
        {
            if (ModelState.IsValid)
            {
                db.Consultations.Add(consultation);
                db.SaveChanges();
                return RedirectToAction("Index");
            }

            ViewBag.DossierMedicalId = new SelectList(db.DossierMedicals, "IdDossier", "IdDossier", consultation.DossierMedicalId);
            ViewBag.MedecinId = new SelectList(db.Medecins, "IdPersonnel", "Specialite", consultation.MedecinId);
            ViewBag.RendezVousId = new SelectList(db.RendezVous, "IdRDV", "Motif", consultation.RendezVousId);
            return View(consultation);
        }

        // GET: Consultations/Edit/5
        public ActionResult Edit(int? id)
        {
            if (id == null)
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }
            Consultation consultation = db.Consultations.Find(id);
            if (consultation == null)
            {
                return HttpNotFound();
            }
            ViewBag.DossierMedicalId = new SelectList(db.DossierMedicals, "IdDossier", "IdDossier", consultation.DossierMedicalId);
            ViewBag.MedecinId = new SelectList(db.Medecins, "IdPersonnel", "Specialite", consultation.MedecinId);
            ViewBag.RendezVousId = new SelectList(db.RendezVous, "IdRDV", "Motif", consultation.RendezVousId);
            return View(consultation);
        }

        // POST: Consultations/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to, for 
        // more details see https://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit([Bind(Include = "IdConsultation,Date,Notes,RendezVousId,MedecinId,DossierMedicalId")] Consultation consultation)
        {
            if (ModelState.IsValid)
            {
                db.Entry(consultation).State = EntityState.Modified;
                db.SaveChanges();
                return RedirectToAction("Index");
            }
            ViewBag.DossierMedicalId = new SelectList(db.DossierMedicals, "IdDossier", "IdDossier", consultation.DossierMedicalId);
            ViewBag.MedecinId = new SelectList(db.Medecins, "IdPersonnel", "Specialite", consultation.MedecinId);
            ViewBag.RendezVousId = new SelectList(db.RendezVous, "IdRDV", "Motif", consultation.RendezVousId);
            return View(consultation);
        }

        // GET: Consultations/Delete/5
        public ActionResult Delete(int? id)
        {
            if (id == null)
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }
            Consultation consultation = db.Consultations.Find(id);
            if (consultation == null)
            {
                return HttpNotFound();
            }
            return View(consultation);
        }

        // POST: Consultations/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public ActionResult DeleteConfirmed(int id)
        {
            Consultation consultation = db.Consultations.Find(id);
            db.Consultations.Remove(consultation);
            db.SaveChanges();
            return RedirectToAction("Index");
        }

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
