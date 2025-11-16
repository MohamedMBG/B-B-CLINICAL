using System.Web.Mvc;

namespace B_B_CLINICAL.Controllers     // ⚠️ use your project namespace
{
    public class HomeController : Controller
    {
        public ActionResult Index()
        {
            return View();   // this loads Views/Home/Index.cshtml
        }
    }
}
