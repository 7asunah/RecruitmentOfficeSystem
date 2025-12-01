using System;
using System.Data;
using System.Data.SqlClient;
using System.Windows.Forms;
using Npgsql;   // ← المهم


namespace RecruitmentOfficeSystem
{
    public partial class manageworkerform : Form
    {
        string connectionString =
"Host=db.cpkbrmjiomjgdnnotbnb.supabase.co;" +
    "Port=5432;" +
    "Database=postgres;" +
    "Username=postgres;" +
    "Password=@@@R19ec27@@@;" +
    "SSL Mode=Require;" +
    "Trust Server Certificate=true;";
        DataTable workersTable = new DataTable();
        private System.Windows.Forms.Timer timer2;
        private bool isEditing = false; // هذا لمنع التحديث أثناء التعديل
        private int refreshIntervalMs = 10000; // الوقت بالمللي ثانية (10 ثواني)


        public manageworkerform()
        {
            InitializeComponent();
            

            // إعداد التايمر للبحث
            timesearch.Interval = 500; // نصف ثانية لتأخير البحث
            timesearch.Tick += Timesearch_Tick;

            // ربط الشيك بوكس بفلترة
            chkHasContract.CheckedChanged += FilterCheckBoxes_Changed;
            chkNoContract.CheckedChanged += FilterCheckBoxes_Changed;

            // إعداد فلتر البحث
            cmbfilter.Items.AddRange(new string[] { "الكل", "الجنسية", "الوظيفة", "المندوب", "رقم التأشيرة" });
            cmbfilter.SelectedIndex = 0;

            //btnEdit.Enabled = false;

            timer2 = new System.Windows.Forms.Timer();
            timer2.Interval = refreshIntervalMs;  // كل 10 ثواني
            timer2.Tick += Timer2_Tick;           // عند كل Tick ينفذ الدالة Timer2_Tick
            timer2.Start();                        // تشغيل التايمر


        }

        private void Timer2_Tick(object sender, EventArgs e)
        {
        }

        private void manageworkerform_FormClosing(object sender, FormClosingEventArgs e)
        {
          
        }



        // --------------------- تحميل المندوبين ---------------------
        private void LoadRepresentatives()
        {
            using (var conn = new NpgsqlConnection(connectionString))
            {
                conn.Open();
                var adapter = new NpgsqlDataAdapter("SELECT representativeid, fullname FROM public.representatives", conn);
                DataTable dt = new DataTable();
                adapter.Fill(dt);

                cmbRepresentative.DisplayMember = "fullname";
                cmbRepresentative.ValueMember = "representativeid";
                cmbRepresentative.DataSource = dt;
                cmbRepresentative.AutoCompleteMode = AutoCompleteMode.SuggestAppend;
                cmbRepresentative.AutoCompleteSource = AutoCompleteSource.ListItems;
                cmbRepresentative.SelectedIndex = -1;
            }
        }

        private void LoadJobs()
        {
            using (var conn = new NpgsqlConnection(connectionString))
            {
                conn.Open();
                var adapter = new NpgsqlDataAdapter("SELECT jobid, title FROM public.jobs", conn);
                DataTable dt = new DataTable();
                adapter.Fill(dt);

                cmbJob.DisplayMember = "title";
                cmbJob.ValueMember = "jobid";
                cmbJob.DataSource = dt;
                cmbJob.SelectedIndex = -1;
            }
        }

        private void LoadNationalities()
        {
            using (var conn = new NpgsqlConnection(connectionString))
            {
                conn.Open();
                var adapter = new NpgsqlDataAdapter("SELECT nationalityid, name FROM public.nationalities", conn);
                DataTable dt = new DataTable();
                adapter.Fill(dt);

                cmbNationality.DisplayMember = "name";
                cmbNationality.ValueMember = "nationalityid";
                cmbNationality.DataSource = dt;
                cmbNationality.SelectedIndex = -1;
            }
        }

