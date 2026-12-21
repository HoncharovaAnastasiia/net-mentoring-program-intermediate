using ProfileSample.DAL;
using ProfileSample.Models;
using System.Collections.Generic;
using System.Data.Entity;
using System.IO;
using System.Linq;
using System.Web.Mvc;
using System.Web.UI;

namespace ProfileSample.Controllers
{
    public class HomeController : Controller
    {
        private const int BatchSize = 50;

        public ActionResult Index()
        {
            using var context = new ProfileSampleEntities();
            var model = context.ImgSources
                .AsNoTracking()
                .OrderBy(x => x.Id)
                .Take(20)
                .Select(x => new ImageModel
                {
                    Id = x.Id,
                    Name = x.Name
                })
                .ToList();

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Convert()
        {
            var files = EnumerateJpgFiles("~/Content/Img");

            using var context = CreateImportContext();
            ImportFiles(context, files, BatchSize);

            return RedirectToAction(nameof(Index));
        }

        [OutputCache(Duration = 60 * 60 * 24 * 30, VaryByParam = "id", Location = OutputCacheLocation.Client)]
        public ActionResult Image(int id)
        {
            using var context = new ProfileSampleEntities();
            var img = context.ImgSources.AsNoTracking()
                .Where(x => x.Id == id)
                .Select(x => x.Data)
                .FirstOrDefault();

            return img == null ? HttpNotFound() : base.File(img, "image/jpeg");
        }

        public ActionResult Contact()
        {
            ViewBag.Message = "Your contact page.";
            return View();
        }

        private IEnumerable<string> EnumerateJpgFiles(string virtualFolder)
        {
            var physical = Server.MapPath(virtualFolder);
            return Directory.EnumerateFiles(physical, "*.jpg", SearchOption.TopDirectoryOnly);
        }

        private static ProfileSampleEntities CreateImportContext()
        {
            var context = new ProfileSampleEntities();
            context.Configuration.AutoDetectChangesEnabled = false;
            context.Configuration.ValidateOnSaveEnabled = false;
            return context;
        }

        private static void ImportFiles(ProfileSampleEntities context, IEnumerable<string> files, int batchSize)
        {
            int pending = 0;

            foreach (var file in files)
            {
                context.ImgSources.Add(ToEntity(file));
                pending++;

                if (pending >= batchSize)
                {
                    Flush(context);
                    pending = 0;
                }
            }

            if (pending > 0)
            {
                Flush(context);
            }
        }

        private static ImgSource ToEntity(string filePath) => new ImgSource
        {
            Name = Path.GetFileName(filePath),
            Data = System.IO.File.ReadAllBytes(filePath)
        };

        private static void Flush(ProfileSampleEntities context)
        {
            context.SaveChanges();
            DetachAll(context);
        }

        private static void DetachAll(ProfileSampleEntities context)
        {
            foreach (var entry in context.ChangeTracker.Entries().ToList())
            {
                entry.State = EntityState.Detached;
            }
        }
    }
}