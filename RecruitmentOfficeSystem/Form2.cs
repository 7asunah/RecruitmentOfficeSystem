using System;
using System.Data;
using System.Data.SqlClient;
using System.Windows.Forms;
using Npgsql;   // ← المهم


namespace RecruitmentOfficeSystem
{
    public partial class managerepresentativespage : Form
    {
        string connectionString =
"Host=db.cpkbrmjiomjgdnnotbnb.supabase.co;" +
    "Port=5432;" +
    "Database=postgres;" +
    "Username=postgres;" +
    "Password=@@@R19ec27@@@;" +
    "SSL Mode=Require;" +
    "Trust Server Certificate=true;";
        DataTable repsTable = new DataTable();
        private Timer searchTimer = new Timer(); // تايمر للبحث الفوري
        private System.Windows.Forms.Timer timer2;
        private bool isEditing = false; // هذا لمنع التحديث أثناء التعديل
        private int refreshIntervalMs = 10000; // الوقت بالمللي ثانية (10 ثواني)


        public managerepresentativespage()
        {
            InitializeComponent();

            // إعداد التايمر
            searchTimer.Interval = 500; // نصف ثانية
            searchTimer.Tick += SearchTimer_Tick;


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
            if (dgv.CurrentRow != null && dgv.CurrentRow.Cells["representativeid"].Value != DBNull.Value)
            {
                selectedId = Convert.ToInt32(dgv.CurrentRow.Cells["representativeid"].Value);
            }

            timer2.Stop();
            try
            {
                LoadRepresentatives();

                // 🔹 إعادة تطبيق الفلتر إذا فيه نص بحث
                if (!string.IsNullOrWhiteSpace(txtsearch.Text))
                {
                    ApplySearchFilter();
                }

                // 🔹 إرجاع التحديد إلى الصف السابق
                if (selectedId.HasValue)
                {
                    foreach (DataGridViewRow row in dgv.Rows)
                    {
                        if (row.Cells["representativeid"].Value != DBNull.Value &&
                            Convert.ToInt32(row.Cells["representativeid"].Value) == selectedId.Value)
                        {
                            row.Selected = true;
                            dgv.CurrentCell = row.Cells["fullname"]; // تحديد خلية لتجنب التحديد الخفي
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

        private void managerepresentativespage_FormClosing(object sender, FormClosingEventArgs e)
        {
            if (timer2 != null)
            {
                timer2.Stop();
                timer2.Tick -= Timer2_Tick;
                timer2.Dispose();
                timer2 = null;
            }
        }



        private void managerepresentativespage_Load(object sender, EventArgs e)
        {
            LoadRepresentatives();
        }

        private void LoadRepresentatives()
        {
            using (var conn = new NpgsqlConnection(connectionString))
            {
                try
                {
                    conn.Open();

                    string sql = @"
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

                    var adapter = new NpgsqlDataAdapter(sql, conn);

                    repsTable.Clear();
                    adapter.Fill(repsTable);
                    dgv.DataSource = repsTable;

                    FormatColumns();
                }
                catch (Exception ex)
                {
                    MessageBox.Show("خطأ في تحميل المندوبين: " + ex.Message);
                }
            }
        }

        private void FormatColumns()
        {
            if (dgv.Columns.Contains("representativeid"))
                dgv.Columns["representativeid"].Visible = false;

            if (dgv.Columns.Contains("fullname"))
                dgv.Columns["fullname"].HeaderText = "اسم المندوب";

            if (dgv.Columns.Contains("phonenumber"))
                dgv.Columns["phonenumber"].HeaderText = "رقم الجوال";

            if (dgv.Columns.Contains("notes"))
                dgv.Columns["notes"].HeaderText = "ملاحظات";

            if (dgv.Columns.Contains("workerscount"))
                dgv.Columns["workerscount"].HeaderText = "عدد العمالة";

            dgv.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        }
        private void ClearTextBoxes()
        {
            txtname.Clear();
            txtphone.Clear();
            txtinfo.Clear();
            txtname.Focus();
        }

        private void ClearAllFields()
        {
            txtname.Clear();
            txtphone.Clear();
            txtinfo.Clear();
            txtsearch.Clear();  // مسح تكست البحث
            txtname.Focus();
        }

        private void btnadd_Click(object sender, EventArgs e)
        {
            isEditing = true;
            timer2.Stop();

            string fullName = txtname.Text.Trim();
            string phone = txtphone.Text.Trim();
            string notes = txtinfo.Text.Trim();

            if (string.IsNullOrEmpty(fullName))
            {
                MessageBox.Show("يرجى إدخال اسم المندوب", "تنبيه", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                isEditing = false;
                timer2.Start();
                return;
            }

            using (var conn = new NpgsqlConnection(connectionString))
            {
                try
                {
                    conn.Open();

                    // التحقق من وجود الاسم أو رقم الهاتف مسبقًا
                    var checkCmd = new NpgsqlCommand(
                        "SELECT COUNT(*) FROM public.representatives WHERE fullname=@name AND phonenumber=@phone", conn);
                    checkCmd.Parameters.AddWithValue("@name", fullName);
                    checkCmd.Parameters.AddWithValue("@phone", phone ?? (object)DBNull.Value);
                    int count = Convert.ToInt32(checkCmd.ExecuteScalar());

                    if (count > 0)
                    {
                        MessageBox.Show("⚠️ الاسم أو رقم الهاتف موجود بالفعل!", "تنبيه", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }

                    var cmd = new NpgsqlCommand(
                        "INSERT INTO public.representatives (fullname, phonenumber, notes) VALUES (@name, @phone, @notes)", conn);
                    cmd.Parameters.AddWithValue("@name", fullName);
                    cmd.Parameters.AddWithValue("@phone", phone ?? (object)DBNull.Value);
                    cmd.Parameters.AddWithValue("@notes", notes ?? (object)DBNull.Value);
                    cmd.ExecuteNonQuery();

                    MessageBox.Show("✅ تم إضافة المندوب بنجاح.", "تم");

                    LoadRepresentatives();
                    ClearAllFields();
                }
                catch (Exception ex)
                {
                    MessageBox.Show("❌ خطأ أثناء الإضافة: " + ex.Message);
                }
            }

            isEditing = false;
            timer2.Start();
        }

        private void btnedit_Click(object sender, EventArgs e)
        {
            isEditing = true;
            timer2.Stop();

            if (dgv.SelectedRows.Count == 0)
            {
                MessageBox.Show("الرجاء الإختيار قبل للتعديل!", "تنبيه", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                isEditing = false;
                timer2.Start();
                return;
            }

            DataGridViewRow row = dgv.SelectedRows[0];
            if (row.Cells["representativeid"].Value == null || row.Cells["representativeid"].Value == DBNull.Value)
            {
                MessageBox.Show("الرجاء الإختيار قبل للتعديل!", "تنبيه", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                isEditing = false;
                timer2.Start();
                return;
            }

            if (dgv.CurrentRow == null)
            {
                MessageBox.Show("⚠️ يرجى اختيار مندوب للتعديل.", "تنبيه", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                isEditing = false;
                timer2.Start();
                return;
            }

            int repId = Convert.ToInt32(dgv.CurrentRow.Cells["representativeid"].Value);
            string fullName = txtname.Text.Trim();
            string phone = txtphone.Text.Trim();
            string notes = txtinfo.Text.Trim();

            if (string.IsNullOrEmpty(fullName))
            {
                MessageBox.Show("يرجى إدخال اسم المندوب", "تنبيه", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                isEditing = false;
                timer2.Start();
                return;
            }

            using (var conn = new NpgsqlConnection(connectionString))
            {
                try
                {
                    conn.Open();

                    var checkCmd = new NpgsqlCommand(
                        "SELECT COUNT(*) FROM public.representatives WHERE fullname=@name AND phonenumber=@phone AND representativeid<>@repId", conn);
                    checkCmd.Parameters.AddWithValue("@name", fullName);
                    checkCmd.Parameters.AddWithValue("@phone", phone ?? (object)DBNull.Value);
                    checkCmd.Parameters.AddWithValue("@repId", repId);
                    int count = Convert.ToInt32(checkCmd.ExecuteScalar());

                    if (count > 0)
                    {
                        MessageBox.Show("⚠️ الاسم أو رقم الهاتف موجود بالفعل في سجل آخر!", "تنبيه", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }

                    var cmd = new NpgsqlCommand(
                        "UPDATE public.representatives SET fullname=@name, phonenumber=@phone, notes=@notes WHERE representativeid=@repId", conn);
                    cmd.Parameters.AddWithValue("@name", fullName);
                    cmd.Parameters.AddWithValue("@phone", phone ?? (object)DBNull.Value);
                    cmd.Parameters.AddWithValue("@notes", notes ?? (object)DBNull.Value);
                    cmd.Parameters.AddWithValue("@repId", repId);
                    cmd.ExecuteNonQuery();
                }
                catch (Exception ex)
                {
                    MessageBox.Show("❌ خطأ أثناء التعديل: " + ex.Message);
                    isEditing = false;
                    timer2.Start();
                    return;
                }
            }

            MessageBox.Show("✅ تعديل بيانات المندوب بنجاح.", "تم");

            LoadRepresentatives();
            ClearAllFields();
            isEditing = false;
            timer2.Start();
        }

        private void btndelete_Click(object sender, EventArgs e)
        {
            isEditing = true;
            timer2.Stop();

            // تحقق من تحديد صف
            if (dgv.SelectedRows.Count == 0)
            {
                MessageBox.Show("الرجاء الإختيار قبل للحذف!", "تنبيه", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                isEditing = false;
                timer2.Start();
                return;
            }

            DataGridViewRow row = dgv.SelectedRows[0];

            if (row.IsNewRow)
            {
                MessageBox.Show("الرجاء الإختيار قبل للحذف!", "تنبيه", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                ClearAllFields();
                dgv.ClearSelection();
                dgv.CurrentCell = null;
                isEditing = false;
                timer2.Start();
                return;
            }

            if (row.Cells["representativeid"].Value == null || row.Cells["representativeid"].Value == DBNull.Value)
            {
                MessageBox.Show("الرجاء الإختيار قبل للحذف!", "تنبيه", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                ClearAllFields();
                dgv.ClearSelection();
                dgv.CurrentCell = null;
                isEditing = false;
                timer2.Start();
                return;
            }

            if (!int.TryParse(row.Cells["representativeid"].Value.ToString(), out int repId) || repId <= 0)
            {
                MessageBox.Show("⚠️ رقم المندوب غير صالح.", "تحذير", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                ClearAllFields();
                dgv.ClearSelection();
                dgv.CurrentCell = null;
                isEditing = false;
                timer2.Start();
                return;
            }

            try
            {
                using (var conn = new NpgsqlConnection(connectionString))
                {
                    conn.Open();

                    // تحقق من وجود عمالة مرتبطة بالمندوب قبل الحذف
                    var checkWorkers = new NpgsqlCommand("SELECT COUNT(*) FROM public.workers WHERE representativeid=@repId", conn);
                    checkWorkers.Parameters.AddWithValue("@repId", repId);
                    int workerCount = Convert.ToInt32(checkWorkers.ExecuteScalar());

                    if (workerCount > 0)
                    {
                        MessageBox.Show("⚠️ لا يمكن حذف هذا المندوب لأنه مرتبط بعمالة موجودة.", "تنبيه", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        isEditing = false;
                        timer2.Start();
                        return;
                    }

                    var cmd = new NpgsqlCommand("DELETE FROM public.representatives WHERE representativeid=@repId", conn);
                    cmd.Parameters.AddWithValue("@repId", repId);
                    int affected = cmd.ExecuteNonQuery();

                    if (affected > 0)
                    {
                        MessageBox.Show("✅ تم حذف المندوب بنجاح", "تم");
                    }
                    else
                    {
                        MessageBox.Show("⚠️ لم يتم العثور على المندوب المطلوب.", "تحذير", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    }
                }

                LoadRepresentatives();
                ClearAllFields();
                dgv.ClearSelection();
                dgv.CurrentCell = null;
            }
            catch (Exception ex)
            {
                MessageBox.Show("حدث خطأ أثناء الحذف:\n" + ex.Message, "خطأ", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }

            isEditing = false;
            timer2.Start();
        }

        private void dgv_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0 || e.RowIndex >= dgv.Rows.Count)
            {
                ClearAllFields();
                return;
            }

            DataGridViewRow row = dgv.Rows[e.RowIndex];

            if (row.Cells["fullname"].Value == null || string.IsNullOrWhiteSpace(row.Cells["fullname"].Value.ToString()))
            {
                ClearAllFields();
                return;
            }

            txtname.Text = row.Cells["fullname"].Value.ToString();
            txtphone.Text = row.Cells["phonenumber"].Value?.ToString() ?? "";
            txtinfo.Text = row.Cells["notes"].Value?.ToString() ?? "";
        }
        private void txtsearch_TextChanged_1(object sender, EventArgs e)
        {
            searchTimer.Stop();
            searchTimer.Start();
        }

        private void SearchTimer_Tick(object sender, EventArgs e)
        {
            searchTimer.Stop();
            ApplySearchFilter();
        }

        private void ApplySearchFilter()
        {
            string filter = txtsearch.Text.Trim().Replace("'", "''");
            DataView dv = repsTable.DefaultView;

            if (string.IsNullOrEmpty(filter))
                dv.RowFilter = "";
            else
                dv.RowFilter = $"fullname LIKE '%{filter}%' OR phonenumber LIKE '%{filter}%' OR notes LIKE '%{filter}%'";

            dgv.DataSource = dv;
        }

        private void button1_Click(object sender, EventArgs e)
        {
            ClearTextBoxes();
            dgv.ClearSelection();
            dgv.CurrentCell = null;
        }

       



        ///////////////
        private void btnPrintRepresentatives_Click(object sender, EventArgs e)
        {
            if (dgv.DataSource == null || dgv.Rows.Count == 0)
            {
                MessageBox.Show("⚠️ لا توجد بيانات لعرضها في التقرير.", "تنبيه", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            DataTable data = null;

            // استخراج البيانات من الـ DataGridView أياً كان نوع المصدر
            if (dgv.DataSource is DataTable dt)
                data = dt.Copy();
            else if (dgv.DataSource is BindingSource bs && bs.DataSource is DataTable bdt)
                data = bdt.Copy();
            else if (dgv.DataSource is DataView dv)
                data = dv.ToTable();

            // تأكد إن البيانات فعلاً موجودة
            if (data == null || data.Rows.Count == 0)
            {
                MessageBox.Show("⚠️ لا توجد بيانات صالحة للطباعة.", "تنبيه", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // إزالة الأعمدة اللي ما تبغاها في التقرير
            if (data.Columns.Contains("RemainingMinutes"))
                data.Columns.Remove("RemainingMinutes");

            // حفظ البيانات المفلترة مؤقتاً
            SharedData.FilteredRepresentativesData = data;

            // فتح فورم التقرير
            ReportsForm reportForm = new ReportsForm();
            reportForm.ShowDialog();
        }

        private void button2_Click(object sender, EventArgs e)
        {
            ExcelExporter.Export(dgv);
        }
    }
}
