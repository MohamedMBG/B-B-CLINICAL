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
    public class RendezVousController : Controller
    {
        private ManagementEntities2 db = new ManagementEntities2();

        // GET: RendezVous
        public ActionResult Index()
        {
            var rendezVous = db.RendezVous.Include(r => r.Medecin).Include(r => r.Patient).Include(r => r.Secretaire);
            return View(rendezVous.ToList());
        }

        // GET: RendezVous/Details/5
        public ActionResult Details(int? id)
        {
            if (id == null)
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }
            RendezVou rendezVou = db.RendezVous.Find(id);
            if (rendezVou == null)
            {
                return HttpNotFound();
            }
            return View(rendezVou);
        }

        // GET: RendezVous/Create
        public ActionResult Create()
        {
            ViewBag.MedecinId = new SelectList(db.Medecins, "IdPersonnel", "Specialite");
            ViewBag.PatientId = new SelectList(db.Patients, "IdPatient", "Nom");
            ViewBag.SecretaireId = new SelectList(db.Secretaires, "IdPersonnel", "IdPersonnel");
            return View();
        }

        // POST: RendezVous/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to, for 
        // more details see https://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create([Bind(Include = "IdRDV,DateHeure,Motif,Statut,PatientId,MedecinId,SecretaireId")] RendezVou rendezVou)
        {
            if (ModelState.IsValid)
            {
                db.RendezVous.Add(rendezVou);
                db.SaveChanges();
                return RedirectToAction("Index");
            }

            ViewBag.MedecinId = new SelectList(db.Medecins, "IdPersonnel", "Specialite", rendezVou.MedecinId);
            ViewBag.PatientId = new SelectList(db.Patients, "IdPatient", "Nom", rendezVou.PatientId);
            ViewBag.SecretaireId = new SelectList(db.Secretaires, "IdPersonnel", "IdPersonnel", rendezVou.SecretaireId);
            return View(rendezVou);
        }

        // GET: RendezVous/Edit/5
        public ActionResult Edit(int? id)
        {
            if (id == null)
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }
            RendezVou rendezVou = db.RendezVous.Find(id);
            if (rendezVou == null)
            {
                return HttpNotFound();
            }
            ViewBag.MedecinId = new SelectList(db.Medecins, "IdPersonnel", "Specialite", rendezVou.MedecinId);
            ViewBag.PatientId = new SelectList(db.Patients, "IdPatient", "Nom", rendezVou.PatientId);
            ViewBag.SecretaireId = new SelectList(db.Secretaires, "IdPersonnel", "IdPersonnel", rendezVou.SecretaireId);
            return View(rendezVou);
        }

        // POST: RendezVous/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to, for 
        // more details see https://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit([Bind(Include = "IdRDV,DateHeure,Motif,Statut,PatientId,MedecinId,SecretaireId")] RendezVou rendezVou)
        {
            if (ModelState.IsValid)
            {
                db.Entry(rendezVou).State = EntityState.Modified;
                db.SaveChanges();
                return RedirectToAction("Index");
            }
            ViewBag.MedecinId = new SelectList(db.Medecins, "IdPersonnel", "Specialite", rendezVou.MedecinId);
            ViewBag.PatientId = new SelectList(db.Patients, "IdPatient", "Nom", rendezVou.PatientId);
            ViewBag.SecretaireId = new SelectList(db.Secretaires, "IdPersonnel", "IdPersonnel", rendezVou.SecretaireId);
            return View(rendezVou);
        }

        // GET: RendezVous/Delete/5
        public ActionResult Delete(int? id)
        {
            if (id == null)
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }
            RendezVou rendezVou = db.RendezVous.Find(id);
            if (rendezVou == null)
            {
                return HttpNotFound();
            }
            return View(rendezVou);
        }

        // POST: RendezVous/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public ActionResult DeleteConfirmed(int id)
        {
            RendezVou rendezVou = db.RendezVous.Find(id);
            db.RendezVous.Remove(rendezVou);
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
