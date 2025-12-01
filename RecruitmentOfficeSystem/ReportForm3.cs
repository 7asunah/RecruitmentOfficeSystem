using Microsoft.Reporting.WinForms;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using Npgsql;

namespace RecruitmentOfficeSystem
{
    public partial class ReportForm3 : Form
    {

        string connectionString =
            "Host=db.cpkbrmjiomjgdnnotbnb.supabase.co;" +
            "Port=5432;" +
            "Database=postgres;" +
            "Username=postgres;" +
            "Password=@@@R19ec27@@@;" +
            "SSL Mode=Require;" +
            "Trust Server Certificate=true;";
        public ReportForm3()
        {
            InitializeComponent();
        }

        private void ReportForm3_Load(object sender, EventArgs e)
        {

            LoadArrivaeReport();
        }

        private void LoadArrivaeReport()
        {
            DataTable dt;

            if (SharedData.FilteredArrivalsData != null)
            {
                dt = SharedData.FilteredArrivalsData;
                SharedData.FilteredArrivalsData = null;
            }
            else
            {
                dt = new DataTable();
                using (var conn = new NpgsqlConnection(connectionString))
                {
                    string query = @"
                        SELECT 
                            a.arrivalid AS ArrivalID,
                            c.contractid AS ContractID,
                            cl.fullname AS ClientName,
                            w.fullname AS WorkerName,
                            a.arrivalday AS ArrivalDay,
                            a.arrivaltime AS ArrivalTime,
                            a.airport AS Airport,
                            a.flightnumber AS FlightNumber,
                            a.arrivalstatus AS ArrivalStatus,
                            a.note AS ArrivalNote,
                            a.operationtime AS OperationTime
                        FROM arrivals a
                        INNER JOIN contracts c ON a.contractid = c.contractid
                        INNER JOIN clients cl ON c.clientid = cl.clientid
                        INNER JOIN workers w ON c.workerid = w.workerid
                        ORDER BY a.arrivalday, a.arrivaltime;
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
            reportViewer1.LocalReport.ReportPath = "Ariverport .rdlc"; // بدون مسافة
            reportViewer1.LocalReport.DataSources.Add(new ReportDataSource("DataSet5", dt));
            reportViewer1.ProcessingMode = ProcessingMode.Local;
            reportViewer1.ZoomMode = ZoomMode.PageWidth;
            reportViewer1.SetDisplayMode(DisplayMode.PrintLayout);
            reportViewer1.RefreshReport();
        }
    }
}
