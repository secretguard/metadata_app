using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using MetadataApp.Models;
using MetadataExtractor;
using MetadataExtractor.Formats.Exif;
using ImageMagick;
using PdfSharpCore.Pdf;
using PdfSharpCore.Pdf.IO;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.CustomProperties; // ✅ needed for CustomDocumentProperty

namespace MetadataApp.Services
{
    public class MetadataService
    {
        // ===== IMAGE =====
        public MetadataResult ExtractMetadata(Stream fileStream)
        {
            var result = new MetadataResult();
            fileStream.Position = 0;

            using (var sha = SHA256.Create())
            {
                fileStream.Position = 0;
                var hashBytes = sha.ComputeHash(fileStream);
                result.FileHash = BitConverter.ToString(hashBytes).Replace("-", "");
            }

            fileStream.Position = 0;
            try
            {
                var directories = ImageMetadataReader.ReadMetadata(fileStream);
                foreach (var dir in directories)
                {
                    foreach (var tag in dir.Tags)
                    {
                        var key = $"{dir.Name} - {tag.Name}";
                        if (!result.Metadata.ContainsKey(key))
                            result.Metadata[key] = tag.Description;
                    }
                }

                var gps = directories.OfType<GpsDirectory>().FirstOrDefault();
                if (gps != null)
                {
                    var geo = gps.GetGeoLocation();
                    if (geo != null)
                    {
                        result.Latitude = geo.Latitude;
                        result.Longitude = geo.Longitude;
                    }
                }
            }
            catch (Exception ex)
            {
                result.Metadata["MetadataError"] = ex.Message;
            }

            fileStream.Position = 0;
            return result;
        }

        public byte[] StripMetadata(Stream fileStream)
        {
            fileStream.Position = 0;
            using var image = new MagickImage(fileStream);
            image.Strip();
            return image.ToByteArray();
        }

        // ===== PDF =====
        public MetadataResult ExtractPdfMetadata(Stream fileStream)
        {
            var result = new MetadataResult();
            fileStream.Position = 0;
            using (var doc = PdfReader.Open(fileStream, PdfDocumentOpenMode.ReadOnly))
            {
                var info = doc.Info;
                if (!string.IsNullOrEmpty(info.Author)) result.Metadata["Author"] = info.Author;
                if (!string.IsNullOrEmpty(info.Title)) result.Metadata["Title"] = info.Title;
                if (!string.IsNullOrEmpty(info.Subject)) result.Metadata["Subject"] = info.Subject;
                if (!string.IsNullOrEmpty(info.Keywords)) result.Metadata["Keywords"] = info.Keywords;
                if (!string.IsNullOrEmpty(info.Creator)) result.Metadata["Creator"] = info.Creator;
                if (!string.IsNullOrEmpty(info.Producer)) result.Metadata["Producer"] = info.Producer;
                if (info.CreationDate != DateTime.MinValue) result.Metadata["CreationDate"] = info.CreationDate.ToString();
                if (info.ModificationDate != DateTime.MinValue) result.Metadata["ModDate"] = info.ModificationDate.ToString();
            }

            using (var sha = SHA256.Create())
            {
                fileStream.Position = 0;
                result.FileHash = BitConverter.ToString(sha.ComputeHash(fileStream)).Replace("-", "");
            }
            return result;
        }

        public byte[] StripPdfMetadata(Stream fileStream)
        {
            fileStream.Position = 0;
            using var doc = PdfReader.Open(fileStream, PdfDocumentOpenMode.Modify);

            doc.Info.Author = string.Empty;
            doc.Info.Title = string.Empty;
            doc.Info.Subject = string.Empty;
            doc.Info.Keywords = string.Empty;
            doc.Info.Creator = string.Empty;
            // doc.Info.Producer is READ-ONLY, skip it!

            using var ms = new MemoryStream();
            doc.Save(ms, false);
            return ms.ToArray();
        }

        // ===== DOCX (Core + Custom) =====
        public MetadataResult ExtractDocxMetadata(Stream fileStream)
        {
            var result = new MetadataResult();
            fileStream.Position = 0;

            using (var doc = WordprocessingDocument.Open(fileStream, false))
            {
                var props = doc.PackageProperties;
                if (!string.IsNullOrEmpty(props.Creator)) result.Metadata["Author"] = props.Creator ?? "";
                if (!string.IsNullOrEmpty(props.LastModifiedBy)) result.Metadata["Last Modified By"] = props.LastModifiedBy ?? "";
                if (!string.IsNullOrEmpty(props.Title)) result.Metadata["Title"] = props.Title ?? "";
                if (!string.IsNullOrEmpty(props.Subject)) result.Metadata["Subject"] = props.Subject ?? "";
                if (!string.IsNullOrEmpty(props.Keywords)) result.Metadata["Keywords"] = props.Keywords ?? "";
                if (!string.IsNullOrEmpty(props.Description)) result.Metadata["Description"] = props.Description ?? "";
                if (!string.IsNullOrEmpty(props.Category)) result.Metadata["Category"] = props.Category ?? "";

                // ✅ Extract custom properties
                if (doc.CustomFilePropertiesPart != null)
                {
                    foreach (CustomDocumentProperty prop in doc.CustomFilePropertiesPart.Properties)
                    {
                        var name = prop.Name?.Value ?? "Unknown";
                        var val = prop.InnerText ?? "";
                        result.Metadata[$"Custom - {name}"] = val;
                    }
                }
            }

            using (var sha = SHA256.Create())
            {
                fileStream.Position = 0;
                result.FileHash = BitConverter.ToString(sha.ComputeHash(fileStream)).Replace("-", "");
            }
            return result;
        }

        public byte[] StripDocxMetadata(Stream fileStream)
        {
            fileStream.Position = 0;
            using var ms = new MemoryStream();
            fileStream.CopyTo(ms);

            using (var doc = WordprocessingDocument.Open(ms, true))
            {
                var props = doc.PackageProperties;
                props.Creator = null;
                props.LastModifiedBy = null;
                props.Title = null;
                props.Subject = null;
                props.Keywords = null;
                props.Description = null;
                props.Category = null;
                props.ContentStatus = null;
                props.ContentType = null;
                props.Identifier = null;
                props.Language = null;
                props.Revision = null;
                props.Version = null;

                // ✅ Remove custom properties
                if (doc.CustomFilePropertiesPart != null)
                {
                    doc.DeletePart(doc.CustomFilePropertiesPart);
                }
            }
            return ms.ToArray();
        }
    }
}
