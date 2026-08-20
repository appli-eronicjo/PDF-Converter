using System;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using Excel = Microsoft.Office.Interop.Excel;

namespace ExcelBatchConverter
{
    public enum DateFilterOption
    {
        ModifiedOnOrAfter,
        ModifiedExactDate,
        CreatedOnOrAfter
    }

    public enum OutputFormat
    {
        PDF,
        CSV
    }

    public class ExcelConverterService
    {
        /// <summary>
        /// Processes all matching Excel files in target folder and subdirectories.
        /// </summary>
        public void ProcessDirectory(
            string rootFolder,
            DateTime targetDateFrom,
            DateTime targetDateTo,
            DateFilterOption filterOption,
            OutputFormat format,
            IProgress<string> logProgress,
            IProgress<int> percentageProgress)
        {
            if (!Directory.Exists(rootFolder))
                throw new DirectoryNotFoundException("Target directory does not exist.");

            // 1. Find all Excel files across subfolders (excluding temp ~$ files)
            var extensions = new[] { ".xlsx", ".xls" };
            var files = Directory.GetFiles(rootFolder, "*.*", SearchOption.AllDirectories)
                                 .Where(f => extensions.Contains(Path.GetExtension(f).ToLower()))
                                 .Where(f => !Path.GetFileName(f).StartsWith("~$"))
                                 .ToList();

            // 2. Filter files by date option
            var filteredFiles = files.Where(filePath =>
            {
                FileInfo fi = new FileInfo(filePath);
                DateTime fileDate = filterOption == DateFilterOption.CreatedOnOrAfter
                                    ? fi.CreationTime.Date
                                    : fi.LastWriteTime.Date;

                return filterOption == DateFilterOption.ModifiedExactDate
                       ? fileDate == targetDateFrom.Date
                       : fileDate >= targetDateFrom.Date && fileDate <= targetDateTo.Date;
            }).ToList();

            if (filteredFiles.Count == 0)
            {
                logProgress?.Report("No matching Excel files found for the selected criteria.");
                return;
            }

            logProgress?.Report($"Found {filteredFiles.Count} matching file(s). Starting conversion...\n");

            // 3. Initialize Excel Application
            Excel.Application excelApp = null;
            try
            {
                excelApp = new Excel.Application
                {
                    Visible = false,
                    DisplayAlerts = false
                };

                for (int i = 0; i < filteredFiles.Count; i++)
                {
                    string filePath = filteredFiles[i];
                    logProgress?.Report($"[{i + 1}/{filteredFiles.Count}] Processing: {Path.GetFileName(filePath)}");

                    ConvertFile(excelApp, filePath, format, logProgress);

                    int percent = (int)(((double)(i + 1) / filteredFiles.Count) * 100);
                    percentageProgress?.Report(percent);
                }
            }
            finally
            {
                if (excelApp != null)
                {
                    excelApp.Quit();
                    Marshal.ReleaseComObject(excelApp);
                }
            }
        }

        private void ConvertFile(Excel.Application excelApp, string sourcePath, OutputFormat format, IProgress<string> logProgress)
        {
            Excel.Workbook workbook = null;
            try
            {
                workbook = excelApp.Workbooks.Open(sourcePath);
                string directory = Path.GetDirectoryName(sourcePath);
                string fileName = Path.GetFileNameWithoutExtension(sourcePath);

                if (format == OutputFormat.PDF)
                {
                    string outputPath = Path.Combine(directory, $"{fileName}.pdf");
                    workbook.ExportAsFixedFormat(Excel.XlFixedFormatType.xlTypePDF, outputPath);
                    logProgress?.Report($"   -> Saved PDF: {outputPath}");
                }
                else if (format == OutputFormat.CSV)
                {
                    string outputPath = Path.Combine(directory, $"{fileName}.csv");
                    workbook.SaveAs(outputPath, Excel.XlFileFormat.xlCSV);
                    logProgress?.Report($"   -> Saved CSV: {outputPath}");
                }
            }
            catch (Exception ex)
            {
                logProgress?.Report($"   [ERROR] Failed to convert: {ex.Message}");
            }
            finally
            {
                if (workbook != null)
                {
                    workbook.Close(false);
                    Marshal.ReleaseComObject(workbook);
                }
            }
        }
    }
}