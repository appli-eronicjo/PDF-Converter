using ExcelBatchConverter;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using static System.Windows.Forms.VisualStyles.VisualStyleElement;

namespace PDF_Converter
{
    public partial class Form1 : Form
    {
        private readonly ExcelConverterService _converterService;

        public Form1()
        {
            InitializeComponent();
            _converterService = new ExcelConverterService();
        }

        private void btnBrowse_Click(object sender, EventArgs e)
        {
            using (FolderBrowserDialog fbd = new FolderBrowserDialog())
            {
                if (fbd.ShowDialog() == DialogResult.OK)
                {
                    filePath.Text = fbd.SelectedPath;
                }
            }
        }

        private async void convertBtn_Click(object sender, EventArgs e)
        {
            string folderPath = filePath.Text;

            if (string.IsNullOrWhiteSpace(folderPath))
            {
                MessageBox.Show("Please select a target folder first.", "Warning", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // Setup Progress Handlers to safely update UI controls from background thread
            var logProgress = new Progress<string>(message =>
            {
                txtLog.AppendText(message + Environment.NewLine);
                txtLog.ScrollToCaret();
            });

            var percentProgress = new Progress<int>(value =>
            {
                progressBar1.Value = value;
            });

            // Lock UI controls during execution
            ToggleUI(false);
            txtLog.Clear();

            DateTime date_from = dateTimePickerFrom.Value;
            DateTime date_to = dateTimePickerTo.Value;
            try
            {
                DateTime selectedDate = dateTimePickerFrom.Value;

                // Run heavy Excel processing off the main UI thread
                await Task.Run(() =>
                {
                    _converterService.ProcessDirectory(
                        folderPath,
                        date_from,
                        date_to,
                        DateFilterOption.ModifiedOnOrAfter, // Adjust based on your UI dropdown if needed
                        OutputFormat.PDF,                    // Adjust based on your UI dropdown if needed
                        logProgress,
                        percentProgress
                    );
                });

                MessageBox.Show("Batch processing finished!", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"An error occurred: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                ToggleUI(true);
            }
        }

        private void ToggleUI(bool enabled)
        {
            btnBrowse.Enabled = enabled;
            convertBtn.Enabled = enabled;
            dateTimePickerFrom.Enabled = enabled;
        }

        private void txtLog_Click(object sender, EventArgs e)
        {

        }
    }
}
