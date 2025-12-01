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
using Npgsql;

namespace RecruitmentOfficeSystem
{
    public partial class ReportForm4 : Form
    {
        string connectionString =
                    "Host=db.cpkbrmjiomjgdnnotbnb.supabase.co;" +
                    "Port=5432;" +
                    "Database=postgres;" +
                    "Username=postgres;" +
                    "Password=@@@R19ec27@@@;" +
                    "SSL Mode=Require;" +
                    "Trust Server Certificate=true;";
        public ReportForm4()
        {
            InitializeComponent();
        }

        private void ReportForm4_Load(object sender, EventArgs e)
        {
            LoadPaymentsReport();
        }

        private void LoadPaymentsReport()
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
                        SELECT 
                            p.paymentid AS PaymentID,
                            c.contractid AS ContractID,
                            'رقم العقد: ' || c.contractid AS ContractDisplay, -- || بدل +
                            p.amount,
                            p.amounttype,
                            p.recipient,
                            p.handler,
                            wlt.description,
                            p.paymenttype,
                            p.paymentmethod,
                            p.paymentdate,
                            p.operationtime,
                            wlt.notes,
                            p.fromwallet
                        FROM payments p
                        LEFT JOIN wallet wlt ON p.paymentid = wlt.paymentid
                        LEFT JOIN contracts c ON p.contractid = c.contractid
                        LEFT JOIN clients cl ON c.clientid = cl.clientid
                        LEFT JOIN workers w ON c.workerid = w.workerid;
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
            reportViewer1.LocalReport.ReportPath = "Paymentreport.rdlc";
            reportViewer1.LocalReport.DataSources.Add(new ReportDataSource("DataSet6", dt));
            reportViewer1.ProcessingMode = ProcessingMode.Local;
            reportViewer1.ZoomMode = ZoomMode.PageWidth;
            reportViewer1.SetDisplayMode(DisplayMode.PrintLayout);
            reportViewer1.RefreshReport();
        }
    }
}
