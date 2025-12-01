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
    public partial class Login : Form
    {
        string connectionString =
           "Host=db.cpkbrmjiomjgdnnotbnb.supabase.co;" +
           "Port=5432;" +
           "Database=postgres;" +
           "Username=postgres;" +
           "Password=@@@R19ec27@@@;" +
           "SSL Mode=Require;" +
           "Trust Server Certificate=true;";


        public Login()
        {
            InitializeComponent();
        }

        private void btnLog_Click(object sender, EventArgs e)
        {
            string username = txtUN.Text.Trim();
            string password = txtPass.Text.Trim();

            if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(password))
            {
                MessageBox.Show("⚠️ يرجى إدخال اسم المستخدم وكلمة المرور.", "تنبيه", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                using (var conn = new NpgsqlConnection(connectionString))
                {
                    conn.Open();

                    string sql = @"SELECT COUNT(*) 
                                   FROM ""users"" 
                                   WHERE ""username"" = @u AND ""passwordhash"" = @p";

                    using (var cmd = new NpgsqlCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("u", username);
                        cmd.Parameters.AddWithValue("p", password);

                        int count = Convert.ToInt32(cmd.ExecuteScalar());

                        if (count > 0)
                        {
                            MessageBox.Show("✅ تم تسجيل الدخول بنجاح!", "نجاح", MessageBoxButtons.OK, MessageBoxIcon.Information);

                            // افتح الفورم الرئيسي
                            HomeScreen main = new HomeScreen(username);
                            main.Show();


                            this.Hide();
                        }
                        else
                        {
                            MessageBox.Show("❌ اسم المستخدم أو كلمة المرور غير صحيحة.", "خطأ", MessageBoxButtons.OK, MessageBoxIcon.Error);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("❌ حدث خطأ أثناء الاتصال بقاعدة البيانات:\n" + ex.Message, "خطأ", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void label3_Click(object sender, EventArgs e)
        {
            txtPass.Clear();
            txtUN.Clear();
        }
    }
}
