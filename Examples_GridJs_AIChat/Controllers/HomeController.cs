using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Aspose.Cells.GridJs;
using Aspose.Cells.GridJsDemo.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;


namespace Aspose.Cells.GridJsDemo.Controllers
{
    public class HomeController : Controller
    {



         public ActionResult Index()
        {
            //this.ViewBag.list = new List<object>();
            ArrayList dirlistsss=new ArrayList ();
            ArrayList filelistsss = new ArrayList();

            DirectoryInfo dir = new DirectoryInfo(TestConfig.ListDir);

            //find files under the directory
            FileInfo[] fi = dir.GetFiles();
            foreach (FileInfo f in fi)
            {
                String fname = f.FullName.ToString();
                dirlistsss.Add(fname);
                filelistsss.Add(Path.GetFileName(fname));
            }
          //  ViewData.
            ViewBag.dirlist = dirlistsss;
            ViewBag.filelist = filelistsss;
            ViewBag.dirstr = TestConfig.ListDir;
            return View("~/Views/Home/list.cshtml");
        }

        [HttpPost]
        public async Task<ActionResult> Upload(IFormFile file)
        {
            if (file == null || file.Length == 0)
            {
                return Content("No file selected.");
            }

            var filename = Path.GetFileName(file.FileName);
            var filePath = Path.Combine(TestConfig.UploadDir, filename);

            using (var stream = new FileStream(filePath, FileMode.Create))
            {
                await file.CopyToAsync(stream);
            }

            bool permanent = HttpContext.Request.Form["demotype"] == "1";
            return await OpenWorkbook(filename, permanent, true);
        }

        public Task<ActionResult> Xspreadtml(string filename) => OpenWorkbook(filename, false, false);

        public Task<ActionResult> Uidtml(string filename) => OpenWorkbook(filename, true, false);

        private async Task<ActionResult> OpenWorkbook(string filename, bool permanent, bool uploaded)
        {
            string directory = uploaded ? TestConfig.UploadDir : TestConfig.ListDir;
            if (string.IsNullOrEmpty(filename) || Path.GetFileName(filename) != filename ||
                !System.IO.File.Exists(Path.Combine(directory, filename)))
                return NotFound();

            string uid = permanent ? GridJsWorkbook.GetUidForFile(filename) : Guid.NewGuid().ToString();
            await GridJsExample.Chat.WorkbookChatAccess.GrantAsync(HttpContext, uid);
            string page = permanent ? "uidload" : "index";
            return Redirect("~/xspread/" + page + ".html?file=" + Uri.EscapeDataString(filename)
                + "&uid=" + Uri.EscapeDataString(uid) + (uploaded ? "&fromUpload=1" : ""));
        }

        public IActionResult Privacy()
        {
            return Redirect("https://about.aspose.app/legal/privacy-policy");
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
