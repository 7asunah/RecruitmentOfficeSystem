using Microsoft.Reporting.WinForms;
using System;
using System.Data;
using System.Data.SqlClient;
using System.Windows.Forms;
using Npgsql;

namespace RecruitmentOfficeSystem
{
    public partial class ReportsForm : Form
    {
        string connectionString =
                            "Host=db.cpkbrmjiomjgdnnotbnb.supabase.co;" +
                            "Port=5432;" +
                            "Database=postgres;" +
                            "Username=postgres;" +
                            "Password=@@@R19ec27@@@;" +
                            "SSL Mode=Require;" +
                            "Trust Server Certificate=true;";
        public ReportsForm()
        {
            InitializeComponent();
        }

        private void ReportsForm_Load(object sender, EventArgs e)
        {
            // لا شيء هنا، لن يتم تحميل أي تقرير تلقائيًا
        }

        // ====================== العملاء ======================
        private void btnClientReport_Click(object sender, EventArgs e)
        {
            if (SharedData.FilteredClientsData != null && SharedData.FilteredClientsData.Rows.Count > 0)
            {
                LoadClientReport(SharedData.FilteredClientsData);
                SharedData.FilteredClientsData = null;
            }
            else
            {
                DataTable dt = new DataTable();
                using (var conn = new NpgsqlConnection(connectionString))
                {
                    string query = @"
                        SELECT 
    clientid,
    fullname,
    nationalid,
    phonenumber,
    notes
FROM clients
ORDER BY clientid DESC
                    ";

                    using (var cmd = new NpgsqlCommand(query, conn))
                    using (var adapter = new NpgsqlDataAdapter(cmd))
                    {
                        conn.Open();
                        adapter.Fill(dt);
                        conn.Close();
                    }
                    LoadClientReport(dt);
                }
            }
        }

        private void LoadClientReport(DataTable dt)
        {
            reportViewer1.LocalReport.DataSources.Clear();
            reportViewer1.LocalReport.ReportPath = "Clintreport.rdlc";
            reportViewer1.LocalReport.DataSources.Add(new ReportDataSource("DataSet1", dt));
            reportViewer1.ProcessingMode = ProcessingMode.Local; // Local أو Remote حسب تقريرك
            reportViewer1.ZoomMode = ZoomMode.PageWidth;        // عرض بعرض الصفحة
            reportViewer1.SetDisplayMode(DisplayMode.PrintLayout);
            reportViewer1.RefreshReport();
        }

        // ====================== المندوبين ======================
        private void btnRepresentativeReport_Click(object sender, EventArgs e)
        {
            if (SharedData.FilteredRepresentativesData != null && SharedData.FilteredRepresentativesData.Rows.Count > 0)
            {
                LoadRepresentativeReport(SharedData.FilteredRepresentativesData);
                SharedData.FilteredRepresentativesData = null;
            }
            else
            {
                DataTable dt = new DataTable();
                using (var conn = new NpgsqlConnection(connectionString))
                {
                    string query = @"
                        SELECT 
                            r.representativeid,
                            r.fullname,
                            r.phonenumber,
                            r.notes,
                            COALESCE(COUNT(w.workerid),0) AS workerscount
                        FROM public.representatives r
                        LEFT JOIN public.workers w ON r.representativeid = w.representativeid
                        GROUP BY r.representativeid, r.fullname, r.phonenumber, r.notes
                        ORDER BY r.representativeid DESC
                    ";

                    using (var cmd = new NpgsqlCommand(query, conn))
                    using (var adapter = new NpgsqlDataAdapter(cmd))
                    {
                        conn.Open();
                        adapter.Fill(dt);
                        conn.Close();
                    }
                    LoadRepresentativeReport(dt);
                }
            }
        }

