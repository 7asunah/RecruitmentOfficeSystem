using Microsoft.Reporting.WinForms;
using System;
using System.Data;
using System.Data.SqlClient;
using System.Windows.Forms;
using Npgsql;   // ← المهم


namespace RecruitmentOfficeSystem
{
    public partial class manageclintform : Form
    {
        string connectionString =
"Host=db.cpkbrmjiomjgdnnotbnb.supabase.co;" +
    "Port=5432;" +
    "Database=postgres;" +
    "Username=postgres;" +
    "Password=@@@R19ec27@@@;" +
    "SSL Mode=Require;" +
    "Trust Server Certificate=true;";
        DataTable clientsTable = new DataTable();
        private System.Windows.Forms.Timer timer2;
        private bool isEditing = false; // هذا لمنع التحديث أثناء التعديل
        private int refreshIntervalMs = 10000; // الوقت بالمللي ثانية (10 ثواني)


        public manageclintform()
        {
            InitializeComponent();
            timer2 = new System.Windows.Forms.Timer();
            timer2.Interval = refreshIntervalMs;  // كل 10 ثواني
            timer2.Tick += Timer2_Tick;           // عند كل Tick ينفذ الدالة Timer2_Tick
            timer2.Start();                        // تشغيل التايمر


        }

        private void Timer2_Tick(object sender, EventArgs e)
        {
            if (isEditing) return; // المستخدم يقوم بالتعديل

            // 🔹 حفظ الصف المحدد قبل التحديث
            int? selectedId = null;
            if (dataGridViewClints.CurrentRow != null && dataGridViewClints.CurrentRow.Cells["clientid"].Value != DBNull.Value)
            {
                selectedId = Convert.ToInt32(dataGridViewClints.CurrentRow.Cells["clientid"].Value);
            }

            timer2.Stop();
            try
            {
                LoadClients();

                // 🔹 إعادة تطبيق الفلترة إذا كان هناك بحث أو فلاتر
                if (!string.IsNullOrWhiteSpace(txtserach.Text) ||
                    chkHasContractNo.Checked)
                {
                    ApplyFilters();
                }

                // 🔹 إرجاع التحديد إلى الصف السابق
                if (selectedId.HasValue)
                {
                    foreach (DataGridViewRow row in dataGridViewClints.Rows)
                    {
                        if (row.Cells["clientid"].Value != DBNull.Value &&
                            Convert.ToInt32(row.Cells["clientid"].Value) == selectedId.Value)
                        {
                            row.Selected = true;
                            dataGridViewClints.CurrentCell = row.Cells["fullname"]; // يحدد الخلية لتجنب فقدان التركيز
                            break;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine("Refresh error: " + ex.Message);
            }
            finally
            {
                timer2.Start();
            }
        }

        private void Form1_FormClosing(object sender, FormClosingEventArgs e)
        {
            if (timer2 != null)
            {
                timer2.Stop();
                timer2.Tick -= Timer2_Tick;
                timer2.Dispose();
                timer2 = null;
            }
        }



        private void Form1_Load(object sender, EventArgs e)
        {
            LoadClients();

            // ✅ تعبئة قائمة البحث
            cmbFilterBy.Items.Add("الكل");
            cmbFilterBy.Items.Add("اسم العميل");
            cmbFilterBy.Items.Add("رقم الهوية");
            cmbFilterBy.Items.Add("رقم الجوال");
            cmbFilterBy.Items.Add("ملاحظات");
            cmbFilterBy.Items.Add("مرتبط بعقد");
            cmbFilterBy.SelectedIndex = 0;

            // ✅ إعداد المؤقت للبحث السريع
            timer1.Interval = 500;
            timer1.Enabled = false;
            timer1.Tick += timer1_Tick;

            // ✅ ربط الشيك بوكسات بالأحداث
            chkHasContractNo.CheckedChanged += ContractFilterChanged;
            dataGridViewClints.ClearSelection(); // يخفي السهم عند التشغيل

           

        }

        private void LoadClients()
        {
            using (var conn = new NpgsqlConnection(connectionString))
            {
                conn.Open();

                NpgsqlDataAdapter da = new NpgsqlDataAdapter(@"
                    SELECT 
    clientid,
    fullname,
    nationalid,
    phonenumber,
    notes
FROM clients
ORDER BY clientid DESC
                ", conn);

                clientsTable.Clear();
                da.Fill(clientsTable);
                dataGridViewClints.DataSource = clientsTable;

                FormatColumns();
            }
        }
        private void FormatColumns()
        {
            dataGridViewClints.Columns["clientid"].Visible = false;
            dataGridViewClints.Columns["fullname"].HeaderText = "اسم العميل";
            dataGridViewClints.Columns["nationalid"].HeaderText = "رقم الهوية";
            dataGridViewClints.Columns["phonenumber"].HeaderText = "رقم الجوال";
            dataGridViewClints.Columns["notes"].HeaderText = "ملاحظات";

            dataGridViewClints.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        }
        private string GetColumnName(string displayName)
        {
            switch (displayName)
            {
                case "اسم العميل": return "fullname";
                case "رقم الهوية": return "nationalid";
                case "رقم الجوال": return "phonenumber";
                case "ملاحظات": return "notes";
                case "مرتبط بعقد": return "HasContract"; // ✅ تم التعديل هنا
                default: return "fullname";
            }
        }

        private void ClearTextBoxes()
        {
            txtname.Clear();
            txtid.Clear();
            txtphone.Clear();
            txtinfo.Clear();
            txtname.Focus();
            chkHasContractNo.Checked= false;
        }

        // 🟦 إضافة عميل
        private void button1_Click(object sender, EventArgs e)
        {
            isEditing = true;
            timer2.Stop();

            string fullName = txtname.Text.Trim();
            string nationalId = txtid.Text.Trim();
            string phone = txtphone.Text.Trim();
            string notes = txtinfo.Text.Trim();

            if (fullName == "" || nationalId == "")
            {
                MessageBox.Show("يرجى إدخال اسم العميل ورقم الهوية");
                return;
            }

            using (var conn = new NpgsqlConnection(connectionString))
            {
                conn.Open();

                // تحقق من رقم الهوية
                NpgsqlCommand checkCmd = new NpgsqlCommand(
                    "SELECT COUNT(*) FROM clients WHERE nationalid=@id", conn);
                checkCmd.Parameters.AddWithValue("@id", nationalId);
                int count = Convert.ToInt32(checkCmd.ExecuteScalar());

                if (count > 0)
                {
                    MessageBox.Show("رقم الهوية موجود مسبقاً!");
                    return;
                }

                NpgsqlCommand cmd = new NpgsqlCommand(
                    "INSERT INTO clients (fullname, nationalid, phonenumber, notes) VALUES (@n,@i,@p,@no)", conn);

                cmd.Parameters.AddWithValue("@n", fullName);
                cmd.Parameters.AddWithValue("@i", nationalId);
                cmd.Parameters.AddWithValue("@p", phone);
                cmd.Parameters.AddWithValue("@no", notes);
                cmd.ExecuteNonQuery();
            }

            MessageBox.Show("تمت الإضافة بنجاح");

            LoadClients();
            ClearTextBoxes();
            isEditing = false;
            timer2.Start();
        }

        // 🟦 تعديل عميل
        private void button2_Click(object sender, EventArgs e)
        {
            isEditing = true;
            timer2.Stop();

            if (dataGridViewClints.CurrentRow == null)
            {
                MessageBox.Show("اختر العميل للتعديل");
                return;
            }

            int clientId = Convert.ToInt32(dataGridViewClints.CurrentRow.Cells["clientid"].Value);

            using (var conn = new NpgsqlConnection(connectionString))
            {
                conn.Open();

                NpgsqlCommand cmd = new NpgsqlCommand(
                    @"UPDATE clients SET 
                        fullname=@n,
                        nationalid=@i,
                        phonenumber=@p,
                        notes=@no
                      WHERE clientid=@id", conn);

                cmd.Parameters.AddWithValue("@n", txtname.Text);
                cmd.Parameters.AddWithValue("@i", txtid.Text);
                cmd.Parameters.AddWithValue("@p", txtphone.Text);
                cmd.Parameters.AddWithValue("@no", txtinfo.Text);
                cmd.Parameters.AddWithValue("@id", clientId);
                cmd.ExecuteNonQuery();
            }

            MessageBox.Show("تم التعديل بنجاح");

            LoadClients();
            ClearAllFields();
            isEditing = false;
            timer2.Start();
        }

        // 🟦 حذف عميل
        private void button3_Click(object sender, EventArgs e)
        {
            if (dataGridViewClints.CurrentRow == null)
            {
                MessageBox.Show("اختر عميل للحذف");
                return;
            }

            int id = Convert.ToInt32(dataGridViewClints.CurrentRow.Cells["clientid"].Value);

            if (MessageBox.Show("هل تريد الحذف؟", "تأكيد", MessageBoxButtons.YesNo) == DialogResult.No)
                return;

            using (var conn = new NpgsqlConnection(connectionString))
            {
                conn.Open();
                NpgsqlCommand cmd = new NpgsqlCommand("DELETE FROM clients WHERE clientid=@id", conn);
                cmd.Parameters.AddWithValue("@id", id);
                cmd.ExecuteNonQuery();
            }

            MessageBox.Show("تم الحذف");

            LoadClients();
            ClearAllFields();
        }
        // --------------------- عند النقر على صف ---------------------
        private void dataGridViewClints_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            // صف غير صالح أو صف جديد فارغ
            if (e.RowIndex < 0 || e.RowIndex >= dataGridViewClints.Rows.Count - 1)
            {
                ClearAllFields();
                return;
            }

            DataGridViewRow row = dataGridViewClints.Rows[e.RowIndex];

            // تحقق إذا الصف يحتوي على بيانات فعلية
            if (row.Cells["fullname"].Value == null || string.IsNullOrWhiteSpace(row.Cells["fullname"].Value.ToString()))
            {
                ClearAllFields();
                return;
            }

            // تعبئة الحقول بالبيانات
            txtname.Text = row.Cells["fullname"].Value.ToString();
            txtid.Text = row.Cells["nationalid"].Value.ToString();
            txtphone.Text = row.Cells["phonenumber"].Value.ToString();
            txtinfo.Text = row.Cells["notes"].Value.ToString();

        }

        // --------------------- مسح كل الحقول + تكست البحث ---------------------
        private void ClearAllFields()
        {
            txtname.Clear();
            txtid.Clear();
            txtphone.Clear();
            txtinfo.Clear();
            txtserach.Clear();  // مسح تكست البحث
            txtname.Focus();
        }

        // البحث الفوري
        private void txtserach_TextChanged(object sender, EventArgs e)
        {
            timer1.Stop();
            timer1.Start();
        }

        private void timer1_Tick(object sender, EventArgs e)
        {
            timer1.Stop();
            ApplyFilters();
        }

        private void ApplyFilters()
        {
            string filter = txtserach.Text.Trim().Replace("'", "''");
            DataView dv = clientsTable.DefaultView;

            string selectedText = cmbFilterBy.SelectedItem?.ToString() ?? "الكل";

            string searchFilter = "";

            if (!string.IsNullOrEmpty(filter))
            {
                if (selectedText == "الكل")
                {
                    searchFilter =
                        $"fullname LIKE '%{filter}%' OR " +
                        $"nationalid LIKE '%{filter}%' OR " +
                        $"phonenumber LIKE '%{filter}%' OR " +
                        $"notes LIKE '%{filter}%' OR " +
                        $"HasContract LIKE '%{filter}%'";
                }
                else
                {
                    string columnName = GetColumnName(selectedText);
                    searchFilter = $"{columnName} LIKE '%{filter}%'";
                }
            }

            string contractFilter = "";


            string finalFilter = "";
            if (!string.IsNullOrEmpty(searchFilter) && !string.IsNullOrEmpty(contractFilter))
                finalFilter = $"({searchFilter}) AND ({contractFilter})";
            else if (!string.IsNullOrEmpty(searchFilter))
                finalFilter = searchFilter;
            else if (!string.IsNullOrEmpty(contractFilter))
                finalFilter = contractFilter;

            dv.RowFilter = finalFilter;
            dataGridViewClints.DataSource = dv;
            FormatColumns();
        }

        private void ContractFilterChanged(object sender, EventArgs e)
        {
            ApplyFilters();
        }

        private void button4_Click(object sender, EventArgs e)
        {
            ClearTextBoxes();
            dataGridViewClints.ClearSelection();
            dataGridViewClints.CurrentCell = null;

        }

        //private void btnPrintClients_Click(object sender, EventArgs e)
        //{
        //    if (dataGridViewClints.DataSource == null || dataGridViewClints.Rows.Count == 0)
        //    {
        //        MessageBox.Show("⚠️ لا توجد بيانات لعرضها في التقرير.", "تنبيه", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        //        return;
        //    }

        //    DataTable data = new DataTable();

        //    if (dataGridViewClints.DataSource is DataTable dt)
        //        data = dt.Copy();
        //    else if (dataGridViewClints.DataSource is BindingSource bs && bs.DataSource is DataTable bdt)
        //        data = bdt.Copy();
        //    else if (dataGridViewClints.DataSource is DataView dv)
        //        data = dv.ToTable();
        //    else
        //    {
        //        MessageBox.Show("⚠️ نوع مصدر البيانات غير مدعوم.", "خطأ", MessageBoxButtons.OK, MessageBoxIcon.Error);
        //        return;
        //    }



        //    // حفظ البيانات المفلترة في SharedData
        //    SharedData.FilteredClientsData = data;

        //    // فتح نموذج التقرير
        //    ReportsForm reportForm = new ReportsForm();
        //    reportForm.ShowDialog();
        //}


        private void btnPrintClients_Click(object sender, EventArgs e)
        {
            DataTable data = null;

            // ✅ تحقق أولًا هل المستخدم فلتر شيء
            if (dataGridViewClints.DataSource != null && dataGridViewClints.Rows.Count > 0)
            {
                if (dataGridViewClints.DataSource is DataTable dt)
                    data = dt.Copy();
                else if (dataGridViewClints.DataSource is BindingSource bs && bs.DataSource is DataTable bdt)
                    data = bdt.Copy();
                else if (dataGridViewClints.DataSource is DataView dv)
                    data = dv.ToTable();
            }

            // ✅ إذا فيه بيانات مفلترة نحفظها ونفتح التقرير بها
            if (data != null && data.Rows.Count > 0)
            {
                // إزالة الأعمدة غير المرغوبة
                if (data.Columns.Contains("RemainingMinutes"))
                    data.Columns.Remove("RemainingMinutes");

                SharedData.FilteredClientsData = data;

                ReportsForm reportForm = new ReportsForm();
                reportForm.ShowDialog();
            }
            else
            {
                // ❌ إذا ما فيه فلترة أو الجدول فاضي → نفتح التقرير الكامل من القاعدة
                ReportsForm reportForm = new ReportsForm();
                reportForm.Show();
            }
        }

        private void txtid_TextChanged(object sender, EventArgs e)
        {

        }

        private void btnClear_Click(object sender, EventArgs e)
        {
            ClearAllFields();
            ClearTextBoxes();
        }

        private void button5_Click(object sender, EventArgs e)
        {
            ExcelExporter.Export(dataGridViewClints);
        }
    }
}
