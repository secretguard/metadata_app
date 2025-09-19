using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using MetadataApp.Models;
using MetadataApp.Services;
using Microsoft.AspNetCore.Mvc;

namespace MetadataApp.Controllers
{
    public class FileController : Controller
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

            using var ms = new MemoryStream();
            file.CopyTo(ms);
            ms.Position = 0;

            var result = _metadataService.ExtractMetadata(ms);
            ViewBag.FileName = file.FileName;
            return View("ShowMetadata", result);
        }

        [HttpPost]
        public IActionResult StripMetadata()
        {
            var file = Request.Form.Files.FirstOrDefault();
            if (file == null || file.Length == 0) return RedirectToAction("Index");

            // Read original into memory
            using var originalMs = new MemoryStream();
            file.CopyTo(originalMs);
            originalMs.Position = 0;

            // Original metadata + hash
            var originalResult = _metadataService.ExtractMetadata(new MemoryStream(originalMs.ToArray()));

            // Create cleaned bytes
            var cleanedBytes = _metadataService.StripMetadata(new MemoryStream(originalMs.ToArray()));

            // Hash cleaned file
            string cleanedHash;
            using (var sha = SHA256.Create())
            {
                cleanedHash = BitConverter.ToString(sha.ComputeHash(cleanedBytes)).Replace("-", "");
            }

            // Extract metadata from cleaned bytes (should be minimal/empty)
            var cleanedResult = _metadataService.ExtractMetadata(new MemoryStream(cleanedBytes));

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
