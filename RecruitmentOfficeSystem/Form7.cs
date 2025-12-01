using Npgsql;   // ← المهم
using NpgsqlTypes;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.Windows.Forms;


namespace RecruitmentOfficeSystem
{
    public partial class arrivemanageform : Form
    {
        string connectionString =
          "Host=db.cpkbrmjiomjgdnnotbnb.supabase.co;" +
              "Port=5432;" +
              "Database=postgres;" +
              "Username=postgres;" +
              "Password=@@@R19ec27@@@;" +
              "SSL Mode=Require;" +
              "Trust Server Certificate=true;";

        private Timer searchTimer;
        private int searchDelay = 500; // نصف ثانية تأخير للبحث
        private System.Windows.Forms.Timer timer2;
        private bool isEditing = false; // هذا لمنع التحديث أثناء التعديل
        private int refreshIntervalMs = 10000; // الوقت بالمللي ثانية (10 ثواني)
        private Dictionary<int, int> lastNotifiedHour = new Dictionary<int, int>();





        public arrivemanageform()
        {
            InitializeComponent();
            LoadContractsCombo();
            LoadArrivals();
            ColorRows();
            //Editbtn.Enabled = false;

            // تهيئة Timer للبحث
            searchTimer = new Timer();
            searchTimer.Interval = searchDelay;
            searchTimer.Tick += searchTimer_Tick_1;
            // ضبط فورمات الـ DateTimePicker عند التحميل أو في الـ Designer
            dtpArrivalTime.Format = DateTimePickerFormat.Custom;
            dtpArrivalTime.CustomFormat = "hh:mm tt"; // 12 ساعة، ساعة ودقيقة فقط
            dtpArrivalTime.ShowUpDown = true;         // يظهر الساعات والدقائق فقط (لا يوجد Calendar)
            timer2 = new System.Windows.Forms.Timer();
            timer2.Interval = refreshIntervalMs;  // كل 10 ثواني
            timer2.Tick += Timer2_Tick;           // عند كل Tick ينفذ الدالة Timer2_Tick
            timer2.Start();                        // تشغيل التايمر
            notifyIcon1.Icon = SystemIcons.Information;
            notifyIcon1.Visible = true;

        }
        private void ShowPersistentNotification(string message)
        {
            MessageBox.Show(message, "تنبيه الوصول", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void ShowNotification(string message)
        {
            notifyIcon1.BalloonTipTitle = "تنبيه الوصول";
            notifyIcon1.BalloonTipText = message;
            notifyIcon1.ShowBalloonTip(60000); // يظهر 5 ثواني
        }

        private void CheckArrivalNotifications()
        {
            if (dgvarrival.DataSource == null) return;
            DataTable dt = (DataTable)dgvarrival.DataSource;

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
                        ShowNotification($"باقي أقل من {hoursLeft} ساعات للوصول لعمالة العميل {row["ClientName"]}.");
                        ShowPersistentNotification($"باقي أقل من {hoursLeft} ساعات للوصول لعمالة العميل {row["ClientName"]}.");
                        lastNotifiedHour[id] = hoursLeft;
                    }
                }
            }
        }

        private void Timer2_Tick(object sender, EventArgs e)
        {
            if (isEditing) return;

            timer2.Stop();

            try
            {
                UpdateRemainingTimes();
                UpdateArrivalStatusIfDue(); // تحديث الحالة في DB فقط
                CheckArrivalNotifications();
                ColorRows(true);
            }
            finally
            {
                timer2.Start();
            }
        }

        private void UpdateRemainingTimes()
        {
            if (dgvarrival.DataSource == null) return;
            DataTable dt = (DataTable)dgvarrival.DataSource;

            if (!dt.Columns.Contains("RemainingMinutes"))
                dt.Columns.Add("RemainingMinutes", typeof(double));

            if (!dt.Columns.Contains("RemainingTime"))
                dt.Columns.Add("RemainingTime", typeof(string));

            foreach (DataRow row in dt.Rows)
            {
                if (row["ArrivalDay"] != DBNull.Value && row["ArrivalTime"] != DBNull.Value)
                {
                    DateTime arrivalDate = ((DateTime)row["ArrivalDay"]).Date;
                    TimeSpan arrivalTime = (TimeSpan)row["ArrivalTime"];
                    DateTime arrivalDateTime = arrivalDate + arrivalTime;
                    TimeSpan diff = arrivalDateTime - DateTime.Now;

                    row["RemainingMinutes"] = diff.TotalMinutes > 0 ? diff.TotalMinutes : 0;
                    row["RemainingTime"] = diff.TotalSeconds > 0 ? $"{(int)diff.TotalHours}س {diff.Minutes}د" : "انتهى";
                }
                else
                {
                    row["RemainingMinutes"] = double.MaxValue;
                    row["RemainingTime"] = "-";
                }
            }
        }
        private void arrivemanageform_FormClosing(object sender, FormClosingEventArgs e)
        {
            if (timer2 != null)
            {
                timer2.Stop();
                timer2.Tick -= Timer2_Tick;
                timer2.Dispose();
                timer2 = null;
            }
        }