        private void LoadWorkers()
        {
            using (var conn = new NpgsqlConnection(connectionString))
            {
                conn.Open();
                string selectSql = @"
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

                var adapter = new NpgsqlDataAdapter(selectSql, conn);
                workersTable.Clear();
                adapter.Fill(workersTable);
                dgvWorkers.DataSource = workersTable;

                FormatColumns();
            }
        }

        private void FormatColumns()
        {
            if (dgvWorkers.Columns.Contains("workerid")) dgvWorkers.Columns["workerid"].Visible = false;
            dgvWorkers.Columns["fullname"].HeaderText = "الاسم الكامل";
            dgvWorkers.Columns["passportnumber"].HeaderText = "رقم الجواز";
            dgvWorkers.Columns["visaNumber"].HeaderText = "رقم التأشيرة";
            dgvWorkers.Columns["jobtitle"].HeaderText = "المسمى الوظيفي";
            dgvWorkers.Columns["nationality"].HeaderText = "الجنسية";
            dgvWorkers.Columns["notes"].HeaderText = "ملاحظات";
            dgvWorkers.Columns["representativename"].HeaderText = "المندوب";
            dgvWorkers.Columns["hascontract"].HeaderText = "له عقد؟";
            dgvWorkers.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        }

        // --------------------- مسح الحقول ---------------------
        private void ClearTextBoxes()
        {
            txtFullName.Clear();
            txtPassport.Clear();
            txtNotes.Clear();
            txtVisanum.Clear();
            cmbRepresentative.SelectedIndex = -1;
            cmbJob.SelectedIndex = -1;
            cmbNationality.SelectedIndex = -1;
            txtFullName.Focus();
            txtSearch.Clear();
            chkHasContract.Checked = false;
            chkNoContract.Checked = false;  


        }

        // --------------------- عرض بيانات الصف عند النقر ---------------------
        private void dgvWorkers_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0 || e.RowIndex >= dgvWorkers.Rows.Count - 1)
            {
                ClearTextBoxes();
                return;
            }

            DataGridViewRow row = dgvWorkers.Rows[e.RowIndex];
            if (row.Cells["fullname"].Value == null || string.IsNullOrWhiteSpace(row.Cells["fullname"].Value.ToString()))
            {
                ClearTextBoxes();
                return;
            }

            txtFullName.Text = row.Cells["fullname"].Value.ToString();
            txtPassport.Text = row.Cells["passportnumber"].Value.ToString();
            txtVisanum.Text = row.Cells["visanumber"].Value.ToString();
            txtNotes.Text = row.Cells["notes"].Value.ToString();

