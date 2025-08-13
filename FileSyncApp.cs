using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using System.Windows.Forms;
using System.Configuration;
using System.Xml.Linq;
using static System.Windows.Forms.VisualStyles.VisualStyleElement;
using System.Threading.Tasks;

namespace Vfs.NewUIUploadSync
{


    public partial class FileSyncApp : Form
    {
        public FileSyncApp()
        {
            InitializeComponent();
            txtTargetLocation.ReadOnly = true; // Prevent typing
            txtTargetLocation.TabStop = false; // Prevent tab navigation
            txtTargetLocation.GotFocus += (s, args) => this.ActiveControl = null; // Prevent focus

        }

        private void label1_Click(object sender, EventArgs e)
        {

        }

        private void label2_Click(object sender, EventArgs e)
        {

        }

        private void label2_Click_1(object sender, EventArgs e)
        {

        }

        private void label5_Click(object sender, EventArgs e)
        {

        }
        private void txtTargetLocation_TextChanged(object sender, EventArgs e)
        {

        }
        private void btnBack_MainForm_Click(object sender, EventArgs e)
        {
            this.Close();
        }

        #region Export
        //Browse TargetLocation
        private void btnBrowseTarget_Click(object sender, EventArgs e)
        {
            using (FolderBrowserDialog fbd = new FolderBrowserDialog())
            {
                if (fbd.ShowDialog() == DialogResult.OK)
                {
                    txtTargetLocation.Text = fbd.SelectedPath;
                }
            }
        }

        //Button Export Click
        private async void btnExport_Click(object sender, EventArgs e)
        {
            //Make sure TargetLocation not empty
            if (string.IsNullOrWhiteSpace(txtTargetLocation.Text))
            {
                MessageBox.Show("Please select a target location.");
                return;
            }

            //Read ExportDB
            //string targetPath = txtTargetLocation.Text;
            //ExportDatabase(targetPath);

            //ExportAllDatabases(targetPath);

            // Disable button to prevent multiple clicks
            btnExport.Enabled = false;
            progressBarExport.Value = 0;
            lblProgress.Text = "Starting export...";

            // Read ExportDB
            string targetPath = txtTargetLocation.Text;
            await Task.Run(() => ExportDatabase(targetPath));

            // Enable button after completion
            btnExport.Enabled = true;
            lblProgress.Text = "Export completed!";
        }

        private void ExportDatabase(string targetPath)
        {
            try
            {

                string timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
                string exportFolder = Path.Combine(targetPath, $"Export_{timestamp}");
                Directory.CreateDirectory(exportFolder);

                Console.WriteLine($"Using Export Folder: {exportFolder}");

                string logFolder = Path.Combine(targetPath, "LogFile");
                Directory.CreateDirectory(logFolder);
                string logFilePath = Path.Combine(logFolder, $"Log_{DateTime.Now:yyyyMMdd_HHmm}.txt");

                // Read databases and tables from web.config
                var connectionStrings = ConfigurationManager.ConnectionStrings;
                var appSettings = ConfigurationManager.AppSettings;
                string[] excludedColumns = { "cnoee", "empno" }; // Hardcoded exclusion

                using (StreamWriter logWriter = new StreamWriter(Path.Combine(exportFolder, $"Log_{DateTime.Now:yyyyMMdd_HHmm}.txt"), true))
                {
                    logWriter.WriteLine($"EXPORT STARTED: {DateTime.Now}");
                    logWriter.WriteLine($"Target Folder: {exportFolder}");
                    logWriter.WriteLine(new string('-', 80));

                    int totalTables = 0;
                    foreach (ConnectionStringSettings connection in connectionStrings)
                    {
                        string dbName = connection.Name;
                        string connString = connection.ConnectionString;
                        string tableKey = "Table" + dbName;

                        if (appSettings.AllKeys.Contains(tableKey))
                        {
                            totalTables += appSettings[tableKey].Split(',').Length;
                        }
                    }

                    int processedTables = 0;
                    foreach (ConnectionStringSettings connection in connectionStrings)
                    {
                        string dbName = connection.Name;
                        string connString = connection.ConnectionString;
                        string tableKey = "Table" + dbName;

                        if (appSettings.AllKeys.Contains(tableKey))
                        {
                            string[] tablesToExport = appSettings[tableKey].Split(',');
                            ExportTablesFromDatabase(connString, dbName, tablesToExport, excludedColumns, exportFolder, logWriter, totalTables, ref processedTables);
                        }
                    }

                    logWriter.WriteLine($"EXPORT COMPLETED: {DateTime.Now}");
                }

                MessageBox.Show("Export completed successfully!", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error exporting databases: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void ExportTablesFromDatabase(string connectionString, string dbName, string[] tablesToExport, string[] excludedColumns, string exportFolder, StreamWriter logWriter, int totalTables, ref int processedTables)
        {
            try
            {
                string databaseFolder = Path.Combine(exportFolder, dbName);
                Directory.CreateDirectory(databaseFolder);

                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();

                    foreach (string tableName in tablesToExport)
                    {
                        if (!TableContainsExcludedColumns(conn, tableName, excludedColumns))
                        {
                            ExportTableToJson(conn, dbName, tableName, databaseFolder, logWriter);
                            
                        }
                        else
                        {
                            logWriter.WriteLine($"[SKIPPED] {dbName}.{tableName} contains excluded columns and was not exported.");
                        }

                        // Update progress
                        processedTables++;
                        int progressPercentage = (int)((processedTables / (float)totalTables) * 100);
                        UpdateProgress(progressPercentage, $"Exporting {dbName}.{tableName}...");
                    }
                }
            }
            catch (Exception ex)
            {
                logWriter.WriteLine($"ERROR exporting {dbName}: {ex.Message}");
            }
        }

        private bool TableContainsExcludedColumns(SqlConnection conn, string tableName, string[] excludedColumns)
        {
            try
            {
                using (SqlCommand cmd = new SqlCommand($"SELECT COLUMN_NAME FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = @TableName", conn))
                {
                    cmd.Parameters.AddWithValue("@TableName", tableName);
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            string columnName = reader.GetString(0);
                            if (excludedColumns.Contains(columnName, StringComparer.OrdinalIgnoreCase))
                                return true;
                        }
                    }
                }
            }
            catch (Exception)
            {
                return false; // If an error occurs, assume table doesn't have the columns.
            }
            return false;
        }

