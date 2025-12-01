using Microsoft.Reporting.WinForms;
using System;
using System.Data;
using System.Windows.Forms;
using Npgsql;

namespace RecruitmentOfficeSystem
{
    public partial class ReportForm5 : Form
    {
        string connectionString =
            "Host=db.cpkbrmjiomjgdnnotbnb.supabase.co;" +
            "Port=5432;" +
            "Database=postgres;" +
            "Username=postgres;" +
            "Password=@@@R19ec27@@@;" +
            "SSL Mode=Require;" +
            "Trust Server Certificate=true;";

        public ReportForm5()
        {
            InitializeComponent();
        }

        private void ReportForm5_Load(object sender, EventArgs e)
        {
            LoadBondsReport();
        }

        private void LoadBondsReport()
        {
            DataTable dt;

            if (SharedData.FilteredPaymentsData != null)
            {
                dt = SharedData.FilteredPaymentsData;
                SharedData.FilteredPaymentsData = null;
            }
            else
            {
                dt = new DataTable();
                using (var conn = new NpgsqlConnection(connectionString))
                {
                    string query = @"
                        SELECT id, type, amunt, transtype, handler, recep, date, note
                    FROM bonds ORDER BY id ASC
                    ";

                    using (var cmd = new NpgsqlCommand(query, conn))
                    using (var adapter = new NpgsqlDataAdapter(cmd))
                    {
                        conn.Open();
                        adapter.Fill(dt);
                        conn.Close();
                    }
                }
            }

            reportViewer1.LocalReport.DataSources.Clear();
            reportViewer1.LocalReport.ReportPath = "Bonds.rdlc";
            reportViewer1.LocalReport.DataSources.Add(new ReportDataSource("DataSet15", dt));
            reportViewer1.ProcessingMode = ProcessingMode.Local; // Local أو Remote حسب تقريرك
            reportViewer1.ZoomMode = ZoomMode.PageWidth;        // عرض بعرض الصفحة
            reportViewer1.SetDisplayMode(DisplayMode.PrintLayout);
            reportViewer1.RefreshReport();
        }
    }
}
