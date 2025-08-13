using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using System.Configuration;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

using static System.Windows.Forms.VisualStyles.VisualStyleElement;

namespace Vfs.NewUIUploadSync
{
    public partial class FileSyncImport : Form
    {
        public FileSyncImport()
        {
            InitializeComponent();
            txtSourceDir.ReadOnly = true; // Prevent typing
            txtSourceDir.TabStop = false; // Prevent tab navigation
            txtSourceDir.GotFocus += (s, args) => this.ActiveControl = null; // Prevent focus

            // txtTargetDir.ReadOnly = true;
            // txtTargetDir.TabStop = false;
            // txtTargetDir.GotFocus += (s, args) => this.ActiveControl = null; 
        }

        private void btnBack_MainForm_Click(object sender, EventArgs e)
        {
            this.Close();
        }

        //    #region Import
        //    private void btnBrowseSource_Click_1(object sender, EventArgs e)
        //    {
        //        using (FolderBrowserDialog folderDialog = new FolderBrowserDialog())
        //        {
        //            if (folderDialog.ShowDialog() == DialogResult.OK)
        //            {
        //                txtSourceDir.Text = folderDialog.SelectedPath;
        //            }
        //        }
        //    }

        //private void btnBrowseTarget_Click_1(object sender, EventArgs e)
        //{
        //    using (FolderBrowserDialog folderDialog = new FolderBrowserDialog())
        //    {
        //        if (folderDialog.ShowDialog() == DialogResult.OK)
        //        {
        //            txtTargetDir.Text = folderDialog.SelectedPath;
        //        }
        //    }
        //}
        //private void btnStartSync_Click_1(object sender, EventArgs e)
        //{
        //    string sourceDirectory = txtSourceDir.Text;
        //    string targetDirectory = txtTargetDir.Text;

        //    if (string.IsNullOrWhiteSpace(sourceDirectory) || string.IsNullOrWhiteSpace(targetDirectory))
        //    {
        //        MessageBox.Show("Please select both Source Destination and Target Location.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        //        return;
        //    }

        //    if (!Directory.Exists(sourceDirectory))
        //    {
        //        MessageBox.Show("The selected Source Directory Destination does not exist.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        //        return;
        //    }

        //    if (!Directory.Exists(targetDirectory))
        //    {
        //        Directory.CreateDirectory(targetDirectory);
        //    }

        //    SyncFiles(sourceDirectory, targetDirectory);
        //    MessageBox.Show("Import Completed!", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
        //    Console.WriteLine("Import completed.");
        //}

        //    private void SyncFiles(string sourceDirectory, string targetDirectory)
        //    {
        //        DirectoryInfo directoryInfo = new DirectoryInfo(sourceDirectory);
        //        FileInfo[] files = directoryInfo.GetFiles("*.*", SearchOption.AllDirectories);

        //        foreach (FileInfo fileInfo in files)
        //        {
        //            string targetFilePath = Path.Combine(targetDirectory, fileInfo.Name);

        //            if (File.Exists(targetFilePath))
        //            {
        //                File.SetAttributes(targetFilePath, FileAttributes.Normal);
        //            }

        //            fileInfo.CopyTo(targetFilePath, true);
        //            Console.WriteLine($"File synced: {fileInfo.Name}");
        //        }
        //    }
        //#endregion Import

        private void btnBrowse_Click_1(object sender, EventArgs e)
        {
            using (FolderBrowserDialog fbd = new FolderBrowserDialog())
            {
                if (fbd.ShowDialog() == DialogResult.OK)
                {
                    txtSourceDir.Text = fbd.SelectedPath;
                }
            }
        }

