using Microsoft.AspNetCore.Mvc;
using MetadataApp.Models;
using MetadataApp.Services;
using System.IO;
using System.Linq;
using System.Security.Cryptography;

namespace MetadataApp.Controllers
{
    public class HomeController : Controller
    {
        private readonly MetadataService _metadataService = new MetadataService();

        [HttpGet]
        public IActionResult Index()
        {
            return View();
        }

        [HttpPost]
        public IActionResult ShowMetadata()
        {
            var file = Request.Form.Files.FirstOrDefault();
            if (file == null || file.Length == 0) return RedirectToAction("Index");

            var ext = Path.GetExtension(file.FileName).ToLower();
            MetadataResult result;

            using var ms = new MemoryStream();
            file.CopyTo(ms);
            ms.Position = 0;

            if (ext == ".jpg" || ext == ".jpeg" || ext == ".png")
                result = _metadataService.ExtractMetadata(ms);
            else if (ext == ".pdf")
                result = _metadataService.ExtractPdfMetadata(ms);
            else if (ext == ".docx")
                result = _metadataService.ExtractDocxMetadata(ms);
            else
            {
                TempData["Error"] = "Unsupported file type.";
                return RedirectToAction("Index");
            }

            ViewBag.FileName = file.FileName;
            return View("ShowMetadata", result);
        }

        [HttpPost]
        public IActionResult StripMetadata()
        {
            var file = Request.Form.Files.FirstOrDefault();
            if (file == null || file.Length == 0) return RedirectToAction("Index");

            var ext = Path.GetExtension(file.FileName).ToLower();
            MetadataResult originalResult, cleanedResult;
            byte[] cleanedBytes;

            using var originalMs = new MemoryStream();
            file.CopyTo(originalMs);
            originalMs.Position = 0;

            if (ext == ".jpg" || ext == ".jpeg" || ext == ".png")
            {
                originalResult = _metadataService.ExtractMetadata(new MemoryStream(originalMs.ToArray()));
                cleanedBytes = _metadataService.StripMetadata(new MemoryStream(originalMs.ToArray()));
                cleanedResult = _metadataService.ExtractMetadata(new MemoryStream(cleanedBytes));
            }
            else if (ext == ".pdf")
            {
                originalResult = _metadataService.ExtractPdfMetadata(new MemoryStream(originalMs.ToArray()));
                cleanedBytes = _metadataService.StripPdfMetadata(new MemoryStream(originalMs.ToArray()));
                cleanedResult = _metadataService.ExtractPdfMetadata(new MemoryStream(cleanedBytes));
            }
            else if (ext == ".docx")
            {
                originalResult = _metadataService.ExtractDocxMetadata(new MemoryStream(originalMs.ToArray()));
                cleanedBytes = _metadataService.StripDocxMetadata(new MemoryStream(originalMs.ToArray()));
                cleanedResult = _metadataService.ExtractDocxMetadata(new MemoryStream(cleanedBytes));
            }
            else
            {
                TempData["Error"] = "Unsupported file type.";
                return RedirectToAction("Index");
            }

            string cleanedHash;
            using (var sha = SHA256.Create())
            {
                cleanedHash = BitConverter.ToString(sha.ComputeHash(cleanedBytes)).Replace("-", "");
            }

            var compareModel = new CompareViewModel
            {
                Original = originalResult,
                Cleaned = cleanedResult,
                CleanedBase64 = Convert.ToBase64String(cleanedBytes),
                FileName = file.FileName,
                CleanedHash = cleanedHash
            };

            return View("Compare", compareModel);
        }
    }
}
