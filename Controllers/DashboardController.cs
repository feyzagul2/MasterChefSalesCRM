using Microsoft.AspNetCore.Mvc;

namespace MasterChefSalesCRM.Controllers
{
    public class DashboardController : Controller
    {
        public IActionResult Index()
        {
            /*
             * ŞİMDİLİK DEMO / SAHTE VERİ KULLANMIYORUZ.
             *
             * Veritabanı bağlantısını kurduğumuzda aşağıdaki
             * değerler gerçek CRM kayıtlarından otomatik hesaplanacak.
             */

            ViewBag.TotalBusinesses = 0;
            ViewBag.BusinessesWithPhone = 0;
            ViewBag.CalledThisMonth = 0;
            ViewBag.Interested = 0;
            ViewBag.OffersSent = 0;
            ViewBag.NewCustomers = 0;

            /*
             * Grafikler için de sahte veri göndermiyoruz.
             */
            ViewBag.Months = Array.Empty<string>();
            ViewBag.CalledData = Array.Empty<int>();
            ViewBag.InterestedData = Array.Empty<int>();
            ViewBag.OffersData = Array.Empty<int>();
            ViewBag.CustomersData = Array.Empty<int>();

            /*
             * Sektör dağılımı da veritabanı bağlanana kadar boş.
             */
            ViewBag.Sectors = Array.Empty<object>();
            ViewBag.RecentProspects = Array.Empty<object>();

            return View();
        }
    }
}