        private void LoadRepresentativeReport(DataTable dt)
        {
            reportViewer1.LocalReport.DataSources.Clear();
            reportViewer1.LocalReport.ReportPath = "Resentativesreport.rdlc";
            reportViewer1.LocalReport.DataSources.Add(new ReportDataSource("DataSet2", dt));
            reportViewer1.ProcessingMode = ProcessingMode.Local; // Local أو Remote حسب تقريرك
            reportViewer1.ZoomMode = ZoomMode.PageWidth;        // عرض بعرض الصفحة
            reportViewer1.SetDisplayMode(DisplayMode.PrintLayout);
            reportViewer1.RefreshReport();
        }

        // ====================== العمالة ======================
        private void btnWorkerReport_Click(object sender, EventArgs e)
        {
            if (SharedData.FilteredWorkersData != null && SharedData.FilteredWorkersData.Rows.Count > 0)
            {
                LoadWorkerReport(SharedData.FilteredWorkersData);
                SharedData.FilteredWorkersData = null;
            }
            else
            {
                DataTable dt = new DataTable();
                using (var conn = new NpgsqlConnection(connectionString))
                {
                    string query = @"
                        SELECT 
                        w.workerid, w.fullname, w.passportnumber, w.visanumber, w.notes,
                        r.fullname AS representativename,
                        j.title AS jobtitle,
                        n.name AS nationality,
                        CASE WHEN EXISTS (SELECT 1 FROM public.contracts c WHERE c.workerid = w.workerid) THEN 'نعم' ELSE 'لا' END AS hascontract
                    FROM public.workers w
                    LEFT JOIN public.representatives r ON w.representativeid = r.representativeid
                    LEFT JOIN public.jobs j ON w.jobid = j.jobid
                    LEFT JOIN public.nationalities n ON w.nationalityid = n.nationalityid
                    ORDER BY w.workerid DESC;
                    ";

                    using (var cmd = new NpgsqlCommand(query, conn))
                    using (var adapter = new NpgsqlDataAdapter(cmd))
                    {
                        conn.Open();
                        adapter.Fill(dt);
                        conn.Close();
                    }
                }
                    LoadWorkerReport(dt);
            }
        }

        private void LoadWorkerReport(DataTable dt)
        {
            reportViewer1.LocalReport.DataSources.Clear();
            reportViewer1.LocalReport.ReportPath = "Workersreport.rdlc";
            reportViewer1.LocalReport.DataSources.Add(new ReportDataSource("DataSet10", dt));
            reportViewer1.ProcessingMode = ProcessingMode.Local; // Local أو Remote حسب تقريرك
            reportViewer1.ZoomMode = ZoomMode.PageWidth;        // عرض بعرض الصفحة
            reportViewer1.SetDisplayMode(DisplayMode.PrintLayout);
            reportViewer1.RefreshReport();
        }

        // ====================== العقود ======================
        private void btnContractReport_Click(object sender, EventArgs e)
        {
            if (SharedData.FilteredContractsData != null && SharedData.FilteredContractsData.Rows.Count > 0)
            {
                LoadContractReport(SharedData.FilteredContractsData);
                SharedData.FilteredContractsData = null;
            }
            else
            {
                DataTable dt = new DataTable();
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
                    LoadContractReport(dt);
                }
            }
        }

        private void LoadContractReport(DataTable dt)
        {
            reportViewer1.LocalReport.DataSources.Clear();
            reportViewer1.LocalReport.ReportPath = "Contractreport .rdlc";
            reportViewer1.LocalReport.DataSources.Add(new ReportDataSource("DataSet4", dt));
            reportViewer1.ProcessingMode = ProcessingMode.Local; // Local أو Remote حسب تقريرك
            reportViewer1.ZoomMode = ZoomMode.PageWidth;        // عرض بعرض الصفحة
            reportViewer1.SetDisplayMode(DisplayMode.PrintLayout);
            reportViewer1.RefreshReport();
        }