        // --------------------- البحث ---------------------
        private void PerformSearch()
        {
            string filter = txtSearch.Text.Trim();
            string searchBy = cmbSearchBy.SelectedItem?.ToString();

            using (NpgsqlConnection conn = new NpgsqlConnection(connectionString))
            {
                conn.Open();

                string query = @"
                SELECT 
                    a.arrivalid    AS ""ArrivalID"",
                    c.contractid   AS ""ContractID"",
                    cl.fullname    AS ""ClientName"",
                    w.fullname     AS ""WorkerName"",
                    a.arrivalday   AS ""ArrivalDay"",
                    a.arrivaltime  AS ""ArrivalTime"",
                    a.airport      AS ""Airport"",
                    a.flightnumber AS ""FlightNumber"",
                    a.arrivalstatus AS ""ArrivalStatus"",
                    a.note         AS ""ArrivalNote""
                FROM arrivals a
                INNER JOIN contracts c ON a.contractid = c.contractid
                INNER JOIN clients cl ON c.clientid = cl.clientid
                INNER JOIN workers w ON c.workerid = w.workerid
                WHERE 1=1";

                if (!string.IsNullOrEmpty(filter))
                {
                    switch (searchBy)
                    {
                        case "اسم العميل":
                            query += " AND cl.fullname LIKE @filter";
                            break;
                        case "اسم العمالة":
                            query += " AND w.fullname LIKE @filter";
                            break;
                        case "تاريخ الوصول":
                            query += " AND TO_CHAR(a.arrivalday, 'YYYY-MM-DD') LIKE @filter";
                            break;
                        case "المطار":
                            query += " AND a.airport LIKE @filter";
                            break;
                        case "الرحلة":
                            query += " AND a.flightnumber LIKE @filter";
                            break;
                        case "الحالة":
                            query += " AND a.arrivalstatus LIKE @filter";
                            break;
                        default:
                            query += @" AND (
                                cl.fullname LIKE @filter OR 
                                w.fullname LIKE @filter OR
                                TO_CHAR(a.arrivalday, 'YYYY-MM-DD') LIKE @filter OR
                                a.airport LIKE @filter OR
                                a.flightnumber LIKE @filter OR
                                a.arrivalstatus LIKE @filter
                            )";
                            break;
                    }
                }

                query += " ORDER BY a.arrivalday, a.arrivaltime";

                using (NpgsqlCommand cmd = new NpgsqlCommand(query, conn))
                {
                    cmd.Parameters.Add(new NpgsqlParameter("@filter", NpgsqlDbType.Varchar) { Value = "%" + filter + "%" });

                    DataTable dt = new DataTable();
                    using (NpgsqlDataAdapter adapter = new NpgsqlDataAdapter(cmd))
                    {
                        adapter.Fill(dt);
                    }

                    if (!dt.Columns.Contains("RemainingTime"))
                        dt.Columns.Add("RemainingTime", typeof(string));

                    foreach (DataRow dr in dt.Rows)
                    {
                        if (dr["ArrivalDay"] != DBNull.Value && dr["ArrivalTime"] != DBNull.Value)
                        {
                            DateTime arrivalDate = Convert.ToDateTime(dr["ArrivalDay"]);
                            TimeSpan arrivalTime = (TimeSpan)dr["ArrivalTime"];
                            DateTime arrivalDateTime = arrivalDate.Date + arrivalTime;
                            TimeSpan diff = arrivalDateTime - DateTime.Now;
                            dr["RemainingTime"] = diff.TotalSeconds > 0 ? $"{(int)diff.TotalHours}س {diff.Minutes}د" : "انتهى";
                        }
                        else
                        {
                            dr["RemainingTime"] = "-";
                        }
                    }

                    dgvarrival.DataSource = dt;

                    // ضبط رؤوس أعمدة العرض (بقيت بنفس PascalCase في DataTable لأننا أعطيناها aliases)
                    if (dgvarrival.Columns["ArrivalDay"] != null)
                        dgvarrival.Columns["ArrivalDay"].HeaderText = "تاريخ الوصول";
                    if (dgvarrival.Columns["ArrivalTime"] != null)
                        dgvarrival.Columns["ArrivalTime"].HeaderText = "وقت الوصول";
                    if (dgvarrival.Columns.Contains("RemainingTime"))
                        dgvarrival.Columns["RemainingTime"].HeaderText = "المتبقي من الوصول";
                    if (dgvarrival.Columns["ContractID"] != null)
                        dgvarrival.Columns["ContractID"].HeaderText = "رقم العقد";
                    if (dgvarrival.Columns["ClientName"] != null)
                        dgvarrival.Columns["ClientName"].HeaderText = "اسم العميل";
                    if (dgvarrival.Columns["WorkerName"] != null)
                        dgvarrival.Columns["WorkerName"].HeaderText = "اسم العامل";
                    if (dgvarrival.Columns["Airport"] != null)
                        dgvarrival.Columns["Airport"].HeaderText = "المطار";
                    if (dgvarrival.Columns["FlightNumber"] != null)
                        dgvarrival.Columns["FlightNumber"].HeaderText = "رقم الرحلة";
                    if (dgvarrival.Columns["ArrivalStatus"] != null)
                        dgvarrival.Columns["ArrivalStatus"].HeaderText = "الحالة";
                    if (dgvarrival.Columns["ArrivalNote"] != null)
                        dgvarrival.Columns["ArrivalNote"].HeaderText = "الملاحظات";

                    dgvarrival.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
                    ColorRows();
                }
            }
        }
        private void txtSearch_TextChanged(object sender, EventArgs e)
        {
            searchTimer.Stop();
            searchTimer.Start();
        }

        // --------------------- تحميل العقود ---------------------
        private void LoadContractsCombo()
        {
            using (NpgsqlConnection conn = new NpgsqlConnection(connectionString))
            {
                conn.Open();
                string q = @"
                    SELECT c.contractid AS ""ContractID"", cl.fullname || ' - ' || w.fullname AS ""ContractDisplay""
                    FROM contracts c
                    INNER JOIN clients cl ON c.clientid = cl.clientid
                    INNER JOIN workers w ON c.workerid = w.workerid
                    ORDER BY c.contractid";
                using (NpgsqlCommand cmd = new NpgsqlCommand(q, conn))
                {
                    DataTable dt = new DataTable();
                    using (NpgsqlDataAdapter adapter = new NpgsqlDataAdapter(cmd))
                    {
                        adapter.Fill(dt);
                    }

                    cmbContract.DisplayMember = "ContractDisplay";
                    cmbContract.ValueMember = "ContractID";
                    cmbContract.DataSource = dt;
                    cmbContract.SelectedIndex = -1;
                }
            }

            cmbStatus.Items.Clear();
            cmbStatus.Items.AddRange(new string[] { "وصل", "ماوصل" });
            cmbStatus.SelectedIndex = -1;
        }

        // --------------------- تحميل الوصولات ---------------------
        private void LoadArrivals()
        {
            using (NpgsqlConnection conn = new NpgsqlConnection(connectionString))
            {
                conn.Open();
                string q = @"
                    SELECT 
                        a.arrivalid     AS ""ArrivalID"",
                        c.contractid    AS ""ContractID"",
                        cl.fullname     AS ""ClientName"",
                        w.fullname      AS ""WorkerName"",
                        a.arrivalday    AS ""ArrivalDay"",
                        a.arrivaltime   AS ""ArrivalTime"",
                        a.airport       AS ""Airport"",
                        a.flightnumber  AS ""FlightNumber"",
                        a.arrivalstatus AS ""ArrivalStatus"",
                        a.note          AS ""ArrivalNote"",
                        a.operationtime AS ""OperationTime""
                    FROM arrivals a
                    INNER JOIN contracts c ON a.contractid = c.contractid
                    INNER JOIN clients cl ON c.clientid = cl.clientid
                    INNER JOIN workers w ON c.workerid = w.workerid
                    ORDER BY a.arrivalday, a.arrivaltime";
                using (NpgsqlCommand cmd = new NpgsqlCommand(q, conn))
                {
                    DataTable dt = new DataTable();
                    using (NpgsqlDataAdapter adapter = new NpgsqlDataAdapter(cmd))
                    {
                        adapter.Fill(dt);
                    }

                    if (!dt.Columns.Contains("RemainingTime"))
                        dt.Columns.Add("RemainingTime", typeof(string));
                    if (!dt.Columns.Contains("RemainingMinutes"))
                        dt.Columns.Add("RemainingMinutes", typeof(double));

                    foreach (DataRow row in dt.Rows)
                    {
                        if (row["ArrivalDay"] != DBNull.Value && row["ArrivalTime"] != DBNull.Value)
                        {
                            DateTime arrivalDate = ((DateTime)row["ArrivalDay"]).Date;
                            TimeSpan arrivalTime = (TimeSpan)row["ArrivalTime"];
                            DateTime arrivalDateTime = arrivalDate + arrivalTime;
                            TimeSpan diff = arrivalDateTime - DateTime.Now;

                            row["RemainingMinutes"] = diff.TotalMinutes > 0 ? diff.TotalMinutes : 0;
                            row["RemainingTime"] = diff.TotalSeconds > 0 ? $"{(int)diff.TotalHours}س {diff.Minutes}د" : "انتهى";
                        }
                        else
                        {
                            row["RemainingMinutes"] = double.MaxValue;
                            row["RemainingTime"] = "-";
                        }

                        int id = Convert.ToInt32(row["ArrivalID"]);
                        if (!lastNotifiedHour.ContainsKey(id))
                            lastNotifiedHour[id] = -1;
                    }

                    dgvarrival.DataSource = dt;
                    if (dgvarrival.Columns.Contains("RemainingMinutes"))
                        dgvarrival.Columns["RemainingMinutes"].Visible = false;

                    dgvarrival.Columns["ArrivalID"].Visible = false;
                    dgvarrival.Columns["ContractID"].HeaderText = "رقم العقد";
                    dgvarrival.Columns["ClientName"].HeaderText = "اسم العميل";
                    dgvarrival.Columns["WorkerName"].HeaderText = "اسم العامل";
                    dgvarrival.Columns["ArrivalDay"].HeaderText = "تاريخ الوصول";
                    dgvarrival.Columns["ArrivalTime"].HeaderText = "وقت الوصول";
                    dgvarrival.Columns["RemainingTime"].HeaderText = "المتبقي من الوصول";
                    dgvarrival.Columns["Airport"].HeaderText = "المطار";
                    dgvarrival.Columns["FlightNumber"].HeaderText = "رقم الرحلة";
                    dgvarrival.Columns["ArrivalStatus"].HeaderText = "الحالة";
                    dgvarrival.Columns["ArrivalNote"].HeaderText = "الملاحظات";
                    dgvarrival.Columns["OperationTime"].HeaderText = "وقت العملية";
                    dgvarrival.Columns["OperationTime"].DisplayIndex = 11;

                    dgvarrival.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
                    foreach (DataGridViewColumn col in dgvarrival.Columns)
                        col.SortMode = DataGridViewColumnSortMode.NotSortable;

                    dgvarrival.CellFormatting -= dgvarrival_CellFormatting;
                    dgvarrival.CellFormatting += dgvarrival_CellFormatting;

                    ColorRows();
                }
            }
        }

        private void dgvarrival_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (dgvarrival.Columns[e.ColumnIndex].Name == "ArrivalTime" &&
                e.Value != null && e.Value != DBNull.Value)
            {
                TimeSpan time = (TimeSpan)e.Value;
                DateTime dt = DateTime.Today + time;
                e.Value = dt.ToString("hh:mm tt");
                e.FormattingApplied = true;
            }
        }
        private void ClearFields()
        {
            cmbContract.SelectedIndex = -1;
            cmbStatus.SelectedIndex = -1;
            txtAirport.Clear();
            txtFlight.Clear();
            txtNote.Clear();
            dtpArrivalDate.Value = DateTime.Now;
            dtpArrivalTime.Value = DateTime.Now;
            //Editbtn.Enabled = false;
            txtSearch.Clear();
            dtpFrom.Value = DateTime.Now;
            dtpTo.Value = DateTime.Now;
            LoadArrivals();
        }

        private bool IsRowValid(DataGridViewRow row)
        {
            if (row == null) return false;
            if (row.IsNewRow) return false;
            if (row.DataGridView == null) return false;
            if (!row.DataGridView.Columns.Contains("ArrivalID")) return false;

            object idValue = row.Cells["ArrivalID"].Value;
            if (idValue == null || idValue == DBNull.Value) return false;
            if (!int.TryParse(idValue.ToString(), out int id)) return false;
            return id > 0;
        }

        // --------------------- إضافة وصول ---------------------
        private void Addbtn_Click(object sender, EventArgs e)
        {
            isEditing = true;
            timer2.Stop();

            if (cmbContract.SelectedValue == null || cmbStatus.SelectedItem == null)
            {
                MessageBox.Show("⚠️ تعبئة جميع الحقول.", "تنبيه", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                isEditing = false;
                timer2.Start();
                return;
            }

            int contractId = Convert.ToInt32(cmbContract.SelectedValue);
            DateTime day = dtpArrivalDate.Value.Date;
            TimeSpan time = dtpArrivalTime.Value.TimeOfDay;
            string airport = txtAirport.Text.Trim();
            string flight = txtFlight.Text.Trim();
            string status = cmbStatus.SelectedItem.ToString();
            string note = txtNote.Text.Trim();

            using (NpgsqlConnection conn = new NpgsqlConnection(connectionString))
            {
                conn.Open();

                using (NpgsqlCommand checkCmd = new NpgsqlCommand(@"
                    SELECT COUNT(*) FROM arrivals
                    WHERE contractid = @contractId AND arrivalday = @day AND arrivaltime = @time", conn))
                {
                    checkCmd.Parameters.Add(new NpgsqlParameter("@contractId", NpgsqlDbType.Integer) { Value = contractId });
                    checkCmd.Parameters.Add(new NpgsqlParameter("@day", NpgsqlDbType.Date) { Value = day });
                    checkCmd.Parameters.Add(new NpgsqlParameter("@time", NpgsqlDbType.Time) { Value = time });

                    int exists = Convert.ToInt32(checkCmd.ExecuteScalar());
                    if (exists > 0)
                    {
                        MessageBox.Show("⚠️ هذا الوصول موجود مسبقًا!", "تنبيه");
                        isEditing = false;
                        timer2.Start();
                        return;
                    }
                }

                using (NpgsqlCommand cmd = new NpgsqlCommand(@"
                    INSERT INTO arrivals
                    (contractid, arrivalday, arrivaltime, airport, flightnumber, arrivalstatus, note, operationtime)
                    VALUES (@contractId, @day, @time, @airport, @flight, @status, @note, @operationTime)", conn))
                {
                    cmd.Parameters.Add(new NpgsqlParameter("@contractId", NpgsqlDbType.Integer) { Value = contractId });
                    cmd.Parameters.Add(new NpgsqlParameter("@day", NpgsqlDbType.Date) { Value = day });
                    cmd.Parameters.Add(new NpgsqlParameter("@time", NpgsqlDbType.Time) { Value = time });
                    cmd.Parameters.Add(new NpgsqlParameter("@airport", NpgsqlDbType.Varchar) { Value = string.IsNullOrEmpty(airport) ? (object)DBNull.Value : airport });
                    cmd.Parameters.Add(new NpgsqlParameter("@flight", NpgsqlDbType.Varchar) { Value = string.IsNullOrEmpty(flight) ? (object)DBNull.Value : flight });
                    cmd.Parameters.Add(new NpgsqlParameter("@status", NpgsqlDbType.Varchar) { Value = status });
                    cmd.Parameters.Add(new NpgsqlParameter("@note", NpgsqlDbType.Text) { Value = string.IsNullOrEmpty(note) ? (object)DBNull.Value : note });
                    cmd.Parameters.Add(new NpgsqlParameter("@operationTime", NpgsqlDbType.TimestampTz) { Value = DateTime.UtcNow });

                    cmd.ExecuteNonQuery();
                }
            }

            MessageBox.Show("✅ تم إضافة الوصول بنجاح", "تم");
            LoadArrivals();
            ClearFields();
            isEditing = false;
            timer2.Start();
        }

        // --------------------- تعديل وصول ---------------------
        private void Editbtn_Click(object sender, EventArgs e)
        {
            if (dgvarrival.SelectedRows.Count == 0)
            {
                MessageBox.Show("⚠️ يرجى اختيار سجل صالح للتعديل.", "تم", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            DataGridViewRow current = dgvarrival.CurrentRow;
            if (current == null || !IsRowValid(current))
            {
                MessageBox.Show("⚠️ يرجى اختيار سجل صالح للتعديل.", "تم", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            isEditing = true;
            timer2.Stop();

            try
            {
                int arrivalId = Convert.ToInt32(current.Cells["ArrivalID"].Value);
                int contractId = Convert.ToInt32(cmbContract.SelectedValue);
                DateTime day = dtpArrivalDate.Value.Date;
                TimeSpan time = dtpArrivalTime.Value.TimeOfDay;
                string airport = txtAirport.Text.Trim();
                string flight = txtFlight.Text.Trim();
                string note = txtNote.Text.Trim();

                DateTime arrivalDateTime = day + time;
                string newStatus;
                string message;

                if (arrivalDateTime <= DateTime.Now)
                {
                    newStatus = "وصل";
                    message = $"✅ العميل تم وصوله الآن.";
                }
                else
                {
                    newStatus = "ماوصل";
                    TimeSpan diff = arrivalDateTime - DateTime.Now;
                    message = $"⏱ باقي {diff.Hours}س {diff.Minutes}د للوصول.";
                }

                using (NpgsqlConnection conn = new NpgsqlConnection(connectionString))
                {
                    conn.Open();
                    using (NpgsqlCommand cmd = new NpgsqlCommand(@"
                        UPDATE arrivals
                        SET contractid = @contractId,
                            arrivalday = @day,
                            arrivaltime = @time,
                            airport = @airport,
                            flightnumber = @flight,
                            note = @note,
                            arrivalstatus = @status,
                            operationtime = @operationTime
                        WHERE arrivalid = @id", conn))
                    {
                        cmd.Parameters.Add(new NpgsqlParameter("@contractId", NpgsqlDbType.Integer) { Value = contractId });
                        cmd.Parameters.Add(new NpgsqlParameter("@day", NpgsqlDbType.Date) { Value = day });
                        cmd.Parameters.Add(new NpgsqlParameter("@time", NpgsqlDbType.Time) { Value = time });
                        cmd.Parameters.Add(new NpgsqlParameter("@airport", NpgsqlDbType.Varchar) { Value = string.IsNullOrEmpty(airport) ? (object)DBNull.Value : airport });
                        cmd.Parameters.Add(new NpgsqlParameter("@flight", NpgsqlDbType.Varchar) { Value = string.IsNullOrEmpty(flight) ? (object)DBNull.Value : flight });
                        cmd.Parameters.Add(new NpgsqlParameter("@note", NpgsqlDbType.Text) { Value = string.IsNullOrEmpty(note) ? (object)DBNull.Value : note });
                        cmd.Parameters.Add(new NpgsqlParameter("@status", NpgsqlDbType.Varchar) { Value = newStatus });
                        cmd.Parameters.Add(new NpgsqlParameter("@operationTime", NpgsqlDbType.TimestampTz) { Value = DateTime.UtcNow });
                        cmd.Parameters.Add(new NpgsqlParameter("@id", NpgsqlDbType.Integer) { Value = arrivalId });

                        cmd.ExecuteNonQuery();
                    }
                }

                ShowNotification(message);
                ShowPersistentNotification(message);

                LoadArrivals();
                ClearFields();
                MessageBox.Show("✅ تم تعديل الوصول بنجاح", "تم");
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

        // --------------------- حذف وصول ---------------------
        private void Deletebtn_Click(object sender, EventArgs e)
        {
            isEditing = true;
            timer2.Stop();

            if (dgvarrival.SelectedRows.Count == 0)
            {
                MessageBox.Show("⚠️ يرجى اختيار سجل للحذف.", "تنبيه", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                isEditing = false;
                timer2.Start();
                return;
            }

            DataGridViewRow row = dgvarrival.SelectedRows[0];

            if (row.Cells["ArrivalID"].Value == null || row.Cells["ArrivalID"].Value == DBNull.Value)
            {
                MessageBox.Show("⚠️ يرجى اختيار سجل للحذف.", "تنبيه", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                ClearFields();
                isEditing = false;
                timer2.Start();
                return;
            }

            if (!int.TryParse(row.Cells["ArrivalID"].Value.ToString(), out int arrivalId) || arrivalId <= 0)
            {
                MessageBox.Show("⚠️ رقم السجل غير صالح.", "تحذير", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                ClearFields();
                isEditing = false;
                timer2.Start();
                return;
            }

            DialogResult result = MessageBox.Show(
                "هل أنت متأكد من حذف هذا السجل؟",
                "تأكيد الحذف",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning
            );

            if (result != DialogResult.Yes)
            {
                isEditing = false;
                timer2.Start();
                return;
            }

            try
            {
                using (NpgsqlConnection conn = new NpgsqlConnection(connectionString))
                {
                    conn.Open();
                    using (NpgsqlCommand cmd = new NpgsqlCommand("DELETE FROM arrivals WHERE arrivalid = @id", conn))
                    {
                        cmd.Parameters.Add(new NpgsqlParameter("@id", NpgsqlDbType.Integer) { Value = arrivalId });
                        int affected = cmd.ExecuteNonQuery();

                        if (affected > 0)
                            MessageBox.Show("✅ تم حذف السجل بنجاح.", "تم");
                        else
                            MessageBox.Show("⚠️ لم يتم العثور على السجل المطلوب.", "تحذير", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    }
                }

                LoadArrivals();
                ClearFields();
            }
            catch (Exception ex)
            {
                MessageBox.Show("حدث خطأ أثناء الحذف:\n" + ex.Message, "خطأ", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            isEditing = false;
            timer2.Start();
        }

        private void dgvarrival_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0 || e.RowIndex >= dgvarrival.Rows.Count)
            {
                ClearFields();
                return;
            }

            DataGridViewRow row = dgvarrival.Rows[e.RowIndex];
            if (!IsRowValid(row))
            {
                ClearFields();
                return;
            }

            cmbContract.SelectedValue = row.Cells["ContractID"].Value;
            txtAirport.Text = row.Cells["Airport"].Value?.ToString() ?? "";
            txtFlight.Text = row.Cells["FlightNumber"].Value?.ToString() ?? "";
            cmbStatus.SelectedItem = row.Cells["ArrivalStatus"].Value?.ToString() ?? "";
            txtNote.Text = row.Cells["ArrivalNote"].Value?.ToString() ?? "";

            if (row.Cells["ArrivalDay"].Value != DBNull.Value && row.Cells["ArrivalTime"].Value != DBNull.Value)
            {
                DateTime date = Convert.ToDateTime(row.Cells["ArrivalDay"].Value);
                TimeSpan time = (TimeSpan)row.Cells["ArrivalTime"].Value;
                dtpArrivalDate.Value = date;
                dtpArrivalTime.Value = DateTime.Today + time;
            }
            else
            {
                dtpArrivalDate.Value = DateTime.Now;
                dtpArrivalTime.Value = DateTime.Now;
            }

            Editbtn.Enabled = true;
        }
        private void btnClear_Click(object sender, EventArgs e)
        {
            ClearFields();
        }

        private void arrivemanageform_Load(object sender, EventArgs e)
        {
            cmbSearchBy.Items.AddRange(new string[]
                {
                    "الكل",
                    "اسم العميل",
                    "اسم العمالة",
                    "تاريخ الوصول",
                    "المطار",
                    "الرحلة",
                    "الحالة"
                });
            cmbSearchBy.SelectedIndex = 0;
            ColorRows();
        }

        private void searchTimer_Tick_1(object sender, EventArgs e)
        {
            searchTimer.Stop();
            PerformSearch();
        }




        private void checkedListBox1_ItemCheck(object sender, ItemCheckEventArgs e)
        {
            if (e.NewValue == CheckState.Checked)
            {
                for (int i = 0; i < checkedListBox1.Items.Count; i++)
                {
                    if (i != e.Index)
                        checkedListBox1.SetItemCheckState(i, CheckState.Unchecked);
                }
            }
            this.BeginInvoke(new Action(() => ApplyCheckedFilter()));
        }


        private void ApplyCheckedFilter()
        {
            if (dgvarrival.DataSource == null) return;

            string selected = checkedListBox1.CheckedItems.Count > 0 ? checkedListBox1.CheckedItems[0].ToString() : null;

            DataTable dt = (DataTable)dgvarrival.DataSource;

            // تحديث RemainingMinutes و RemainingTime
            foreach (DataRow row in dt.Rows)
            {
                if (row["ArrivalDay"] != DBNull.Value && row["ArrivalTime"] != DBNull.Value)
                {
                    DateTime arrivalDate = ((DateTime)row["ArrivalDay"]).Date;
                    TimeSpan arrivalTime = (TimeSpan)row["ArrivalTime"];
                    DateTime arrivalDateTime = arrivalDate + arrivalTime;

                    TimeSpan diff = arrivalDateTime - DateTime.Now;

                    row["RemainingMinutes"] = diff.TotalMinutes > 0 ? diff.TotalMinutes : 0;
                    row["RemainingTime"] = diff.TotalSeconds > 0 ? $"{(int)diff.TotalHours}س {diff.Minutes}د" : "انتهى";
                }
                else
                {
                    row["RemainingMinutes"] = double.MaxValue;
                    row["RemainingTime"] = "-";
                }
            }

            DataView dv = dt.DefaultView;

            if (string.IsNullOrEmpty(selected))
                dv.RowFilter = "";
            else
            {
                DateTime today = DateTime.Now.Date;
                switch (selected)
                {
                    case "وصل":
                        dv.RowFilter = "ArrivalStatus = 'وصل'";
                        break;
                    case "ماوصل":
                        dv.RowFilter = "ArrivalStatus = 'ماوصل'";
                        break;
                    case "اقل من 5 ساعات":
                        dv.RowFilter = "RemainingMinutes > 0 AND RemainingMinutes <= 300";
                        break;
                    case "اليوم":
                        dv.RowFilter = $"ArrivalDay = '{today:yyyy-MM-dd}'";
                        break;
                    case "بكرة":
                        dv.RowFilter = $"ArrivalDay = '{today.AddDays(1):yyyy-MM-dd}'";
                        break;
                    case "بعده":
                        dv.RowFilter = $"ArrivalDay > '{today.AddDays(1):yyyy-MM-dd}'";
                        break;
                }
            }

            ColorRows(true); // إعادة التلوين بعد الفلترة
        }

        // التلوين العادي
        private void ColorRows(bool filteredOnly = false)
        {
            foreach (DataGridViewRow row in dgvarrival.Rows)
            {
                if (row.IsNewRow) continue;
                if (filteredOnly && !row.Visible) continue;

                try
                {
                    if (row.Cells["ArrivalDay"].Value == DBNull.Value || row.Cells["ArrivalTime"].Value == DBNull.Value)
                    {
                        row.DefaultCellStyle.BackColor = Color.White;
                        continue;
                    }

                    DateTime arrivalDate = Convert.ToDateTime(row.Cells["ArrivalDay"].Value).Date;
                    TimeSpan arrivalTime = (TimeSpan)row.Cells["ArrivalTime"].Value;
                    DateTime arrivalDateTime = arrivalDate + arrivalTime;

                    double hoursLeft = (arrivalDateTime - DateTime.Now).TotalHours;

                    if (hoursLeft < 0) // الوقت انتهى → أخضر
                    {
                        row.DefaultCellStyle.BackColor = Color.LightGreen;
                    }
                    else if (hoursLeft <= 5 && arrivalDate == DateTime.Now.Date) // أقل من 5 ساعات → أحمر متدرج
                    {
                        int intensity = 255 - (int)((5 - hoursLeft) / 5 * 155); // من فاتح إلى غامق
                        intensity = Math.Max(100, Math.Min(255, intensity));
                        row.DefaultCellStyle.BackColor = Color.FromArgb(255, intensity, intensity);
                    }
                    else if (arrivalDate == DateTime.Now.Date) // اليوم وباقي أكثر من 5 ساعات → أصفر متدرج
                    {
                        int intensity = 255 - (int)(Math.Min((hoursLeft - 5) / 24 * 100, 155));
                        intensity = Math.Max(100, Math.Min(255, intensity));
                        row.DefaultCellStyle.BackColor = Color.Yellow;
                    }
                    else // بكرة أو بعده → أبيض
                    {
                        row.DefaultCellStyle.BackColor = Color.White;
                    }
                }
                catch
                {
                    row.DefaultCellStyle.BackColor = Color.White;
                }
            }
        }

        private void checkedListBox1_SelectedIndexChanged(object sender, EventArgs e)
        {

        }

        private void dtpArrivalTime_ValueChanged(object sender, EventArgs e)
        {

        }

        private void UpdateArrivalStatusIfDue()
        {
            var nowUtc = DateTime.UtcNow;
            using (NpgsqlConnection conn = new NpgsqlConnection(connectionString))
            {
                conn.Open();

                string selectQuery = @"
                    SELECT a.arrivalid AS ""ArrivalID"", cl.fullname AS ""ClientName""
                    FROM arrivals a
                    INNER JOIN contracts c ON a.contractid = c.contractid
                    INNER JOIN clients cl ON c.clientid = cl.clientid
                    WHERE a.arrivalstatus = 'ماوصل'
                      AND (a.arrivalday + a.arrivaltime) <= @now";

                using (NpgsqlCommand selectCmd = new NpgsqlCommand(selectQuery, conn))
                {
                   
                    selectCmd.Parameters.Add(new NpgsqlParameter("@now", NpgsqlDbType.TimestampTz) { Value = nowUtc });
                    DataTable dt = new DataTable();
                    using (NpgsqlDataAdapter da = new NpgsqlDataAdapter(selectCmd))
                    {
                        da.Fill(dt);
                    }

                    if (dt.Rows.Count > 0)
                    {
                        string updateQuery = @"
                            UPDATE arrivals
                            SET arrivalstatus = 'وصل', operationtime = @now
                            WHERE arrivalstatus = 'ماوصل'
                              AND (arrivalday + arrivaltime) <= @now";

                        using (NpgsqlCommand updateCmd = new NpgsqlCommand(updateQuery, conn))
                        {
                            selectCmd.Parameters.Add(new NpgsqlParameter("@now", NpgsqlDbType.TimestampTz) { Value = nowUtc });
                            updateCmd.ExecuteNonQuery();
                        }

                        foreach (DataRow row in dt.Rows)
                        {
                            string clientName = row["ClientName"].ToString();
                            string message = $"✅ عمالة العميل {clientName} تم وصوله الآن.";
                            ShowNotification(message);
                            ShowPersistentNotification(message);
                        }

                        // إعادة تحميل لعرض الحالات المحدثة
                        LoadArrivals();
                    }
                }
            }
        }
        private void btnArrivalReport_Click(object sender, EventArgs e)
        {
            if (dgvarrival.DataSource == null || dgvarrival.Rows.Count == 0)
            {
                MessageBox.Show("⚠️ لا توجد بيانات لعرضها في التقرير.", "تنبيه", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            DataTable data = null;

            // نأخذ البيانات المفلترة بعد CheckListBox
            if (dgvarrival.DataSource is DataTable dt)
            {
                DataView dv = dt.DefaultView;
                data = dv.ToTable(); // هذا سيحتوي على الصفوف الظاهرة فقط بعد الفلترة
            }
            else if (dgvarrival.DataSource is BindingSource bs && bs.DataSource is DataTable bdt)
            {
                DataView dv = ((DataTable)bs.DataSource).DefaultView;
                data = dv.ToTable();
            }
            else if (dgvarrival.DataSource is DataView dv2)
            {
                data = dv2.ToTable();
            }

            // إزالة الأعمدة الداخلية غير المرغوبة
            if (data.Columns.Contains("RemainingMinutes"))
                data.Columns.Remove("RemainingMinutes");

            if (data.Columns.Contains("RemainingTime"))
                data.Columns.Remove("RemainingTime");

            // حفظ البيانات المفلترة مؤقتًا
            SharedData.FilteredArrivalsData = data;

            // فتح الفورم الخاص بالتقرير
            ReportForm3 reportForm = new ReportForm3();
            reportForm.ShowDialog();
        }

        private void ApplyDateFilter()
        {
            if (dgvarrival.DataSource == null) return;

            DataTable dt = (DataTable)dgvarrival.DataSource;
            DataView dv = dt.DefaultView;

            DateTime fromDate = dtpFrom.Value.Date;
            DateTime toDate = dtpTo.Value.Date;

            dv.RowFilter = $"ArrivalDay >= #{fromDate:yyyy-MM-dd}# AND ArrivalDay <= #{toDate:yyyy-MM-dd}#";

            ColorRows(true); // إعادة تلوين الصفوف بعد الفلترة
        }

        private void dtpFrom_ValueChanged(object sender, EventArgs e)
        {
            ApplyDateFilter();
        }

        private void dtpTo_ValueChanged(object sender, EventArgs e)
        {
            ApplyDateFilter();
        }

        private void button1_Click(object sender, EventArgs e)
        {
            ExcelExporter.Export(dgvarrival);
        }
    }
}

