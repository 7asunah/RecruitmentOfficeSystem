using System;
using System.Data;
using System.Data.SqlClient;
using System.Windows.Forms;
using Npgsql;   // ← المهم


namespace RecruitmentOfficeSystem
{
    public partial class AddJobForm : Form
    {
        string connectionString =
         "Host=db.cpkbrmjiomjgdnnotbnb.supabase.co;" +
             "Port=5432;" +
             "Database=postgres;" +
             "Username=postgres;" +
             "Password=@@@R19ec27@@@;" +
             "SSL Mode=Require;" +
             "Trust Server Certificate=true;";
        DataTable dtNationalities = new DataTable();
        DataTable dtJobs = new DataTable();

        public AddJobForm()
        {
            InitializeComponent();
            LoadJobs();
        }

        private void LoadJobs()
        {
            using (var conn = new NpgsqlConnection(connectionString))
            {
                conn.Open();
                var adapter = new NpgsqlDataAdapter("SELECT jobid, title FROM public.jobs ORDER BY jobid", conn);
                dtJobs.Clear();
                adapter.Fill(dtJobs);
                dgvJobs.DataSource = dtJobs;

                if (dgvJobs.Columns.Contains("jobid")) dgvJobs.Columns["jobid"].Visible = false;
                if (dgvJobs.Columns.Contains("title")) dgvJobs.Columns["title"].HeaderText = "اسم الوظيفة";
                dgvJobs.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            }
        }
        private void ClearAllFields()
        {
            txtJob.Clear();
            dgvJobs.ClearSelection();
        }

        private bool IsRowSelectedValid()
        {
            if (dgvJobs.CurrentRow == null) return false;
            DataGridViewRow row = dgvJobs.CurrentRow;
            if (row.IsNewRow) return false;
            if (row.Cells["title"].Value == null || string.IsNullOrWhiteSpace(row.Cells["title"].Value.ToString()))
                return false;
            return true;
        }

        private void btnAddJob_Click(object sender, EventArgs e)
        {
            string title = txtJob.Text.Trim();
            if (string.IsNullOrEmpty(title))
            {
                MessageBox.Show("يرجى إدخال اسم الوظيفة", "تنبيه", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            using (var conn = new NpgsqlConnection(connectionString))
            {
                conn.Open();

                var checkCmd = new NpgsqlCommand("SELECT COUNT(*) FROM public.jobs WHERE title=@title", conn);
                checkCmd.Parameters.AddWithValue("@title", title);
                int count = Convert.ToInt32(checkCmd.ExecuteScalar());
                if (count > 0)
                {
                    MessageBox.Show("⚠️ هذه الوظيفة موجودة بالفعل!", "تنبيه", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                var cmd = new NpgsqlCommand("INSERT INTO public.jobs (title) VALUES (@title)", conn);
                cmd.Parameters.AddWithValue("@title", title);
                cmd.ExecuteNonQuery();
            }

            MessageBox.Show("✅ تم إضافة الوظيفة بنجاح", "تم");
            ClearAllFields();
            LoadJobs();
        }

        private void btnEditJob_Click(object sender, EventArgs e)
        {
            if (!IsRowSelectedValid())
            {
                MessageBox.Show("⚠️ الرجاء اختيار وظيفة صالحة للتعديل!", "تنبيه", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            int id = Convert.ToInt32(dgvJobs.CurrentRow.Cells["jobid"].Value);
            string title = txtJob.Text.Trim();
            if (string.IsNullOrEmpty(title))
            {
                MessageBox.Show("يرجى إدخال اسم جديد للوظيفة", "تنبيه", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            using (var conn = new NpgsqlConnection(connectionString))
            {
                conn.Open();

                var checkCmd = new NpgsqlCommand("SELECT COUNT(*) FROM public.jobs WHERE title=@title AND jobid<>@id", conn);
                checkCmd.Parameters.AddWithValue("@title", title);
                checkCmd.Parameters.AddWithValue("@id", id);
                int count = Convert.ToInt32(checkCmd.ExecuteScalar());
                if (count > 0)
                {
                    MessageBox.Show("⚠️ هناك وظيفة بنفس الاسم موجودة بالفعل!", "تنبيه", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                var cmd = new NpgsqlCommand("UPDATE public.jobs SET title=@title WHERE jobid=@id", conn);
                cmd.Parameters.AddWithValue("@title", title);
                cmd.Parameters.AddWithValue("@id", id);
                cmd.ExecuteNonQuery();
            }

            MessageBox.Show("✅ تم تعديل الوظيفة بنجاح", "تم");
            ClearAllFields();
            LoadJobs();
        }

        private void btnDeleteJob_Click(object sender, EventArgs e)
        {
            if (!IsRowSelectedValid()) return;

            int id = Convert.ToInt32(dgvJobs.CurrentRow.Cells["jobid"].Value);

            using (var conn = new NpgsqlConnection(connectionString))
            {
                conn.Open();

                var checkRelation = new NpgsqlCommand("SELECT COUNT(*) FROM public.workers WHERE jobid=@id", conn);
                checkRelation.Parameters.AddWithValue("@id", id);
                int relatedCount = Convert.ToInt32(checkRelation.ExecuteScalar());

                if (relatedCount > 0)
                {
                    MessageBox.Show("⚠️ لا يمكن حذف هذه الوظيفة لأنها مرتبطة بعمالة موجودة.", "تحذير", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                DialogResult result = MessageBox.Show(
                    "هل أنت متأكد من حذف هذه الوظيفة؟",
                    "تأكيد الحذف",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Warning
                );
                if (result != DialogResult.Yes) return;

                var cmd = new NpgsqlCommand("DELETE FROM public.jobs WHERE jobid=@id", conn);
                cmd.Parameters.AddWithValue("@id", id);
                int affected = cmd.ExecuteNonQuery();
                if (affected > 0) MessageBox.Show("✅ تم حذف الوظيفة بنجاح", "تم");
            }

            ClearAllFields();
            LoadJobs();
        }

        private void dgvJobs_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0 || e.RowIndex >= dgvJobs.Rows.Count)
            {
                ClearAllFields();
                return;
            }

            DataGridViewRow row = dgvJobs.Rows[e.RowIndex];
            if (row.IsNewRow || row.Cells["title"].Value == null || string.IsNullOrWhiteSpace(row.Cells["title"].Value.ToString()))
            {
                ClearAllFields();
                return;
            }

            txtJob.Text = row.Cells["title"].Value.ToString();
            btnEditJob.Enabled = true;
        }
    }
}
