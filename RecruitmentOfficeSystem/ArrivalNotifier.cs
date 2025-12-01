using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace RecruitmentOfficeSystem
{
    internal class ArrivalNotifier : ApplicationContext
    {
        private NotifyIcon notifyIcon;
        private Timer timer;
        private string connectionString = @"Data Source=192.168.100.140,1433;Initial Catalog=project_db;User ID=sa;Password=1234;";
        private int refreshIntervalMs = 10000; // 10 ثواني
        private Dictionary<int, int> lastNotifiedHour = new Dictionary<int, int>();
        public ArrivalNotifier()
        {
            // إعداد NotifyIcon
            notifyIcon = new NotifyIcon();
            notifyIcon.Icon = SystemIcons.Information;
            notifyIcon.Visible = true;
            notifyIcon.Text = "نظام متابعة الوصولات";

            // إعداد Timer
            timer = new Timer();
            timer.Interval = refreshIntervalMs;
            timer.Tick += Timer_Tick;
            timer.Start();
        }

        private void Timer_Tick(object sender, EventArgs e)
        {
            try
            {
                CheckArrivalNotifications();
            }
            catch { /* تجاهل الأخطاء مؤقتًا */ }
        }

        private void ShowNotification(string message)
        {
            notifyIcon.BalloonTipTitle = "تنبيه الوصول";
            notifyIcon.BalloonTipText = message;
            notifyIcon.ShowBalloonTip(5000); // يظهر 5 ثواني
        }

        private void CheckArrivalNotifications()
        {
            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                conn.Open();

                string query = @"
                    SELECT a.ArrivalID, cl.FullName AS ClientName, a.ArrivalDay, a.ArrivalTime
                    FROM Arrivals a
                    INNER JOIN Contracts c ON a.ContractID = c.ContractID
                    INNER JOIN Clients cl ON c.ClientID = cl.ClientID
                    WHERE a.ArrivalStatus = N'ماوصل'";

                SqlDataAdapter adapter = new SqlDataAdapter(query, conn);
                DataTable dt = new DataTable();
                adapter.Fill(dt);

                foreach (DataRow row in dt.Rows)
                {
                    if (row["ArrivalID"] == DBNull.Value || row["ArrivalDay"] == DBNull.Value || row["ArrivalTime"] == DBNull.Value)
                        continue;

                    int id = Convert.ToInt32(row["ArrivalID"]);
                    DateTime arrivalDate = ((DateTime)row["ArrivalDay"]).Date;
                    TimeSpan arrivalTime = (TimeSpan)row["ArrivalTime"];
                    DateTime arrivalDateTime = arrivalDate + arrivalTime;

                    TimeSpan diff = arrivalDateTime - DateTime.Now;
                    int hoursLeft = (int)Math.Ceiling(diff.TotalHours);

                    if (hoursLeft <= 5 && hoursLeft > 0)
                    {
                        if (!lastNotifiedHour.ContainsKey(id) || lastNotifiedHour[id] != hoursLeft)
                        {
                            string message = $"⏱ باقي أقل من {hoursLeft} ساعات للوصول لعمالة العميل {row["ClientName"]}.";
                            ShowNotification(message);
                            lastNotifiedHour[id] = hoursLeft;
                        }
                    }

                    // إذا الوقت انتهى
                    if (diff.TotalSeconds <= 0 && (!lastNotifiedHour.ContainsKey(id) || lastNotifiedHour[id] != -1))
                    {
                        string message = $"✅ عمالة العميل {row["ClientName"]} تم وصوله الآن.";
                        ShowNotification(message);
                        lastNotifiedHour[id] = -1;
                    }
                }
            }
        }
        protected override void ExitThreadCore()
        {
            notifyIcon.Visible = false;
            notifyIcon.Dispose();
            base.ExitThreadCore();
        }
    }
}
