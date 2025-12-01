using System;
using System.Data;
using System.Data.SqlClient;
using System.Windows.Forms;
using Npgsql;


namespace RecruitmentOfficeSystem
{
    public partial class FormSetting : Form
    {
        string connectionString =
           "Host=db.cpkbrmjiomjgdnnotbnb.supabase.co;" +
           "Port=5432;" +
           "Database=postgres;" +
           "Username=postgres;" +
           "Password=@@@R19ec27@@@;" +
           "SSL Mode=Require;" +
           "Trust Server Certificate=true;";

        DataTable dtUsers = new DataTable();

        public FormSetting()
        {
            InitializeComponent();
            LoadUsers();
        }

        //===============================
        // تحميل المستخدمين
        //===============================
        private void LoadUsers()
        {
            using (var conn = new NpgsqlConnection(connectionString))
            {
                conn.Open();
                var adapter = new NpgsqlDataAdapter("SELECT userid, username, passwordhash FROM users ORDER BY userid", conn);

                dtUsers.Clear();
                adapter.Fill(dtUsers);
                dgvNationalities.DataSource = dtUsers;

                dgvNationalities.Columns["userid"].Visible = false;
                dgvNationalities.Columns["username"].HeaderText = "اسم المستخدم";
                dgvNationalities.Columns["passwordhash"].HeaderText = "كلمة المرور";

                dgvNationalities.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            }
        }
        private void ClearAllFields()
        {
            txtUID.Clear();
            txtPass.Clear();
        }

        // إضافة مستخدم
        private void btnAddNationality_Click(object sender, EventArgs e)
        {
            string name = txtUID.Text.Trim();
            string password = txtPass.Text.Trim();

            if (string.IsNullOrEmpty(name) || string.IsNullOrEmpty(password))
            {
                MessageBox.Show("⚠️ يرجى إدخال اسم المستخدم وكلمة المرور.", "تنبيه", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            using (var conn = new NpgsqlConnection(connectionString))
            {
                conn.Open();

                // التحقق من وجود المستخدم
                var checkCmd = new NpgsqlCommand("SELECT COUNT(*) FROM users WHERE username=@name", conn);
                checkCmd.Parameters.AddWithValue("name", name);
                if ((long)checkCmd.ExecuteScalar() > 0)
                {
                    MessageBox.Show("⚠️ هذا المستخدم موجود بالفعل!");
                    return;
                }

                var cmd = new NpgsqlCommand("INSERT INTO users (username, passwordhash) VALUES (@name, @pass)", conn);
                cmd.Parameters.AddWithValue("name", name);
                cmd.Parameters.AddWithValue("pass", password);
                cmd.ExecuteNonQuery();
            }

            MessageBox.Show("✅ تم إضافة المستخدم بنجاح");
            ClearAllFields();
            LoadUsers();
        }

        // تعديل مستخدم
        private void btnEditNationality_Click(object sender, EventArgs e)
        {
            if (dgvNationalities.SelectedRows.Count == 0)
            {
                MessageBox.Show("⚠️ الرجاء اختيار مستخدم للتعديل.", "تنبيه", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            DataGridViewRow row = dgvNationalities.SelectedRows[0];
            int id = Convert.ToInt32(row.Cells["userid"].Value);

            string newName = txtUID.Text.Trim();
            string newPass = txtPass.Text.Trim();

            if (string.IsNullOrEmpty(newName))
            {
                MessageBox.Show("⚠️ يجب إدخال اسم مستخدم جديد", "تنبيه", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            using (var conn = new NpgsqlConnection(connectionString))
            {
                conn.Open();

                // تحقق من عدم تكرار اسم المستخدم
                var checkCmd = new NpgsqlCommand("SELECT COUNT(*) FROM users WHERE username=@name AND userid<>@id", conn);
                checkCmd.Parameters.AddWithValue("name", newName);
                checkCmd.Parameters.AddWithValue("id", id);
                if ((long)checkCmd.ExecuteScalar() > 0)
                {
                    MessageBox.Show("⚠️ يوجد مستخدم آخر بنفس الاسم!", "تنبيه", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                var cmd = new NpgsqlCommand("UPDATE users SET username=@name, passwordhash=@pass WHERE userid=@id", conn);
                cmd.Parameters.AddWithValue("name", newName);
                cmd.Parameters.AddWithValue("pass", newPass);
                cmd.Parameters.AddWithValue("id", id);
                cmd.ExecuteNonQuery();
            }

            MessageBox.Show("✅ تم تعديل بيانات المستخدم");
            ClearAllFields();
            LoadUsers();
        }

        // حذف مستخدم
        private void btndeleteNationality_Click(object sender, EventArgs e)
        {
            if (dgvNationalities.SelectedRows.Count == 0)
            {
                MessageBox.Show("⚠️ الرجاء اختيار مستخدم للحذف!", "تنبيه");
                return;
            }

            DataGridViewRow row = dgvNationalities.SelectedRows[0];
            int id = Convert.ToInt32(row.Cells["userid"].Value);

            DialogResult result = MessageBox.Show("هل أنت متأكد من حذف هذا المستخدم؟", "تأكيد الحذف", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
            if (result != DialogResult.Yes) return;

            using (var conn = new NpgsqlConnection(connectionString))
            {
                conn.Open();
                var cmd = new NpgsqlCommand("DELETE FROM users WHERE userid=@id", conn);
                cmd.Parameters.AddWithValue("id", id);
                cmd.ExecuteNonQuery();
            }

            MessageBox.Show("✅ تم حذف المستخدم بنجاح");
            ClearAllFields();
            LoadUsers();
        }

        private void dgvNationalities_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0) return;

            DataGridViewRow row = dgvNationalities.Rows[e.RowIndex];
            txtUID.Text = row.Cells["username"].Value.ToString();
            txtPass.Text = row.Cells["passwordhash"].Value.ToString();
        }
        private void FormSetting_Load(object sender, EventArgs e)
        {

        }
    }
}
