using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using static System.Windows.Forms.VisualStyles.VisualStyleElement.StartPanel;

namespace RecruitmentOfficeSystem
{
    public partial class HomeScreen : Form
    {
        string connectionString =
            @"Data Source=192.168.100.140,1433;Initial Catalog=project_db;User ID=sa;Password=1234;";
        private string _username;
        public HomeScreen( string username)
        {
            InitializeComponent();
            _username = username;
        }

        private void button1_Click(object sender, EventArgs e)
        {
            Form opend = Application.OpenForms["frm1"];
            if (opend == null)
            {
                arrivemanageform frm1 = new arrivemanageform();
                frm1.Name = "frm1";
                frm1.Show();

            }
            else
            {
                opend.BringToFront();
            }
            //arrivemanageform frm1 = new arrivemanageform();     
            //frm1.Show();          // فورم الوصول 
            
        }

        private void button6_Click(object sender, EventArgs e)
        {
            Form opend = Application.OpenForms["frm2"];
            if (opend == null)
            {
                managerepresentativespage frm2 = new managerepresentativespage();
                frm2.Name = "frm2";
                frm2.Show();

            }
            else
            {
                opend.BringToFront();
            }
            //managerepresentativespage frm2 = new managerepresentativespage();
            //frm2.Show();          // فورم المندوبين 
            
        }

        private void button9_Click(object sender, EventArgs e)
        {

            Form opend = Application.OpenForms["frm3"];
            if (opend == null) 
            {
                manageclintform f = new manageclintform();
                f.Name = "frm3";
                f.Show();

            }
            else
            {
                opend.BringToFront();
            }


            //manageclintform frm3 = new manageclintform();
            //frm3.Show();
        }

        private void button8_Click(object sender, EventArgs e)
        {
            Form opend = Application.OpenForms["frm4"];
            if (opend == null)
            {
                manageworkerform frm4 = new manageworkerform();
                frm4.Name = "frm4";
                frm4.Show();

            }
            else
            {
                opend.BringToFront();
            }
            //manageworkerform frm4 = new manageworkerform();
            //frm4.Show();
        }

        private void button5_Click(object sender, EventArgs e)
        {
            Form opend = Application.OpenForms["frm5"];
            if (opend == null)
            {
                contractsform frm5 = new contractsform();
                frm5.Name = "frm5";
                frm5.Show();

            }
            else
            {
                opend.BringToFront();
            }
            //contractsform frm5 = new contractsform();
            //frm5.Show();
        }

        private void button2_Click(object sender, EventArgs e)
        {
            Form opend = Application.OpenForms["frm6"];
            if (opend == null)
            {
                ReportsForm frm6 = new ReportsForm();
                frm6.Name = "frm6";
                frm6.Show();

            }
            else
            {
                opend.BringToFront();
            }
            //ReportsForm frm6 = new ReportsForm();
            //frm6.Show();
        }

        private void button7_Click(object sender, EventArgs e)
        {
            Form opend = Application.OpenForms["frm7"];
            if (opend == null)
            {
                Form8 frm7 = new Form8();
                frm7.Name = "frm7";
                frm7.Show();

            }
            else
            {
                opend.BringToFront();
            }
            //Form8 frm7 = new Form8();
            //frm7.Show();
        }

        private void button4_Click(object sender, EventArgs e)
        {
            Form opend = Application.OpenForms["frm8"];
            if (opend == null)
            {
                AddJobForm frm8 = new AddJobForm();
                frm8.Name = "frm8";
                frm8.Show();

            }
            else
            {
                opend.BringToFront();
            }
            //AddJobForm frm8 = new AddJobForm();
            //frm8.Show();
        }

        private void button3_Click(object sender, EventArgs e)
        {
            Form opend = Application.OpenForms["frm9"];
            if (opend == null)
            {
                AddNationalityForm frm9 = new AddNationalityForm();
                frm9.Name = "frm9";
                frm9.Show();

            }
            else
            {
                opend.BringToFront();
            }
            //AddNationalityForm frm9 = new AddNationalityForm();
            //frm9.Show();
        }

        private void button10_Click(object sender, EventArgs e)
        {
            //Application.Exit();
            Environment.Exit(0);

        }

        private void HomeScreen_Load(object sender, EventArgs e)
        {
            timer1.Start();
            MessageBox.Show($"أهلاً وسهلاً {_username}", "ترحيب", MessageBoxButtons.OK, MessageBoxIcon.Information);
       
             
        }

        private void timer1_Tick(object sender, EventArgs e)
        {
            DateTime now = DateTime.Now;

            // إنشاء تقويم هجري وثقافة عربية
            HijriCalendar hijri = new HijriCalendar();
            CultureInfo ar = new CultureInfo("ar-SA");
            ar.DateTimeFormat.Calendar = hijri;

            // الحصول على التاريخ الهجري الحالي
            string hijriDate = DateTime.Now.ToString("dddd, dd MMMM yyyy هـ", ar);

           
            ar.DateTimeFormat.Calendar = new GregorianCalendar();

            string dateGregorian = DateTime.Now.ToString("dddd, dd MMMM yyyy م", ar);
            label1.Text = hijriDate +"\n" +dateGregorian +"\n"+ DateTime.Now.ToString("hh:mm:ss tt", new System.Globalization.CultureInfo("ar-SA"));

        }

