using System;
using System.Data;
using System.Data.SqlClient;
using System.Windows.Forms;
using Npgsql;   // ← المهم


namespace RecruitmentOfficeSystem
{
    public partial class AddNationalityForm : Form
    {
        string connectionString =
        "Host=db.cpkbrmjiomjgdnnotbnb.supabase.co;" +
            "Port=5432;" +
            "Database=postgres;" +
            "Username=postgres;" +
            "Password=@@@R19ec27@@@;" +
            "SSL Mode=Require;" +
            "Trust Server Certificate=true;"; DataTable dtNationalities = new DataTable();

        public AddNationalityForm()
        {
            InitializeComponent();
            LoadNationalities();
        }

        private void LoadNationalities()
        {
            using (var conn = new NpgsqlConnection(connectionString))
            {
                conn.Open();
                var adapter = new NpgsqlDataAdapter("SELECT nationalityid, name FROM public.nationalities ORDER BY nationalityid", conn);
                dtNationalities.Clear();
                adapter.Fill(dtNationalities);
                dgvNationalities.DataSource = dtNationalities;

                if (dgvNationalities.Columns.Contains("nationalityid")) dgvNationalities.Columns["nationalityid"].Visible = false;
                if (dgvNationalities.Columns.Contains("name")) dgvNationalities.Columns["name"].HeaderText = "اسم الجنسية";
                dgvNationalities.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            }
        }
        private void ClearAllFields()
        {
            txtNationality.Clear();
        }

        private void btnAddNationality_Click(object sender, EventArgs e)
        {
            string name = txtNationality.Text.Trim();
            if (string.IsNullOrEmpty(name))
            {
                MessageBox.Show("⚠️ يرجى إدخال اسم الجنسية.", "تنبيه", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            using (var conn = new NpgsqlConnection(connectionString))
            {
                conn.Open();

                // تحقق من التكرار
                var checkCmd = new NpgsqlCommand("SELECT COUNT(*) FROM public.nationalities WHERE name=@name", conn);
                checkCmd.Parameters.AddWithValue("@name", name);
                int count = Convert.ToInt32(checkCmd.ExecuteScalar());
                if (count > 0)
                {
                    MessageBox.Show("⚠️ هذه الجنسية موجودة بالفعل!");
                    return;
                }

                var cmd = new NpgsqlCommand("INSERT INTO public.nationalities (name) VALUES (@name)", conn);
                cmd.Parameters.AddWithValue("@name", name);
                cmd.ExecuteNonQuery();
            }

            MessageBox.Show("✅ تم إضافة الجنسية بنجاح", "تم");
            ClearAllFields();
            LoadNationalities();
        }

        private void btnEditNationality_Click(object sender, EventArgs e)
        {
            if (dgvNationalities.CurrentRow == null || dgvNationalities.CurrentRow.IsNewRow)
            {
                MessageBox.Show("⚠️ الرجاء اختيار جنسية صالحة للتعديل.", "تنبيه", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            int id = Convert.ToInt32(dgvNationalities.CurrentRow.Cells["nationalityid"].Value);
            string name = txtNationality.Text.Trim();
            if (string.IsNullOrEmpty(name))
            {
                MessageBox.Show("⚠️ يرجى إدخال اسم جديد للجنسية.", "تنبيه", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            using (var conn = new NpgsqlConnection(connectionString))
            {
                conn.Open();

                var checkCmd = new NpgsqlCommand("SELECT COUNT(*) FROM public.nationalities WHERE name=@name AND nationalityid<>@id", conn);
                checkCmd.Parameters.AddWithValue("@name", name);
                checkCmd.Parameters.AddWithValue("@id", id);
                int count = Convert.ToInt32(checkCmd.ExecuteScalar());
                if (count > 0)
                {
                    MessageBox.Show("⚠️ هناك جنسية بنفس الاسم موجودة بالفعل!", "تنبيه", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                var cmd = new NpgsqlCommand("UPDATE public.nationalities SET name=@name WHERE nationalityid=@id", conn);
                cmd.Parameters.AddWithValue("@name", name);
                cmd.Parameters.AddWithValue("@id", id);
                cmd.ExecuteNonQuery();
            }

            MessageBox.Show("✅ تم تعديل الجنسية بنجاح", "تم");
            ClearAllFields();
            LoadNationalities();
        }

        private void btndeleteNationality_Click(object sender, EventArgs e)
        {
            if (dgvNationalities.CurrentRow == null || dgvNationalities.CurrentRow.IsNewRow) return;

            int id = Convert.ToInt32(dgvNationalities.CurrentRow.Cells["nationalityid"].Value);

            using (var conn = new NpgsqlConnection(connectionString))
            {
                conn.Open();

                // تحقق من ارتباط الجنسيات بالعمال
                var checkRelation = new NpgsqlCommand("SELECT COUNT(*) FROM public.workers WHERE nationalityid=@id", conn);
                checkRelation.Parameters.AddWithValue("@id", id);
                int relatedCount = Convert.ToInt32(checkRelation.ExecuteScalar());

                if (relatedCount > 0)
                {
                    MessageBox.Show("⚠️ لا يمكن حذف هذه الجنسية لأنها مرتبطة بعمالة موجودة.", "تحذير", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                DialogResult result = MessageBox.Show(
                    "هل أنت متأكد من حذف هذه الجنسية؟",
                    "تأكيد الحذف",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Warning
                );

                if (result != DialogResult.Yes) return;

                var cmd = new NpgsqlCommand("DELETE FROM public.nationalities WHERE nationalityid=@id", conn);
                cmd.Parameters.AddWithValue("@id", id);
                int affected = cmd.ExecuteNonQuery();
                if (affected > 0) MessageBox.Show("✅ تم حذف الجنسية بنجاح", "تم");
            }

            ClearAllFields();
            LoadNationalities();
        }

        private void dgvNationalities_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0 || e.RowIndex >= dgvNationalities.Rows.Count) return;

            DataGridViewRow row = dgvNationalities.Rows[e.RowIndex];
            if (row.Cells["name"].Value != null)
                txtNationality.Text = row.Cells["name"].Value.ToString();
        }
    }
}
