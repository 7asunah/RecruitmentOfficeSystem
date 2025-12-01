using Microsoft.Reporting.WinForms;
using Microsoft.ReportingServices.Diagnostics.Internal;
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
using Npgsql; // بدل SqlClient


namespace RecruitmentOfficeSystem
{
    public partial class ReportsForm2 : Form
    {
        string connectionString =
                    "Host=db.cpkbrmjiomjgdnnotbnb.supabase.co;" +
                    "Port=5432;" +
                    "Database=postgres;" +
                    "Username=postgres;" +
                    "Password=@@@R19ec27@@@;" +
                    "SSL Mode=Require;" +
                    "Trust Server Certificate=true;";


        public ReportsForm2()
        {
            InitializeComponent();
        }

        private void ReportsForm2_Load(object sender, EventArgs e)
        {

            LoadContractReport();
        }

        private void LoadContractReport()
        {
            DataTable dt;

            if (SharedData.FilteredContractsData != null)
            {
                dt = SharedData.FilteredContractsData;
                SharedData.FilteredContractsData = null;
            }
            else
            {
                dt = new DataTable();
                using (var conn = new NpgsqlConnection(connectionString))
                {
                    string query = @"
                        SELECT 
                            c.contractid AS ContractNumber,
                            cl.fullname AS ClientName,
                            cl.nationalid AS ClientNationalID,
                            cl.phonenumber AS ClientPhone,
                            w.fullname AS WorkerName,
                            w.passportnumber AS WorkerPassport,
                            n.name AS WorkerNationality,
                            w.visanumber AS VisaNumber,
                            j.title AS WorkerJobTitle,
                            c.recruitmentfee,
                            c.visafee,
                            c.servicefee,
                            c.totalamount,
                            c.paidamount,
                            c.requeststatus AS ContractStatus,
                            c.contractdate,
                            c.notes AS ContractNotes,
                            c.operationtime
                        FROM contracts c
                        INNER JOIN clients cl ON c.clientid = cl.clientid
                        INNER JOIN workers w ON c.workerid = w.workerid
                        LEFT JOIN nationalities n ON w.nationalityid = n.nationalityid
                        LEFT JOIN jobs j ON w.jobid = j.jobid
                        ORDER BY c.contractid;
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
            reportViewer1.LocalReport.ReportPath = "Contractreport .rdlc";
            reportViewer1.LocalReport.DataSources.Add(new ReportDataSource("DataSet4", dt));
            reportViewer1.ProcessingMode = ProcessingMode.Local;
            reportViewer1.ZoomMode = ZoomMode.PageWidth;
            reportViewer1.SetDisplayMode(DisplayMode.PrintLayout);
            reportViewer1.RefreshReport();
        }
    }
}
