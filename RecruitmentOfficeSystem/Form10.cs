using System;
using System.Data;
using System.Data.SqlClient;
using System.Windows.Forms;
using Npgsql;

namespace RecruitmentOfficeSystem
{
    public partial class Form10 : Form
    {
        string connectionString =
           "Host=db.cpkbrmjiomjgdnnotbnb.supabase.co;" +
           "Port=5432;" +
           "Database=postgres;" +
           "Username=postgres;" +
           "Password=@@@R19ec27@@@;" +
           "SSL Mode=Require;" +
           "Trust Server Certificate=true;";

        public Form10()
        {
            InitializeComponent();
        }

        // دالة عامة لاستدعاء فانكشنات PostgreSQL
        decimal GetValue(string funcName)
        {
            using (var conn = new NpgsqlConnection(connectionString))
            using (var cmd = new NpgsqlCommand($"SELECT {funcName}();", conn))
            {
                conn.Open();
                object result = cmd.ExecuteScalar();
                if (result != null && result != DBNull.Value)
                    return Convert.ToDecimal(result);
                return 0;
            }
        }

        // حساب الرصيد النهائي
        public void GetBalance()
        {
            try
            {
                decimal bondsValue = GetValue("GetBondsBalance");   // رصيد السندات
                decimal profitsValue = GetValue("UpdateProfits");   // الأرباح

                decimal finalValue = bondsValue + profitsValue;     // الرصيد النهائي
                textBox7.Text = finalValue.ToString("0");
            }
            catch (Exception ex)
            {
                MessageBox.Show("حدث خطأ:\n" + ex.Message,
                    "خطأ", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void Form10_Load(object sender, EventArgs e)
        {
            textBox4.Text = GetValue("GetTotalReceive").ToString("0");   // إجمالي المقبوض
            textBox5.Text = GetValue("GetTotalPayment").ToString("0");   // إجمالي المصروف
            textBox1.Text = GetValue("GetTotalContracts").ToString("0"); // إجمالي العقود
            textBox2.Text = GetValue("GetTotalPaid").ToString("0");      // إجمالي المدفوع
            textBox3.Text = GetValue("UpdateProfits").ToString("0");     // الأرباح
            textBox6.Text = GetValue("GetBondsBalance").ToString("0");   // رصيد السندات

            GetBalance(); // تحديث الرصيد النهائي
        }
    }
}