        private void ExportTableToJson(SqlConnection conn, string dbName, string tableName, string databaseFolder, StreamWriter logWriter)
        {
            int recordCount = 0;
            try
            {
                string filePath = Path.Combine(databaseFolder, $"{tableName}.json");

                using (StreamWriter file = new StreamWriter(filePath))
                using (JsonTextWriter writer = new JsonTextWriter(file))
                {
                    writer.Formatting = Newtonsoft.Json.Formatting.Indented;
                    writer.WriteStartArray();

                    using (SqlCommand cmd = new SqlCommand($"SELECT * FROM {tableName}", conn))
                    {
                        cmd.CommandTimeout = 900; //300 5 minutes
                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                Dictionary<string, object> row = new Dictionary<string, object>();
                                for (int i = 0; i < reader.FieldCount; i++)
                                {
                                    row[reader.GetName(i)] = reader.IsDBNull(i) ? null : reader.GetValue(i);
                                }

                                Newtonsoft.Json.JsonSerializer serializer = new Newtonsoft.Json.JsonSerializer();
                                serializer.Serialize(writer, row);
                                recordCount++;
                            }
                        }
                    }

                    writer.WriteEndArray();
                }

                logWriter.WriteLine($"[SUCCESS] {dbName}.{tableName} exported - {recordCount} records.");
            }
            catch (Exception ex)
            {
                logWriter.WriteLine($"ERROR exporting {dbName}.{tableName}: {ex.Message}");
            }
        }

        private void UpdateProgress(int percentage, string message)
        {
            if (progressBarExport.InvokeRequired || lblProgress.InvokeRequired)
            {
                progressBarExport.Invoke(new Action(() =>
                {
                    progressBarExport.Value = percentage;
                    lblProgress.Text = message;
                }));
            }
            else
            {
                progressBarExport.Value = percentage;
                lblProgress.Text = message;
            }
        }

        //Auto DB which only input servername
        //private void ExportAllDatabases(string targetLocation)
        //{
        //    try
        //    {
        //        string serverName = "NTBK51";

        //        string timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
        //        string exportFolder = Path.Combine(targetLocation, $"Export_{timestamp}");
        //        Directory.CreateDirectory(exportFolder);

        //        Console.WriteLine($"Using Export Folder: {exportFolder}");

        //        string logFolder = Path.Combine(targetLocation, "LogFile");
        //        Directory.CreateDirectory(logFolder);
        //        string logFilePath = Path.Combine(logFolder, $"Log_{DateTime.Now:yyyyMMdd_HHmm}.txt");

        //        // Retrieve database
        //        List<string> databases = new List<string>();
        //        using (SqlConnection conn = new SqlConnection($"Data Source={serverName};Integrated Security=True"))
        //        {
        //            conn.Open();
        //            using (SqlCommand cmd = new SqlCommand("SELECT name FROM sys.databases WHERE database_id > 4", conn)) // Exclude system DBs
        //            using (SqlDataReader reader = cmd.ExecuteReader())
        //            {
        //                while (reader.Read())
        //                {
        //                    databases.Add(reader.GetString(0));
        //                }
        //            }

        //        }

        //        //log file
        //        using (StreamWriter logWriter = new StreamWriter(logFilePath, true))
        //        {
        //            logWriter.WriteLine($"EXPORT STARTED: {DateTime.Now}");
        //            logWriter.WriteLine($"Target Folder: {exportFolder}");
        //            logWriter.WriteLine(new string('-', 80));

        //            foreach (string dbName in databases)
        //            {
        //                ExportDatabase(exportFolder, serverName, dbName, logWriter);
        //            }

        //            logWriter.WriteLine($"EXPORT COMPLETED: {DateTime.Now}");
        //        }

        //        MessageBox.Show("Export completed successfully!", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
        //    }
        //    catch (Exception ex)
        //    {
        //        File.AppendAllText(Path.Combine(targetLocation, "LogFile", "ErrorLog.txt"), $"{DateTime.Now}: {ex.Message}\n");
        //        MessageBox.Show($"Error exporting databases: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        //    }

        //}

        //private void ExportDatabase(string exportFolder, string serverName, string dbName, StreamWriter logWriter)
        //{
        //    try
        //    {
        //        string connectionString = $"Data Source={serverName};Initial Catalog={dbName};Integrated Security=True";
        //        string databaseFolder = Path.Combine(exportFolder, dbName);
        //        Directory.CreateDirectory(databaseFolder);

        //        using (SqlConnection conn = new SqlConnection(connectionString))
        //        {
        //            conn.Open();

        //            // Get only tables, excluding views
        //            DataTable tables = conn.GetSchema("Tables");

        //            string[] excludeTables = { "demas", "dservice", "egrpchge" };

        //            // Progress Bar, Filter tables (excluding specific ones)
        //            List<string> filteredTables = tables.AsEnumerable()
        //             .Where(row => row["TABLE_TYPE"].ToString() == "BASE TABLE") // Exclude Views
        //             .Select(row => row["TABLE_NAME"].ToString())
        //             .ToList();

        //            int totalTables = filteredTables.Count;
        //            progressBarExport.Minimum = 0;
        //            progressBarExport.Maximum = totalTables;
        //            progressBarExport.Value = 0;

        //            int currentTableIndex = 0;

        //            foreach (string tableName in filteredTables)
        //            {
        //                DateTime startExecution = DateTime.Now;
        //                logWriter.WriteLine($"[{startExecution:yyyy-MM-dd HH:mm:ss}] START: Exporting {dbName}.{tableName}");

        //                int recordCount = ExportTableToJson(conn, tableName, databaseFolder);

        //                DateTime completeExecution = DateTime.Now;
        //                TimeSpan duration = completeExecution - startExecution;

        //                logWriter.WriteLine($"[{completeExecution:yyyy-MM-dd HH:mm:ss}] COMPLETE: {dbName}.{tableName} exported");
        //                logWriter.WriteLine($"  - Records Exported: {recordCount}");
        //                logWriter.WriteLine($"  - Processing Time: {duration.TotalSeconds} seconds");
        //                logWriter.WriteLine($"  - TargetPath: {databaseFolder}\\{tableName}.json");
        //                logWriter.WriteLine(new string('-', 80));

        //                // Update progress bar and label
        //                currentTableIndex++;
        //                progressBarExport.Value = currentTableIndex;

        //                // Show percentage
        //                lblProgress.Text = $"Progress: {((double)currentTableIndex / totalTables * 100):0.0}%";
        //                lblProgress.Refresh(); // Force UI update
        //            }
        //        }
        //    }
        //    catch (Exception ex)
        //    {
        //        logWriter.WriteLine($"ERROR exporting {dbName}: {ex.Message}");
        //    }
        //}

        //private int ExportTableToJson(SqlConnection conn, string tableName, string databaseFolder)
        //{
        //    int recordCount = 0;

        //    try
        //    {
        //        string filePath = Path.Combine(databaseFolder, $"{tableName}.json");

        //        using (StreamWriter file = new StreamWriter(filePath))
        //        using (JsonTextWriter writer = new JsonTextWriter(file))
        //        {
        //            writer.Formatting = Newtonsoft.Json.Formatting.Indented;
        //            writer.WriteStartArray();

        //            using (SqlCommand cmd = new SqlCommand($"SELECT top 1000 * FROM {tableName}", conn))
        //            {
        //                cmd.CommandTimeout = 600; //300 means 5 minutes
        //                using (SqlDataReader reader = cmd.ExecuteReader())
        //                {
        //                    while (reader.Read())
        //                    {
        //                        Dictionary<string, object> row = new Dictionary<string, object>();
        //                        for (int i = 0; i < reader.FieldCount; i++)
        //                        {
        //                            row[reader.GetName(i)] = reader.IsDBNull(i) ? null : reader.GetValue(i);
        //                        }

        //                        Newtonsoft.Json.JsonSerializer serializer = new Newtonsoft.Json.JsonSerializer();
        //                        serializer.Serialize(writer, row);
        //                        recordCount++;
        //                    }
        //                }
        //            }

        //            writer.WriteEndArray();
        //        }

        //        Console.WriteLine($"Exported: {filePath} | Records: {recordCount}");
        //    }
        //    catch (Exception ex)
        //    {
        //        Console.WriteLine($"Error exporting {tableName}: {ex.Message}");
        //    }

        //    return recordCount;
        //}

        #endregion Export

        private void FileSyncApp_Load(object sender, EventArgs e)
        {

        }
    }
}