            cmbRepresentative.SelectedIndex = cmbRepresentative.FindStringExact(row.Cells["representativename"].Value?.ToString() ?? "");
            cmbJob.SelectedIndex = cmbJob.FindStringExact(row.Cells["jobtitle"].Value?.ToString() ?? "");
            cmbNationality.SelectedIndex = cmbNationality.FindStringExact(row.Cells["nationality"].Value?.ToString() ?? "");
        }

        // --------------------- إضافة عامل ---------------------
        private void btnAdd_Click(object sender, EventArgs e)
        {
            isEditing = true;
            timer2.Stop();

            try
            {
                if (cmbRepresentative.SelectedValue == null || cmbJob.SelectedValue == null || cmbNationality.SelectedValue == null)
                {
                    MessageBox.Show("⚠️ يرجى التأكد من اختيار المندوب والوظيفة والجنسية", "تنبيه", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                string fullName = txtFullName.Text.Trim();
                string passport = txtPassport.Text.Trim();
                string visanum = txtVisanum.Text.Trim();
                string notes = txtNotes.Text.Trim();

                if (string.IsNullOrEmpty(fullName) || string.IsNullOrEmpty(passport))
                {
                    MessageBox.Show("يرجى إدخال الاسم الكامل ورقم الجواز", "تنبيه", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                int newWorkerId = 0;

                using (var conn = new NpgsqlConnection(connectionString))
                {
                    conn.Open();

                    // تحقق من التكرار
                    string checkPassportSql = "SELECT COUNT(*) FROM public.workers WHERE passportnumber=@passport";
                    int passportExists = Convert.ToInt32(new NpgsqlCommand(checkPassportSql, conn) { Parameters = { new NpgsqlParameter("@passport", passport) } }.ExecuteScalar());
                    int visaExists = 0;
                    if (!string.IsNullOrWhiteSpace(visanum))
                    {
                        string checkVisaSql = "SELECT COUNT(*) FROM public.workers WHERE visanumber=@visanum";
                        visaExists = Convert.ToInt32(new NpgsqlCommand(checkVisaSql, conn)
                        {
                            Parameters = { new NpgsqlParameter("@visanum", visanum) }
                        }.ExecuteScalar());
                    }


                    if (passportExists > 0 || visaExists > 0)
                    {
                        string msg = "⚠️ يوجد تكرار في البيانات التالية:\n";
                        if (passportExists > 0) msg += "• رقم الجواز موجود بالفعل.\n";
                        if (visaExists > 0) msg += "• رقم التأشيرة موجود بالفعل.\n";
                        MessageBox.Show(msg, "تنبيه", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }

                    // إضافة العامل
                    string insertSql = @"
                INSERT INTO public.workers 
                (fullname, passportnumber, notes, visanumber, representativeid, jobid, nationalityid)
                VALUES (@fullName, @passport, @notes, @visanum, @repId, @jobId, @natId)
                RETURNING workerid;
            ";
                    var cmd = new NpgsqlCommand(insertSql, conn);
                    cmd.Parameters.AddWithValue("@fullName", fullName);
                    cmd.Parameters.AddWithValue("@passport", passport);
                    cmd.Parameters.AddWithValue("@visanum", visanum);
                    cmd.Parameters.AddWithValue("@notes", string.IsNullOrEmpty(notes) ? DBNull.Value : (object)notes);
                    cmd.Parameters.AddWithValue("@repId", (int)cmbRepresentative.SelectedValue);
                    cmd.Parameters.AddWithValue("@jobId", (int)cmbJob.SelectedValue);
                    cmd.Parameters.AddWithValue("@natId", (int)cmbNationality.SelectedValue);

                    newWorkerId = Convert.ToInt32(cmd.ExecuteScalar());
                }

                MessageBox.Show("✅ تم إضافة العامل بنجاح", "تم");
                LoadWorkers();
                ApplyFilter();

                foreach (DataGridViewRow row in dgvWorkers.Rows)
                {
                    if (Convert.ToInt32(row.Cells["workerid"].Value) == newWorkerId)
                    {
                        row.Selected = true;
                        dgvWorkers.CurrentCell = row.Cells["fullname"];
                        break;
                    }
                }

                ClearTextBoxes();
            }
            catch (Exception ex)
            {
                MessageBox.Show("حدث خطأ أثناء الإضافة:\n" + ex.Message, "خطأ", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                isEditing = false;
                timer2.Start();
            }
        }

        // --------------------- تعديل عامل ---------------------
        private void btnEdit_Click(object sender, EventArgs e)
        {
            isEditing = true;
            timer2.Stop();

            try
            {
                if (dgvWorkers.SelectedRows.Count == 0)
                {
                    MessageBox.Show("⚠️ يرجى اختيار عامل للتعديل.", "تنبيه", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                int workerId = Convert.ToInt32(dgvWorkers.CurrentRow.Cells["workerid"].Value);
                string fullName = txtFullName.Text.Trim();
                string passport = txtPassport.Text.Trim();
                string visanum = txtVisanum.Text.Trim();
                string notes = txtNotes.Text.Trim();

                using (var conn = new NpgsqlConnection(connectionString))
                {
                    conn.Open();

                    // تحقق من التكرار
                    string checkPassportSql = "SELECT COUNT(*) FROM public.workers WHERE passportnumber=@passport AND workerid<>@workerId";
                    int passportExists = Convert.ToInt32(new NpgsqlCommand(checkPassportSql, conn) { Parameters = { new NpgsqlParameter("@passport", passport), new NpgsqlParameter("@workerId", workerId) } }.ExecuteScalar());

                    int visaExists = 0;
                    if (!string.IsNullOrWhiteSpace(visanum))
                    {
                        string checkVisaSql = "SELECT COUNT(*) FROM public.workers WHERE visanumber=@visanum";
                        visaExists = Convert.ToInt32(new NpgsqlCommand(checkVisaSql, conn)
                        {
                            Parameters = { new NpgsqlParameter("@visanum", visanum) }
                        }.ExecuteScalar());
                    }
                    if (passportExists > 0 || visaExists > 0)
                    {
                        string msg = "⚠️ يوجد تكرار في البيانات التالية:\n";
                        if (passportExists > 0) msg += "• رقم الجواز موجود في سجل آخر.\n";
                        if (visaExists > 0) msg += "• رقم التأشيرة موجود في سجل آخر.\n";
                        MessageBox.Show(msg, "تنبيه", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }

                    // تحديث البيانات
                    string updateSql = @"
                UPDATE public.workers
                SET fullname=@fullName, passportnumber=@passport, visanumber=@visanum, notes=@notes,
                    representativeid=@repId, jobid=@jobId, nationalityid=@natId
                WHERE workerid=@workerId
            ";
                    var cmd = new NpgsqlCommand(updateSql, conn);
                    cmd.Parameters.AddWithValue("@fullName", fullName);
                    cmd.Parameters.AddWithValue("@passport", passport);
                    cmd.Parameters.AddWithValue("@visanum", visanum);
                    cmd.Parameters.AddWithValue("@notes", string.IsNullOrEmpty(notes) ? DBNull.Value : (object)notes);
                    cmd.Parameters.AddWithValue("@repId", (int)cmbRepresentative.SelectedValue);
                    cmd.Parameters.AddWithValue("@jobId", (int)cmbJob.SelectedValue);
                    cmd.Parameters.AddWithValue("@natId", (int)cmbNationality.SelectedValue);
                    cmd.Parameters.AddWithValue("@workerId", workerId);

                    int rowsAffected = cmd.ExecuteNonQuery();
                    if (rowsAffected > 0)
                    {
                        MessageBox.Show("✅ تم تعديل بيانات العامل بنجاح", "تم");
                        LoadWorkers();
                        ApplyFilter();

                        foreach (DataGridViewRow row in dgvWorkers.Rows)
                        {
                            if (Convert.ToInt32(row.Cells["workerid"].Value) == workerId)
                            {
                                row.Selected = true;
                                dgvWorkers.CurrentCell = row.Cells["fullname"];
                                break;
                            }
                        }

                        ClearTextBoxes();
                    }
                    else
                        MessageBox.Show("⚠️ لم يتم تعديل أي صف.", "تنبيه", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("حدث خطأ أثناء التعديل:\n" + ex.Message, "خطأ", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                isEditing = false;
                timer2.Start();
            }
        }

        // --------------------- حذف عامل ---------------------
        private void btnDelete_Click(object sender, EventArgs e)
        {
            isEditing = true;
            timer2.Stop();

            try
            {
                if (dgvWorkers.SelectedRows.Count == 0) return;
                int workerId = Convert.ToInt32(dgvWorkers.CurrentRow.Cells["workerid"].Value);

                using (var conn = new NpgsqlConnection(connectionString))
                {
                    conn.Open();

                    string checkSql = "SELECT COUNT(*) FROM public.contracts WHERE workerid=@workerId";
                    int contractCount = Convert.ToInt32(new NpgsqlCommand(checkSql, conn) { Parameters = { new NpgsqlParameter("@workerId", workerId) } }.ExecuteScalar());

                    if (contractCount > 0)
                    {
                        MessageBox.Show("⚠️ لا يمكن حذف هذا العامل لأنه مرتبط بعقود.", "تنبيه", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }

                    var result = MessageBox.Show("هل أنت متأكد من حذف هذا العامل؟", "تأكيد الحذف", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
                    if (result != DialogResult.Yes) return;

                    string deleteSql = "DELETE FROM public.workers WHERE workerid=@workerId";
                    int affected = Convert.ToInt32(new NpgsqlCommand(deleteSql, conn) { Parameters = { new NpgsqlParameter("@workerId", workerId) } }.ExecuteNonQuery());

                    if (affected > 0) MessageBox.Show("✅ تم حذف العامل بنجاح", "تم");

                    LoadWorkers();
                    ClearTextBoxes();
                    dgvWorkers.ClearSelection();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("حدث خطأ أثناء الحذف:\n" + ex.Message, "خطأ", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                isEditing = false;
                timer2.Start();
            }
        }        // --------------------- البحث مع الفلتر ---------------------
        private void txtSearch_TextChanged(object sender, EventArgs e)
        {
            timesearch.Stop();
            timesearch.Start();
        }

        private void Timesearch_Tick(object sender, EventArgs e)
        {
            timesearch.Stop();
            ApplyFilter();
        }

        private void FilterCheckBoxes_Changed(object sender, EventArgs e)
        {
            ApplyFilter();
        }

        private void ApplyFilter()
        {
            string searchText = txtSearch.Text.Trim().Replace("'", "''");
            DataView dv = workersTable.DefaultView;
            string filter = "";

            string selectedFilter = cmbfilter.SelectedItem?.ToString() ?? "الكل";

            if (!string.IsNullOrEmpty(searchText))
            {
                switch (selectedFilter)
                {
                    case "الكل":
                        filter =
                            $"fullname LIKE '%{searchText}%' OR " +
                            $"jobtitle LIKE '%{searchText}%' OR " +
                            $"nationality LIKE '%{searchText}%' OR " +
                            $"visanumber LIKE '%{searchText}%' OR " +
                            $"representativename LIKE '%{searchText}%'";
                        break;
                    case "الجنسية": filter = $"nationality LIKE '%{searchText}%'"; break;
                    case "الوظيفة": filter = $"jobtitle LIKE '%{searchText}%'"; break;
                    case "المندوب": filter = $"representativename LIKE '%{searchText}%'"; break;
                    case "رقم التأشيرة": filter = $"visanumber LIKE '%{searchText}%'"; break;
                }
            }

            if (chkHasContract.Checked && !chkNoContract.Checked)
            {
                filter += (filter != "" ? " AND " : "") + "hascontract = 'نعم'";
            }
            else if (!chkHasContract.Checked && chkNoContract.Checked)
            {
                filter += (filter != "" ? " AND " : "") + "hascontract = 'لا'";
            }

            dv.RowFilter = filter;
            dgvWorkers.DataSource = dv;
        }
        private void manageworkerform_Load(object sender, EventArgs e)
        {
            LoadRepresentatives();
            LoadJobs();
            LoadNationalities();
            LoadWorkers();
            dgvWorkers.ClearSelection();
            dgvWorkers.CurrentCell = null;

        }

        private void button1_Click(object sender, EventArgs e)
        {
            ClearTextBoxes();
            dgvWorkers.ClearSelection();
            dgvWorkers.CurrentCell = null;
        }

        private void btnWorkerReport_Click(object sender, EventArgs e)
        {
            if (dgvWorkers.DataSource == null || dgvWorkers.Rows.Count == 0)
            {
                MessageBox.Show("⚠️ لا توجد بيانات لعرضها في التقرير.", "تنبيه", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            DataTable data = null;

            // تحويل البيانات الحالية إلى DataTable
            if (dgvWorkers.DataSource is DataTable dt)
                data = dt.Copy();
            else if (dgvWorkers.DataSource is BindingSource bs && bs.DataSource is DataTable bdt)
                data = bdt.Copy();
            else if (dgvWorkers.DataSource is DataView dv)
                data = dv.ToTable();

            // إزالة أي أعمدة داخلية غير مرغوبة
            if (data.Columns.Contains("RemainingMinutes"))
                data.Columns.Remove("RemainingMinutes");

            // حفظ البيانات المفلترة مؤقتًا
            SharedData.FilteredWorkersData = data;

            // فتح الفورم الخاص بالتقرير
            ReportsForm reportForm = new ReportsForm();
            reportForm.ShowDialog();
        }

        private void button2_Click(object sender, EventArgs e)
        {
            ExcelExporter.Export(dgvWorkers);
        }
    }
}