        private void button12_Click(object sender, EventArgs e)
        {
            //try
            //{
            //    string databaseName = "project_db";
            //    string backupPath = "";

            //    // اختيار مكان الحفظ
            //    SaveFileDialog sfd = new SaveFileDialog();
            //    sfd.Filter = "Backup Files (*.bak)|*.bak";
            //    sfd.Title = "اختر مكان حفظ النسخة الاحتياطية";
            //    sfd.FileName = $"{databaseName}_{DateTime.Now:yyyyMMdd_HHmmss}.bak";

            //    if (sfd.ShowDialog() == DialogResult.OK)
            //    {
            //        backupPath = sfd.FileName;

            //        using (SqlConnection conn = new SqlConnection(connectionString))
            //        {
            //            string sql = $@"
            //                BACKUP DATABASE [{databaseName}]
            //                TO DISK = N'{backupPath}'
            //                WITH NOFORMAT, NOINIT,
            //                NAME = N'{databaseName}-Full Database Backup',
            //                SKIP, NOREWIND, NOUNLOAD, STATS = 10";

            //            SqlCommand cmd = new SqlCommand(sql, conn);
            //            conn.Open();
            //            cmd.ExecuteNonQuery();
            //            conn.Close();
            //        }

            //        MessageBox.Show($"✅ تم إنشاء النسخة الاحتياطية بنجاح في:\n{backupPath}",
            //            "نجاح", MessageBoxButtons.OK, MessageBoxIcon.Information);
            //    }
            //}
            //catch (Exception ex)
            //{
            //    MessageBox.Show($"❌ حدث خطأ أثناء النسخ الاحتياطي:\n{ex.Message}",
            //        "خطأ", MessageBoxButtons.OK, MessageBoxIcon.Error);
            //}

        }

        private void button11_Click(object sender, EventArgs e)
        {
            //try
            //{
            //    string databaseName = "project_db";
            //    string backupFile = "";

            //    // اختيار ملف النسخة الاحتياطية
            //    OpenFileDialog ofd = new OpenFileDialog();
            //    ofd.Filter = "Backup Files (*.bak)|*.bak";
            //    ofd.Title = "اختر ملف النسخة الاحتياطية";

            //    if (ofd.ShowDialog() == DialogResult.OK)
            //    {
            //        backupFile = ofd.FileName;

            //        using (SqlConnection conn = new SqlConnection(connectionString))
            //        {
            //            string sql = $@"
            //                ALTER DATABASE [{databaseName}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
            //                RESTORE DATABASE [{databaseName}] FROM DISK = N'{backupFile}' WITH REPLACE;
            //                ALTER DATABASE [{databaseName}] SET MULTI_USER;";

            //            SqlCommand cmd = new SqlCommand(sql, conn);
            //            conn.Open();
            //            cmd.ExecuteNonQuery();
            //            conn.Close();
            //        }

            //        MessageBox.Show("✅ تم استعادة قاعدة البيانات بنجاح.",
            //            "نجاح", MessageBoxButtons.OK, MessageBoxIcon.Information);
            //    }
            //}
            //catch (Exception ex)
            //{
            //    MessageBox.Show($"❌ حدث خطأ أثناء الاستعادة:\n{ex.Message}",
            //        "خطأ", MessageBoxButtons.OK, MessageBoxIcon.Error);
            //}
        
    }

      

        private void label2_Click(object sender, EventArgs e)
        {
       
        }

        private void button13_Click(object sender, EventArgs e)
        {
            Form opend = Application.OpenForms["frm10"];
            if (opend == null)
            {
                Form9 frm10 = new Form9();
                frm10.Name = "frm10";
                frm10.Show();

            }
            else
            {
                opend.BringToFront();
            }
            //Form9 frm10 = new Form9();
            //frm10.Show();
        }

        private void button14_Click(object sender, EventArgs e)
        {
            Form opend = Application.OpenForms["frm11"];
            if (opend == null)
            {
                Form10 frm11 = new Form10();
                frm11.Name = "frm11";
                frm11.Show();

            }
            else
            {
                opend.BringToFront();
            }
            //Form10 frm11 = new Form10();
            //frm11.Show();
        }

        private void button15_Click(object sender, EventArgs e)
        {
            Form opend = Application.OpenForms["frm12"];
            if (opend == null)
            {
                FormSetting frm12 = new FormSetting();
                frm12.Name = "frm12";
                frm12.Show();

            }
            else
            {
                opend.BringToFront();
            }
            
        }

        private void HomeScreen_FormClosing(object sender, FormClosingEventArgs e)
        {
            Environment.Exit(0);

        }
    }
}