        // ====================== المدفوعات ======================
        private void btnPaymentReport_Click(object sender, EventArgs e)
        {
            if (SharedData.FilteredPaymentsData != null && SharedData.FilteredPaymentsData.Rows.Count > 0)
            {
                LoadPaymentReport(SharedData.FilteredPaymentsData);
                SharedData.FilteredPaymentsData = null;
            }
            else
            {
                DataTable dt = new DataTable();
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
                    LoadPaymentReport(dt);
                }
            }
        }

        private void LoadPaymentReport(DataTable dt)
        {
            reportViewer1.LocalReport.DataSources.Clear();
            reportViewer1.LocalReport.ReportPath = "Paymentreport.rdlc";
            reportViewer1.LocalReport.DataSources.Add(new ReportDataSource("DataSet6", dt));
            reportViewer1.ProcessingMode = ProcessingMode.Local; // Local أو Remote حسب تقريرك
            reportViewer1.ZoomMode = ZoomMode.PageWidth;        // عرض بعرض الصفحة
            reportViewer1.SetDisplayMode(DisplayMode.PrintLayout);
            reportViewer1.RefreshReport();
        }

        // ====================== الوصولات ======================
        private void btnArrivalReport_Click(object sender, EventArgs e)
        {
            if (SharedData.FilteredArrivalsData != null && SharedData.FilteredArrivalsData.Rows.Count > 0)
            {
                LoadArrivalReport(SharedData.FilteredArrivalsData);
                SharedData.FilteredArrivalsData = null;
            }
            else
            {
                DataTable dt = new DataTable();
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
                    LoadArrivalReport(dt);
                }
            }
        }

        private void LoadArrivalReport(DataTable dt)
        {
            reportViewer1.LocalReport.DataSources.Clear();
            reportViewer1.LocalReport.ReportPath = "Ariverport .rdlc";
            reportViewer1.LocalReport.DataSources.Add(new ReportDataSource("DataSet5", dt));
            reportViewer1.ProcessingMode = ProcessingMode.Local; // Local أو Remote حسب تقريرك
            reportViewer1.ZoomMode = ZoomMode.PageWidth;        // عرض بعرض الصفحة
            reportViewer1.SetDisplayMode(DisplayMode.PrintLayout);
            reportViewer1.RefreshReport();
        }

        // ====================== حفظ التقرير ======================
        private void btnSave_Click(object sender, EventArgs e)
        {
            try
            {
                if (reportViewer1.LocalReport == null)
                {
                    MessageBox.Show("الرجاء تحميل التقرير أولاً قبل الحفظ.", "تنبيه", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                using (SaveFileDialog saveFileDialog = new SaveFileDialog())
                {
                    saveFileDialog.Filter = "ملفات PDF (*.pdf)|*.pdf";
                    saveFileDialog.Title = "اختر مكان حفظ التقرير";
                    saveFileDialog.FileName = "تقرير.pdf";

                    if (saveFileDialog.ShowDialog() == DialogResult.OK)
                    {
                        string mimeType, encoding, extension;
                        string[] streamIds;
                        Warning[] warnings;

                        byte[] bytes = reportViewer1.LocalReport.Render(
                            "PDF", null, out mimeType, out encoding, out extension,
                            out streamIds, out warnings);

                        System.IO.File.WriteAllBytes(saveFileDialog.FileName, bytes);

                        MessageBox.Show("تم حفظ التقرير بنجاح في:\n" + saveFileDialog.FileName,
                            "تم الحفظ", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("حدث خطأ أثناء حفظ التقرير:\n" + ex.Message,
                    "خطأ", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void button7_Click(object sender, EventArgs e)
        {
            if (SharedData.FilteredBondsData != null && SharedData.FilteredBondsData.Rows.Count > 0)
            {
                LoadArrivalReport(SharedData.FilteredBondsData);
                SharedData.FilteredBondsData = null;
            }
            else
            {
                DataTable dt = new DataTable();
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
                    LoadBondsReport(dt);
            }
        }

        private void LoadBondsReport(DataTable dt)
        {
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