        //Import Function
        private async void btnImport_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtSourceDir.Text))
            {
                MessageBox.Show("Please select a source folder to import.");
                return;
            }

            btnImport.Enabled = false;
            progressBar1.Value = 0;
            lblProgress.Text = "Starting import...";

            string sourcePath = txtSourceDir.Text;

            await Task.Run(() => ImportDatabase(sourcePath));

            btnImport.Enabled = true;
            lblProgress.Text = "Import completed!";
        }

        private void ImportDatabase(string sourcePath)
        {
            try
            {
                string[] dbFolders = Directory.GetDirectories(sourcePath);
                var connectionStrings = ConfigurationManager.ConnectionStrings;

                using (StreamWriter logWriter = new StreamWriter(Path.Combine(sourcePath, "ImportLog.txt"), true))
                {
                    logWriter.WriteLine($"IMPORT STARTED: {DateTime.Now}");
                    logWriter.WriteLine($"Source Folder: {sourcePath}");
                    logWriter.WriteLine(new string('-', 80));

                    int totalFiles = Directory.GetFiles(sourcePath, "*.json", SearchOption.AllDirectories).Length;
                    int processedFiles = 0;

                    foreach (string dbFolder in dbFolders)
                    {
                        string dbName = Path.GetFileName(dbFolder);
                        var connection = connectionStrings[dbName];

                        if (connection != null)
                        {
                            string connString = connection.ConnectionString;
                            string[] tableFiles = Directory.GetFiles(dbFolder, "*.json");

                            foreach (string tableFile in tableFiles)
                            {
                                string tableName = Path.GetFileNameWithoutExtension(tableFile);
                                using (SqlConnection conn = new SqlConnection(connString))
                                {
                                    conn.Open();
                                    ImportTableFromJson(conn, dbName, tableName, tableFile, logWriter);
                                }
                                processedFiles++;
                                int progress = (processedFiles * 100) / totalFiles;
                                Invoke((Action)(() => progressBar1.Value = progress));
                                Invoke((Action)(() => lblProgress.Text = $"Importing {dbName}.{tableName}... {progress}%"));
                            }
                        }
                        else
                        {
                            logWriter.WriteLine($"[ERROR] No connection string found for {dbName}. Skipping...");
                        }
                    }

                    logWriter.WriteLine($"IMPORT COMPLETED: {DateTime.Now}");
                    logWriter.WriteLine(new string('-', 80));
                }

                MessageBox.Show("Import completed successfully!", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error importing data: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        //Insert to DB, duplicate data also insert
        //private void ImportTableFromJson(string connectionString, string dbName, string tableName, string filePath, StreamWriter logWriter)
        //{
        //    try
        //    {
        //        string jsonData = File.ReadAllText(filePath);
        //        DataTable dataTable = JsonConvert.DeserializeObject<DataTable>(jsonData);

        //        using (SqlConnection conn = new SqlConnection(connectionString))
        //        {
        //            conn.Open();
        //            using (SqlBulkCopy bulkCopy = new SqlBulkCopy(conn))
        //            {
        //                bulkCopy.DestinationTableName = tableName;
        //                bulkCopy.WriteToServer(dataTable);
        //            }
        //        }

        //        logWriter.WriteLine($"[SUCCESS] {dbName}.{tableName} imported - {dataTable.Rows.Count} records.");
        //    }
        //    catch (Exception ex)
        //    {
        //        logWriter.WriteLine($"[ERROR] Importing {dbName}.{tableName}: {ex.Message}");
        //    }
        //} 

       private void ImportTableFromJson(SqlConnection conn, string dbName, string tableName, string tableFile, StreamWriter logWriter)
        {
            try
            {
                string jsonData = File.ReadAllText(tableFile);
                JArray records = JArray.Parse(jsonData);

                using (SqlTransaction transaction = conn.BeginTransaction())
                {
                    foreach (JObject record in records)
                    {
                        List<string> columnNames = new List<string>();
                        List<string> paramNames = new List<string>();
                        List<SqlParameter> parameters = new List<SqlParameter>();

                    foreach (var property in record.Properties())
                    {
                    string columnName = property.Name;
                    object columnValue = property.Value.Type == JTokenType.Null ? DBNull.Value : ((JValue)property.Value).Value;

                    columnNames.Add(columnName);
                    paramNames.Add("@" + columnName);
                    parameters.Add(new SqlParameter("@" + columnName, columnValue ?? DBNull.Value));
                    }

                     string sqlQuery = $"INSERT INTO {tableName} ({string.Join(", ", columnNames)}) VALUES ({string.Join(", ", paramNames)})";
                
                    using (SqlCommand cmd = new SqlCommand(sqlQuery, conn, transaction))
                    {
                    cmd.Parameters.AddRange(parameters.ToArray());
                    cmd.ExecuteNonQuery();
                    }

                    }

                    transaction.Commit();
                }

             logWriter.WriteLine($"[SUCCESS] {dbName}.{tableName} imported - {records.Count} records.");
            }
            catch (Exception ex)
            {
                logWriter.WriteLine($"[ERROR] Importing {dbName}.{tableName}: {ex.Message}");
            }
        }
        private List<string> GetPrimaryKeyColumns(SqlConnection conn, string tableName)
        {
            List<string> primaryKeys = new List<string>();

            try
            {
                using (SqlCommand cmd = new SqlCommand(@"
            SELECT COLUMN_NAME 
            FROM INFORMATION_SCHEMA.KEY_COLUMN_USAGE 
            WHERE TABLE_NAME = @TableName AND CONSTRAINT_NAME IN 
            (SELECT CONSTRAINT_NAME FROM INFORMATION_SCHEMA.TABLE_CONSTRAINTS WHERE CONSTRAINT_TYPE = 'PRIMARY KEY')", conn))
                {
                    cmd.Parameters.AddWithValue("@TableName", tableName);
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            primaryKeys.Add(reader.GetString(0));
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[ERROR] Unable to retrieve primary keys for {tableName}: {ex.Message}");
            }

            return primaryKeys;
        }



    }
}
