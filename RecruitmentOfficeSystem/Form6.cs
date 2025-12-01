
using System;
using System.Data;
using System.Data.SqlClient;
using System.Diagnostics.Contracts;
using System.Windows.Forms;
using static System.Windows.Forms.VisualStyles.VisualStyleElement;
using Npgsql;   // ← المهم


namespace RecruitmentOfficeSystem
{
    public partial class contractsform : Form
    {
        string connectionString =
          "Host=db.cpkbrmjiomjgdnnotbnb.supabase.co;" +
              "Port=5432;" +
              "Database=postgres;" +
              "Username=postgres;" +
              "Password=@@@R19ec27@@@;" +
              "SSL Mode=Require;" +
              "Trust Server Certificate=true;";
        DataTable contractsTable = new DataTable();
        private Timer searchTimer;
        private System.Windows.Forms.Timer timer2;
        private bool isEditing = false; // هذا لمنع التحديث أثناء التعديل
        private int refreshIntervalMs = 10000; // الوقت بالمللي ثانية (10 ثواني)


        public contractsform()
        {
            InitializeComponent();
            InitializeSearchTimer();
            LoadClients();
            LoadWorkers();
            LoadContractStatus();
            LoadContracts();
            LoadFilterOptions();

            DgvContracts.CellClick += DgvContracts_CellClick;
            txtSearch.TextChanged += txtSearch_TextChanged;

            timer2 = new System.Windows.Forms.Timer();
            timer2.Interval = refreshIntervalMs;  // كل 10 ثواني
            timer2.Tick += Timer2_Tick;           // عند كل Tick ينفذ الدالة Timer2_Tick
            timer2.Start();                        // تشغيل التايمر


        }

        private void Timer2_Tick(object sender, EventArgs e)
        {
        }

        private void contractsform_FormClosing(object sender, FormClosingEventArgs e)
        {
        }


        private void InitializeSearchTimer()
        {
            searchTimer = new Timer();
            searchTimer.Interval = 1000; // ثانية واحدة
            searchTimer.Tick += SearchTimer_Tick;
        }


        // --------------------- فلتر البحث ---------------------
        private void LoadFilterOptions()
        {
            cmbFilter.Items.Clear();
            cmbFilter.Items.AddRange(new string[] {
        "الكل",
        "اسم العميل",
        "اسم العمالة",
        "الجنسية",
        "رقم التأشيرة",
        "الوظيفة",
        "الحالة",
    });
            cmbFilter.SelectedIndex = 0; // الافتراضي: الكل
        }


        private void contractsform_Load(object sender, EventArgs e)
        {
            // لا شيء هنا
        }

        private void LoadClients()
        {
            using (var conn = new NpgsqlConnection(connectionString))
            {
                conn.Open();
                var adapter = new NpgsqlDataAdapter("SELECT clientid, fullname FROM clients ORDER BY fullname", conn);
                DataTable dt = new DataTable();
                adapter.Fill(dt);

                cmbClient.DisplayMember = "fullname";
                cmbClient.ValueMember = "clientid";
                cmbClient.DataSource = dt;
                cmbClient.SelectedIndex = -1;
            }
        }

        private void LoadWorkers()
        {
            using (var conn = new NpgsqlConnection(connectionString))
            {
                conn.Open();
                var adapter = new NpgsqlDataAdapter("SELECT workerid, fullname FROM workers ORDER BY fullname", conn);
                DataTable dt = new DataTable();
                adapter.Fill(dt);

                cmbWorker.DisplayMember = "fullname";
                cmbWorker.ValueMember = "workerid";
                cmbWorker.DataSource = dt;
                cmbWorker.SelectedIndex = -1;
            }
        }
        // --------------------- تحميل الحالة ---------------------
        private void LoadContractStatus()
        {
            cmbContractStatus.Items.Clear();

            cmbContractStatus.Items.AddRange(new string[] {
                "— بدون حالة —",
                "تم تحديد موعد الفحص",
                "بإنتظار نتيجة الفحص",
                "موعد تأشير",
                "في السفارة",
                "بإنتظار حالة issue في النظام",
                "بإنتظار حجز تذكرة",
                "تم حجز تذكرة",
                "تم الربط",
                "خلال فترة التجربة",
                "انتهت فترة التجربة",
                "هربت"
            });

            cmbContractStatus.SelectedIndex = 0; // الافتراضي: بدون حالة
        }

        private void LoadContracts()
        {
            using (var conn = new NpgsqlConnection(connectionString))
            {
                conn.Open();
                string sql = @"
SELECT 
    c.contractid AS ContractNumber,
    cl.fullname AS ClientName,
    cl.nationalid AS ClientNationalID,
    cl.phonenumber AS ClientPhone,
    w.fullname AS WorkerName,
    w.passportnumber AS WorkerPassport,
    n.name AS WorkerNationality,
    r.fullname AS RepresentativeName,
    w.visanumber AS VisaNumber,
    j.title AS WorkerJobTitle,
    c.recruitmentfee,
    c.visafee,
    c.servicefee,
    c.totalamount,
    c.paidamount,
    c.requeststatus AS ContractStatus,
    c.contractdate,
    c.notes AS ContractNotes,
    c.operationtime
FROM contracts c
INNER JOIN clients cl ON c.clientid = cl.clientid
INNER JOIN workers w ON c.workerid = w.workerid
LEFT JOIN nationalities n ON w.nationalityid = n.nationalityid
LEFT JOIN jobs j ON w.jobid = j.jobid
LEFT JOIN representatives r ON w.representativeid = r.representativeid
ORDER BY c.contractid;
";

                var adapter = new NpgsqlDataAdapter(sql, conn);
                contractsTable.Clear();
                adapter.Fill(contractsTable);

                // إضافة عمود المتبقي إذا لم يكن موجود
                if (!contractsTable.Columns.Contains("RemainingAmount"))
                {
                    int paidIndex = contractsTable.Columns["paidamount"].Ordinal;
                    contractsTable.Columns.Add("RemainingAmount", typeof(int));
                    contractsTable.Columns["RemainingAmount"].SetOrdinal(paidIndex + 1);
                }

                foreach (DataRow row in contractsTable.Rows)
                {
                    int total = Convert.ToInt32(Math.Round(row.Field<decimal>("totalamount")));
                    int paid = Convert.ToInt32(Math.Round(row.Field<decimal>("paidamount")));

                    row["recruitmentfee"] = Convert.ToInt32(Math.Round(row.Field<decimal>("recruitmentfee")));
                    row["visafee"] = Convert.ToInt32(Math.Round(row.Field<decimal>("visafee")));
                    row["servicefee"] = Convert.ToInt32(Math.Round(row.Field<decimal>("servicefee")));
                    row["totalamount"] = total;
                    row["paidamount"] = paid;

                    // الباقي حسب المطلوب
                    row["RemainingAmount"] = paid - total;
                }

                DgvContracts.DataSource = contractsTable;
                FormatColumns();
            }

        }

        private void FormatColumns()
        {
            DgvContracts.Columns["ContractNumber"].HeaderText = "رقم العقد";
            DgvContracts.Columns["ClientName"].HeaderText = "اسم العميل";
            DgvContracts.Columns["ClientNationalID"].HeaderText = "رقم الهوية";
            DgvContracts.Columns["ClientPhone"].HeaderText = "رقم الجوال";
            DgvContracts.Columns["WorkerName"].HeaderText = "اسم العاملـ/ـة";
            DgvContracts.Columns["WorkerPassport"].HeaderText = "رقم الجواز";
            DgvContracts.Columns["WorkerNationality"].HeaderText = "الجنسية";
            DgvContracts.Columns["VisaNumber"].HeaderText = "رقم التأشيرة";
            DgvContracts.Columns["WorkerJobTitle"].HeaderText = "الوظيفة";
            DgvContracts.Columns["RepresentativeName"].HeaderText = "إسم المندوب";
            DgvContracts.Columns["recruitmentfee"].HeaderText = "مبلغ الإستقدام";
            DgvContracts.Columns["visafee"].HeaderText = "مبلغ إصدار التأشيرة";
            DgvContracts.Columns["servicefee"].HeaderText = "مبلغ خدمات";
            DgvContracts.Columns["totalamount"].HeaderText = "المبلغ الكلي";
            DgvContracts.Columns["paidamount"].HeaderText = "المدفوع";

            if (DgvContracts.Columns.Contains("RemainingAmount"))
                DgvContracts.Columns["RemainingAmount"].HeaderText = "المتبقي";

            DgvContracts.Columns["ContractStatus"].HeaderText = "الحالة";
            DgvContracts.Columns["ContractDate"].HeaderText = "تاريخ العقد";
            DgvContracts.Columns["ContractNotes"].HeaderText = "الملاحظات";
            DgvContracts.Columns["OperationTime"].HeaderText = "وقت العملية";

            DgvContracts.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        }

        // --------------------- مسح الحقول ---------------------
        private void ClearFields()
        {
            cmbClient.SelectedIndex = -1;
            cmbWorker.SelectedIndex = -1;
            txtTotalAmount.Clear();
            txtreqfee.Clear();
            txtserfee.Clear();
            txtvisafee.Clear();
            txtPaidAmount.Clear();
            dtpContractDate.Value = DateTime.Now;
            txtNotes.Clear();

            // مسح النص مباشرة لتجنب مشاكل DataSource
            cmbContractStatus.SelectedIndex = -1;
            cmbContractStatus.Text = "— بدون حالة —";

            // مسح البحث أيضاً
            txtSearch.Clear();
            scrollGridView();

        }

        private void DgvContracts_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0 || e.RowIndex >= DgvContracts.Rows.Count)
            {
                ClearFields();
                return;
            }

            DataGridViewRow row = DgvContracts.Rows[e.RowIndex];

            if (row.IsNewRow || row.Cells["ContractNumber"].Value == null)
            {
                ClearFields();
                return;
            }

            cmbClient.SelectedIndex = cmbClient.FindStringExact(row.Cells["ClientName"].Value?.ToString() ?? "");
            cmbWorker.SelectedIndex = cmbWorker.FindStringExact(row.Cells["WorkerName"].Value?.ToString() ?? "");
            txtreqfee.Text = row.Cells["RecruitmentFee"].Value != DBNull.Value
    ? Convert.ToDecimal(row.Cells["RecruitmentFee"].Value).ToString("0")
    : "0";

            txtvisafee.Text = row.Cells["VisaFee"].Value != DBNull.Value
                ? Convert.ToDecimal(row.Cells["VisaFee"].Value).ToString("0")
                : "0";

            txtserfee.Text = row.Cells["ServiceFee"].Value != DBNull.Value
                ? Convert.ToDecimal(row.Cells["ServiceFee"].Value).ToString("0")
                : "0";

            txtTotalAmount.Text = row.Cells["TotalAmount"].Value != DBNull.Value
                ? Convert.ToDecimal(row.Cells["TotalAmount"].Value).ToString("0")
                : "0";

            txtPaidAmount.Text = row.Cells["PaidAmount"].Value != DBNull.Value
                ? Convert.ToDecimal(row.Cells["PaidAmount"].Value).ToString("0")
                : "0";
            cmbContractStatus.Text = row.Cells["ContractStatus"].Value?.ToString() ?? "— بدون حالة —";
            dtpContractDate.Value = row.Cells["ContractDate"].Value == DBNull.Value ? DateTime.Now : Convert.ToDateTime(row.Cells["ContractDate"].Value);
            txtNotes.Text = row.Cells["ContractNotes"].Value?.ToString() ?? "";

        }

        // --------------------- إضافة عقد ---------------------
        private void btnAddContract_Click(object sender, EventArgs e)
        {
            isEditing = true;
            timer2.Stop();

            try
            {
                
                // التحقق من اختيار العميل والعامل
                if (cmbClient.SelectedValue == null || cmbWorker.SelectedValue == null)
                {
                    MessageBox.Show("⚠️ يرجى اختيار العميل والعامل", "تنبيه", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                // قراءة المبالغ الفردية
                if (!decimal.TryParse(txtvisafee.Text.Trim(), out decimal visaFee))
                {
                    MessageBox.Show("⚠️ مبلغ إصدار التأشيرة غير صحيح", "تنبيه", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                if (!decimal.TryParse(txtreqfee.Text.Trim(), out decimal recruitmentFee))
                {
                    MessageBox.Show("⚠️ مبلغ الاستقدام غير صحيح", "تنبيه", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                if (!decimal.TryParse(txtserfee.Text.Trim(), out decimal serviceFee))
                {
                    MessageBox.Show("⚠️ مبلغ الخدمات غير صحيح", "تنبيه", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                decimal totalAmount = visaFee + recruitmentFee + serviceFee;
                if (totalAmount <= 0)
                {
                    MessageBox.Show("⚠️ المبلغ الكلي يجب أن يكون أكبر من صفر", "تنبيه", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                decimal paidAmount = 0m;
                if (!string.IsNullOrWhiteSpace(txtPaidAmount.Text))
                {
                    if (!decimal.TryParse(txtPaidAmount.Text.Trim(), out paidAmount))
                    {
                        MessageBox.Show("⚠️ المبلغ المدفوع غير صحيح", "تنبيه", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }
                }

                int clientId = Convert.ToInt32(cmbClient.SelectedValue);
                int workerId = Convert.ToInt32(cmbWorker.SelectedValue);
                string status = cmbContractStatus.SelectedItem?.ToString() ?? "";
                string notes = txtNotes.Text.Trim();
                DateTime contractDate = dtpContractDate.Value;



                using (var conn = new Npgsql.NpgsqlConnection(connectionString))
                {
                    conn.Open();

                    // تحقق من التكرار
                    using (var checkCmd = new Npgsql.NpgsqlCommand(@"
                SELECT COUNT(*) 
                FROM contracts c
                INNER JOIN clients cl ON c.clientid = cl.clientid
                INNER JOIN workers w ON c.workerid = w.workerid
                WHERE cl.nationalid = (SELECT nationalid FROM clients WHERE clientid=@clientId)
                  AND w.passportnumber = (SELECT passportnumber FROM workers WHERE workerid=@workerId)
                  AND c.contractdate = @date", conn))
                    {
                        checkCmd.Parameters.AddWithValue("clientId", clientId);
                        checkCmd.Parameters.AddWithValue("workerId", workerId);
                        checkCmd.Parameters.AddWithValue("date", contractDate);

                        int count = Convert.ToInt32(checkCmd.ExecuteScalar());
                        if (count > 0)
                        {
                            MessageBox.Show(
                 "❌ رقم العقد موجود مسبقاً، لا يمكن تكراره.",
                 "تنبيه",
                 MessageBoxButtons.OK,
                 MessageBoxIcon.Warning);

                            return; // إلغاء العملية
                        }
                    }
                    using (var checkCmd = new Npgsql.NpgsqlCommand(@"
        SELECT COUNT(*) 
        FROM contracts
        WHERE clientid = @clientId 
          AND workerid = @workerId", conn))
                    {
                        checkCmd.Parameters.AddWithValue("clientId", clientId);
                        checkCmd.Parameters.AddWithValue("workerId", workerId);

                        int count = Convert.ToInt32(checkCmd.ExecuteScalar());
                        if (count > 0)
                        {
                            var result = MessageBox.Show(
                                "⚠️ يوجد عقد سابق بين نفس العميل ونفس العاملة.\nهل ترغب في إنشاء عقد جديد؟",
                                "تحذير",
                                MessageBoxButtons.YesNo,
                                MessageBoxIcon.Warning);

                            if (result == DialogResult.No)
                            {
                                return; // إلغاء العملية
                            }
                        }
                    }

                    // إضافة العقد
                    int newContractId;
                    using (var cmd = new Npgsql.NpgsqlCommand(@"
                INSERT INTO contracts 
                    (clientid, workerid, visafee, recruitmentfee, servicefee, totalamount, paidamount, requeststatus, contractdate, notes, operationtime)
                VALUES 
                    (@clientId, @workerId, @visaFee, @recruitmentFee, @serviceFee, @totalAmount, 0, @status, @date, @notes, @operationTime)
                RETURNING contractid", conn))
                    {
                        cmd.Parameters.AddWithValue("clientId", clientId);
                        cmd.Parameters.AddWithValue("workerId", workerId);
                        cmd.Parameters.AddWithValue("visaFee", visaFee);
                        cmd.Parameters.AddWithValue("recruitmentFee", recruitmentFee);
                        cmd.Parameters.AddWithValue("serviceFee", serviceFee);
                        cmd.Parameters.AddWithValue("totalAmount", totalAmount);
                        cmd.Parameters.AddWithValue("status", status);
                        cmd.Parameters.AddWithValue("date", contractDate);
                        cmd.Parameters.AddWithValue("notes", string.IsNullOrWhiteSpace(notes) ? (object)DBNull.Value : notes);
                        cmd.Parameters.AddWithValue("operationTime", DateTime.Now);

                        newContractId = Convert.ToInt32(cmd.ExecuteScalar());
                    }

                    // إذا كان هناك دفعة عند الإضافة
                    if (paidAmount > 0)
                    {
                        using (var addPayment = new Npgsql.NpgsqlCommand("SELECT public.addpaymentandupdatewalletandbalance(@contractid, @amount, @paymentdate, @paymentmethod, @description, @transactiontype, @notes, @paymentcategory, @amounttype, @fromwallet, @recipient, @handler)", conn))
                        {
                            addPayment.Parameters.AddWithValue("contractid", newContractId);
                            addPayment.Parameters.AddWithValue("amount", paidAmount);
                            addPayment.Parameters.AddWithValue("paymentdate", DateTime.Now);
                            addPayment.Parameters.AddWithValue("paymentmethod", "نقدي");
                            addPayment.Parameters.AddWithValue("description", $"دفعة عند إنشاء عقد رقم {newContractId}");
                            addPayment.Parameters.AddWithValue("transactiontype", "قبض"); // بعد p_description مباشرة
                            addPayment.Parameters.AddWithValue("notes", string.IsNullOrWhiteSpace(notes) ? (object)DBNull.Value : notes);
                            addPayment.Parameters.AddWithValue("paymentcategory", "عقد");
                            addPayment.Parameters.AddWithValue("amounttype", DBNull.Value);
                            addPayment.Parameters.AddWithValue("fromwallet", false);
                            addPayment.Parameters.AddWithValue("recipient", DBNull.Value);
                            addPayment.Parameters.AddWithValue("handler", DBNull.Value);

                            addPayment.ExecuteNonQuery();
                        }
                    }
                }

                MessageBox.Show("✅ تم إضافة العقد بنجاح", "تم");
                LoadContracts();
                ClearFields();
            }
            catch (Exception ex)
            {
                MessageBox.Show("❌ حدث خطأ أثناء إضافة العقد:\n" + ex.Message, "خطأ", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                isEditing = false;
                timer2.Start();
            }
        }

        // --------------------- تعديل عقد ---------------------
        private void btnEdit_Click(object sender, EventArgs e)
        {
            isEditing = true;
            timer2.Stop();

            try
            {
                if (DgvContracts.SelectedRows.Count == 0)
                {
                    MessageBox.Show("⚠️ الرجاء اختيار عقد أولاً قبل التعديل.", "تنبيه", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                DataGridViewRow row = DgvContracts.SelectedRows[0];
                if (row.Cells["ContractNumber"].Value == null || row.Cells["ContractNumber"].Value == DBNull.Value)
                {
                    MessageBox.Show("⚠️ الرجاء اختيار عقد أولاً قبل التعديل.", "تنبيه", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                if (!int.TryParse(row.Cells["ContractNumber"].Value?.ToString(), out int contractId))
                {
                    MessageBox.Show("⚠️ رقم العقد غير صالح.", "تنبيه", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                // قراءة القيم من الواجهة
                if (!decimal.TryParse(txtvisafee.Text.Trim(), out decimal newVisaFee)) newVisaFee = 0;
                if (!decimal.TryParse(txtreqfee.Text.Trim(), out decimal newRecruitmentFee)) newRecruitmentFee = 0;
                if (!decimal.TryParse(txtserfee.Text.Trim(), out decimal newServiceFee)) newServiceFee = 0;
                if (!decimal.TryParse(txtPaidAmount.Text.Trim(), out decimal newPaidAmount)) newPaidAmount = 0;

                string status = cmbContractStatus.SelectedItem?.ToString() ?? "";
                string notes = txtNotes.Text.Trim();
                DateTime contractDate = dtpContractDate.Value;

                // قراءة العميل والعاملة بعد التعديل
                int newClientId = Convert.ToInt32(cmbClient.SelectedValue);
                int newWorkerId = Convert.ToInt32(cmbWorker.SelectedValue);

                using (var conn = new NpgsqlConnection(connectionString))
                {
                    conn.Open();

                    // =============================
                    // 🔹 تحقق من التكرار (عميل + عاملة)
                    // =============================
                    using (var checkDup = new NpgsqlCommand(@"
                SELECT COUNT(*) 
                FROM contracts
                WHERE clientid = @clientId
                  AND workerid = @workerId
                  AND contractid <> @currentId;", conn))
                    {
                        checkDup.Parameters.AddWithValue("clientId", newClientId);
                        checkDup.Parameters.AddWithValue("workerId", newWorkerId);
                        checkDup.Parameters.AddWithValue("currentId", contractId);

                        int exists = Convert.ToInt32(checkDup.ExecuteScalar());
                        if (exists > 0)
                        {
                            var r = MessageBox.Show(
                                "⚠️ يوجد عقد آخر لنفس العميل ونفس العاملة.\nهل ترغب في متابعة التعديل؟",
                                "تنبيه عقد مكرر",
                                MessageBoxButtons.YesNo,
                                MessageBoxIcon.Warning);

                            if (r == DialogResult.No)
                            {
                                isEditing = false;
                                timer2.Start();
                                return;
                            }
                        }
                    }

                    // =============================
                    // بدء الترانزكشن
                    // =============================
                    using (var tran = conn.BeginTransaction())
                    {
                        try
                        {
                            // قراءة القيم القديمة
                            string getOldSql = @"SELECT visafee, recruitmentfee, servicefee, paidamount 
                                         FROM contracts WHERE contractid=@id;";
                            decimal oldVisaFee = 0, oldRecruitmentFee = 0, oldServiceFee = 0, oldPaidAmount = 0;

                            using (var getOld = new NpgsqlCommand(getOldSql, conn, tran))
                            {
                                getOld.Parameters.AddWithValue("id", contractId);
                                using (var dr = getOld.ExecuteReader())
                                {
                                    if (dr.Read())
                                    {
                                        oldVisaFee = dr.GetDecimal(dr.GetOrdinal("visafee"));
                                        oldRecruitmentFee = dr.GetDecimal(dr.GetOrdinal("recruitmentfee"));
                                        oldServiceFee = dr.GetDecimal(dr.GetOrdinal("servicefee"));
                                        oldPaidAmount = dr.GetDecimal(dr.GetOrdinal("paidamount"));
                                    }
                                }
                            }

                            decimal diffVisa = newVisaFee - oldVisaFee;
                            decimal diffRecruit = newRecruitmentFee - oldRecruitmentFee;
                            decimal diffService = newServiceFee - oldServiceFee;
                            decimal diffPaid = newPaidAmount - oldPaidAmount;

                            // ======================
                            // تحديث العقد الأساسي
                            // ======================
                            string updateContractSql = @"
                        UPDATE contracts
                        SET clientid=@clientId,
                            workerid=@workerId,
                            requeststatus=@status, 
                            contractdate=@date, 
                            notes=@notes, 
                            operationtime=@operationtime
                        WHERE contractid=@id;";

                            using (var updateContract = new NpgsqlCommand(updateContractSql, conn, tran))
                            {
                                updateContract.Parameters.AddWithValue("clientId", newClientId);
                                updateContract.Parameters.AddWithValue("workerId", newWorkerId);
                                updateContract.Parameters.AddWithValue("status", status);
                                updateContract.Parameters.AddWithValue("date", contractDate);
                                updateContract.Parameters.AddWithValue("notes", notes);
                                updateContract.Parameters.AddWithValue("operationtime", DateTime.Now);
                                updateContract.Parameters.AddWithValue("id", contractId);
                                updateContract.ExecuteNonQuery();
                            }

                            // ======================
                            // تعديل السندات حسب الفروق
                            // ======================
                            void AddPayment(decimal amount, string type, string description)
                            {
                                if (amount == 0) return;

                                using (var insertPayment = new NpgsqlCommand(
                                    "SELECT addpaymentandupdatewalletandbalance(@contractid, @amount, @paymentdate, 'نقدي', @description, @notes, 'عقد', NULL, @transactiontype, false, NULL, NULL);",
                                    conn, tran))
                                {
                                    insertPayment.Parameters.AddWithValue("contractid", contractId);
                                    insertPayment.Parameters.AddWithValue("amount", Math.Abs(amount));
                                    insertPayment.Parameters.AddWithValue("paymentdate", DateTime.Now);
                                    insertPayment.Parameters.AddWithValue("description", description);
                                    insertPayment.Parameters.AddWithValue("notes", notes ?? (object)DBNull.Value);
                                    insertPayment.Parameters.AddWithValue("transactiontype", type);
                                    insertPayment.ExecuteNonQuery();
                                }
                            }

                            if (diffVisa != 0) AddPayment(diffVisa, diffVisa > 0 ? "قبض" : "صرف", "تعديل فئة التأشيرة");
                            if (diffRecruit != 0) AddPayment(diffRecruit, diffRecruit > 0 ? "قبض" : "صرف", "تعديل فئة الاستقدام");
                            if (diffService != 0) AddPayment(diffService, diffService > 0 ? "قبض" : "صرف", "تعديل فئة الخدمات");

                            if (diffPaid != 0)
                            {
                                decimal extraPaid = diffPaid - (diffVisa + diffRecruit + diffService);
                                if (extraPaid != 0)
                                    AddPayment(extraPaid, extraPaid > 0 ? "قبض" : "صرف", "تعديل المدفوع من خارج الفئات");
                            }

                            // تحديث حالة فترة التجربة
                            string updateTrialSql = @"
                        UPDATE contracts
                        SET requeststatus = 'انتهت فترة التجربة',
                            operationtime = NOW()
                        WHERE contractid = @id
                          AND contractdate <= NOW() - INTERVAL '90 days'
                          AND requeststatus = 'خلال فترة التجربة';";

                            using (var updateTrial = new NpgsqlCommand(updateTrialSql, conn, tran))
                            {
                                updateTrial.Parameters.AddWithValue("id", contractId);
                                updateTrial.ExecuteNonQuery();
                            }

                            tran.Commit();
                            MessageBox.Show("✅ تم تعديل العقد ومعالجة السندات بنجاح", "تم");
                            LoadContracts();
                            ClearFields();
                        }
                        catch (Exception ex)
                        {
                            tran.Rollback();
                            MessageBox.Show("❌ حدث خطأ أثناء تعديل العقد:\n" + ex.Message, "خطأ", MessageBoxButtons.OK, MessageBoxIcon.Error);
                        }
                    }
                }
            }
            finally
            {
                isEditing = false;
                timer2.Start();
            }
        }

        // --------------------- حذف عقد ---------------------
        private void btnDelete_Click(object sender, EventArgs e)
        {
            isEditing = true;
            timer2.Stop();

            if (DgvContracts.SelectedRows.Count == 0)
            {
                MessageBox.Show("⚠️ الرجاء اختيار عقد أولاً قبل الحذف.", "تنبيه", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            DataGridViewRow row = DgvContracts.SelectedRows[0];
            if (row.Cells["ContractNumber"].Value == null || row.Cells["ContractNumber"].Value == DBNull.Value)
            {
                MessageBox.Show("⚠️ الرجاء اختيار عقد أولاً قبل الحذف.", "تنبيه", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            int contractId = Convert.ToInt32(row.Cells["ContractNumber"].Value);

            using (var conn = new NpgsqlConnection(connectionString))
            {
                conn.Open();
                using (var tran = conn.BeginTransaction())
                {
                    try
                    {
                        decimal sumPayments = 0;
                        int paymentsCount = 0, arrivalCount = 0;
                        decimal totalAmount = 0, paidAmount = 0, remaining = 0;

                        using (var cmd = new NpgsqlCommand("SELECT COALESCE(SUM(amount),0) FROM payments WHERE contractid=@id", conn, tran))
                        { cmd.Parameters.AddWithValue("id", contractId); sumPayments = Convert.ToDecimal(cmd.ExecuteScalar()); }

                        using (var cmd = new NpgsqlCommand("SELECT COUNT(*) FROM payments WHERE contractid=@id", conn, tran))
                        { cmd.Parameters.AddWithValue("id", contractId); paymentsCount = Convert.ToInt32(cmd.ExecuteScalar()); }

                        using (var cmd = new NpgsqlCommand("SELECT COUNT(*) FROM arrivals WHERE contractid=@id", conn, tran))
                        { cmd.Parameters.AddWithValue("id", contractId); arrivalCount = Convert.ToInt32(cmd.ExecuteScalar()); }

                        using (var cmd = new NpgsqlCommand("SELECT totalamount, paidamount FROM contracts WHERE contractid=@id", conn, tran))
                        {
                            cmd.Parameters.AddWithValue("id", contractId);
                            using (var dr = cmd.ExecuteReader())
                            {
                                if (dr.Read())
                                {
                                    totalAmount = Convert.ToDecimal(dr["totalamount"]);
                                    paidAmount = Convert.ToDecimal(dr["paidamount"]);
                                    remaining = totalAmount - paidAmount;
                                }
                            }
                        }

                        string warningMessage = "";
                        if (remaining > 0) warningMessage += $"⚠️ هذا العقد عليه مبلغ متبقي (ر.س {remaining:N2}).\n";
                        if (arrivalCount > 0) warningMessage += $"⚠️ هذا العقد مرتبط بـ {arrivalCount} وصول.\n";
                        if (paymentsCount > 0) warningMessage += $"⚠️ هذا العقد يحتوي على {paymentsCount} دفعات بمجموع (ر.س {sumPayments:N2}).\n";

                        if (!string.IsNullOrEmpty(warningMessage))
                        {
                            warningMessage += "\nهل تريد الاستمرار بالحذف؟";
                            if (MessageBox.Show(warningMessage, "تحذير", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
                            {
                                tran.Rollback();
                                MessageBox.Show("❌ تم إلغاء عملية الحذف.", "تم الإلغاء", MessageBoxButtons.OK, MessageBoxIcon.Information);
                                return;
                            }
                        }
                        else
                        {
                            if (MessageBox.Show(
                                "⚠️ هل أنت متأكد أنك تريد حذف هذا العقد؟\nسيتم حذف جميع البيانات المرتبطة به.\n\nهذا الإجراء لا يمكن التراجع عنه!",
                                "تأكيد الحذف", MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) != DialogResult.Yes)
                            {
                                tran.Rollback();
                                MessageBox.Show("❌ تم إلغاء عملية الحذف.", "تم الإلغاء", MessageBoxButtons.OK, MessageBoxIcon.Information);
                                return;
                            }
                        }

                        if (sumPayments > 0)
                        {
                            using (var cmd = new NpgsqlCommand("UPDATE balance SET currentbalance = currentbalance - @a WHERE balanceid=1", conn, tran))
                            { cmd.Parameters.AddWithValue("a", sumPayments); cmd.ExecuteNonQuery(); }
                        }

                        using (var cmd = new NpgsqlCommand("DELETE FROM wallet WHERE paymentid IN (SELECT paymentid FROM payments WHERE contractid=@id)", conn, tran))
                        { cmd.Parameters.AddWithValue("id", contractId); cmd.ExecuteNonQuery(); }

                        using (var cmd = new NpgsqlCommand("DELETE FROM payments WHERE contractid=@id", conn, tran))
                        { cmd.Parameters.AddWithValue("id", contractId); cmd.ExecuteNonQuery(); }

                        using (var cmd = new NpgsqlCommand("DELETE FROM arrivals WHERE contractid=@id", conn, tran))
                        { cmd.Parameters.AddWithValue("id", contractId); cmd.ExecuteNonQuery(); }

                        using (var cmd = new NpgsqlCommand("DELETE FROM contracts WHERE contractid=@id", conn, tran))
                        { cmd.Parameters.AddWithValue("id", contractId); cmd.ExecuteNonQuery(); }

                        tran.Commit();
                        MessageBox.Show("✅ تم حذف العقد وجميع البيانات المرتبطة به بنجاح.", "تم");
                        LoadContracts();
                        ClearFields();
                    }
                    catch (Exception ex)
                    {
                        tran.Rollback();
                        MessageBox.Show("حدث خطأ أثناء عملية الحذف:\n" + ex.Message, "خطأ", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
            }

            isEditing = false;
            timer2.Start();
        }

        // --------------------- البحث بالتايمر ---------------------
        private void txtSearch_TextChanged(object sender, EventArgs e)
        {
            searchTimer.Stop();
            searchTimer.Start();
        }

        private void SearchTimer_Tick(object sender, EventArgs e)
        {
            searchTimer.Stop();
            PerformSearch();
        }

        private void PerformSearch()
        {
            string filterType = cmbFilter.SelectedItem?.ToString() ?? "الكل";
            string searchText = txtSearch.Text.Trim();

            using (var conn = new NpgsqlConnection(connectionString))
            {
                conn.Open();

                string query = @"
SELECT 
    c.contractid AS ContractNumber,
    cl.fullname AS ClientName,
    cl.nationalid AS ClientNationalID,
    cl.phonenumber AS ClientPhone,
    w.fullname AS WorkerName,
    w.passportnumber AS WorkerPassport,
    n.name AS WorkerNationality,
    r.fullname AS RepresentativeName,
    w.visanumber AS VisaNumber,
    j.title AS WorkerJobTitle,
    c.recruitmentfee,
    c.visafee,
    c.servicefee,
    c.totalamount,
    c.paidamount,
    c.requeststatus AS ContractStatus,
    c.contractdate,
    c.notes AS ContractNotes,
    c.operationtime
FROM contracts c
INNER JOIN clients cl ON c.clientid = cl.clientid
INNER JOIN workers w ON c.workerid = w.workerid
LEFT JOIN nationalities n ON w.nationalityid = n.nationalityid
LEFT JOIN jobs j ON w.jobid = j.jobid
LEFT JOIN representatives r ON w.representativeid = r.representativeid
WHERE 1=1
";

                var cmd = new NpgsqlCommand();
                cmd.Connection = conn;

                switch (filterType)
                {
                    case "اسم العميل":
                        query += " AND cl.fullname ILIKE '%' || @search || '%'";
                        break;
                    case "اسم العمالة":
                        query += " AND w.fullname ILIKE '%' || @search || '%'";
                        break;
                    case "الجنسية":
                        query += " AND n.name ILIKE '%' || @search || '%'";
                        break;
                    case "رقم التأشيرة":
                        query += " AND w.visanumber ILIKE '%' || @search || '%'";
                        break;
                    case "الوظيفة":
                        query += " AND j.title ILIKE '%' || @search || '%'";
                        break;
                    case "الحالة":
                        query += " AND c.requeststatus ILIKE '%' || @search || '%'";
                        break;
                    case "الكل":
                        query += @" AND (
                            cl.fullname ILIKE '%' || @search || '%' OR
                            w.fullname ILIKE '%' || @search || '%' OR
                            n.name ILIKE '%' || @search || '%' OR
                            w.visanumber ILIKE '%' || @search || '%' OR
                            j.title ILIKE '%' || @search || '%' OR
                            c.requeststatus ILIKE '%' || @search || '%' OR
                            r.fullname ILIKE '%' || @search || '%'
                        )";
                        break;
                }

                cmd.CommandText = query;
                cmd.Parameters.AddWithValue("@search", searchText);

                var adapter = new NpgsqlDataAdapter(cmd);
                DataTable dtResult = new DataTable();
                adapter.Fill(dtResult);

                if (!dtResult.Columns.Contains("RemainingAmount"))
                {
                    int paidIndex = dtResult.Columns["paidamount"].Ordinal;
                    dtResult.Columns.Add("RemainingAmount", typeof(decimal));
                    dtResult.Columns["RemainingAmount"].SetOrdinal(paidIndex + 1);
                }

                foreach (DataRow row in dtResult.Rows)
                {
                    decimal total = Math.Round(row.Field<decimal>("totalamount"));  // تقريب بدون فواصل عشرية
                    decimal paid = Math.Round(row.Field<decimal>("paidamount"));    // تقريب بدون فواصل عشرية

                    // الباقي = الإجمالي - المدفوع
                    row["RemainingAmount"] = paid - total;

                    // تحديث الأعمدة الأصلية بدون فواصل عشرية
                    row["totalamount"] = total;
                    row["paidamount"] = paid;
                    row["recruitmentfee"] = Math.Round(row.Field<decimal>("recruitmentfee"));
                    row["visafee"] = Math.Round(row.Field<decimal>("visafee"));
                    row["servicefee"] = Math.Round(row.Field<decimal>("servicefee"));
                }

                DgvContracts.DataSource = dtResult;
                FormatColumns();
                scrollGridView();

            }
        }
        private void button1_Click(object sender, EventArgs e)
        {
            ClearFields();
            isDateFilterActive = false; // التايمر يعود للعمل الطبيعي
            LoadContracts(); // إعادة تحميل جميع البيانات
            scrollGridView();
        }

        private void UpdateTrialPeriodContracts()
        {
            try
            {
                using (NpgsqlConnection conn = new NpgsqlConnection(connectionString))
                {
                    conn.Open();

                    using (NpgsqlCommand cmd = new NpgsqlCommand("SELECT sp_updatetrialcontracts();", conn))
                    {
                        // تنفيذ الفنكشن وإرجاع عدد العقود المحدثة
                        int updatedRows = Convert.ToInt32(cmd.ExecuteScalar());
                        MessageBox.Show($"✅ تم تحديث العقود التجريبية بنجاح.\nعدد العقود المحدثة: {updatedRows}", "نجاح", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("❌ حدث خطأ أثناء تحديث العقود التجريبية:\n" + ex.Message, "خطأ", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
        private void contractsform_Load_1(object sender, EventArgs e)
        {
            cmbWorker.TextUpdate += cmbWorker_TextUpdate;
            cmbClient.TextUpdate += cmbClient_TextUpdate;

            scrollGridView();


        }


        private void btnOpenReport_Click(object sender, EventArgs e)
        {
            if (DgvContracts.DataSource == null || DgvContracts.Rows.Count == 0)
            {
                MessageBox.Show("⚠️ لا توجد بيانات لعرضها في التقرير.", "تنبيه", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            DataTable data = null;

            if (DgvContracts.DataSource is DataTable dt)
                data = dt.Copy();
            else if (DgvContracts.DataSource is BindingSource bs && bs.DataSource is DataTable bdt)
                data = bdt.Copy();
            else if (DgvContracts.DataSource is DataView dv)
                data = dv.ToTable();

            // إزالة أي أعمدة لا تحتاجها في التقرير
            if (data.Columns.Contains("RemainingMinutes"))
                data.Columns.Remove("RemainingMinutes");

            SharedData.FilteredContractsData = data;

            ReportsForm2 reportForm = new ReportsForm2();
            reportForm.ShowDialog();
        }

        private bool isDateFilterActive = false;

        private void ApplyDateFilter()
        {
            DateTime fromDate = dtpFrom.Value.Date;
            DateTime toDate = dtpTo.Value.Date;

            if (fromDate > toDate)
            {
                MessageBox.Show("⚠️ التاريخ 'من' لا يمكن أن يكون أكبر من التاريخ 'إلى'.", "تنبيه", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            isDateFilterActive = true;

            DataTable filtered = contractsTable.Clone();

            foreach (DataRow row in contractsTable.Rows)
            {
                if (row["ContractDate"] != DBNull.Value)
                {
                    DateTime contractDate = Convert.ToDateTime(row["ContractDate"]);
                    if (contractDate.Date >= fromDate && contractDate.Date <= toDate)
                        filtered.ImportRow(row);
                }
            }

            DgvContracts.DataSource = filtered;
            FormatColumns();
        
        scrollGridView();
        }



        private void dtpFrom_ValueChanged_1(object sender, EventArgs e)
        {
            ApplyDateFilter();
        }

        private void dtpTo_ValueChanged(object sender, EventArgs e)
        {
            ApplyDateFilter();
        }

        private void btnClear_Click(object sender, EventArgs e)
        {

        }

        private void button2_Click(object sender, EventArgs e)
        {
            this.Close();
        }

        private void cmbWorker_TextUpdate(object sender, EventArgs e)
        {
            string searchText = cmbWorker.Text.Trim();
            if (string.IsNullOrEmpty(searchText))
                return;

            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                conn.Open();

                string query = "SELECT WorkerID, FullName FROM Workers WHERE FullName LIKE @search + '%' ORDER BY FullName";
                SqlDataAdapter adapter = new SqlDataAdapter(query, conn);
                adapter.SelectCommand.Parameters.AddWithValue("@search", searchText);

                DataTable dt = new DataTable();
                adapter.Fill(dt);

                // مؤقتًا نفصل الحدث لتجنب التكرار اللانهائي
                cmbWorker.TextUpdate -= cmbWorker_TextUpdate;
                cmbWorker.DataSource = dt;
                cmbWorker.DisplayMember = "FullName";
                cmbWorker.ValueMember = "WorkerID";

                cmbWorker.DroppedDown = true;
                cmbWorker.Text = searchText;
                cmbWorker.SelectionStart = searchText.Length;

                cmbWorker.TextUpdate += cmbWorker_TextUpdate;
            }
        }

        private void cmbClient_TextUpdate(object sender, EventArgs e)
        {
            string searchText = cmbClient.Text.Trim();
            if (string.IsNullOrEmpty(searchText))
                return;

            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                conn.Open();

                string query = "SELECT ClientID, FullName FROM Clients WHERE FullName LIKE @search + '%' ORDER BY FullName";
                SqlDataAdapter adapter = new SqlDataAdapter(query, conn);
                adapter.SelectCommand.Parameters.AddWithValue("@search", searchText);

                DataTable dt = new DataTable();
                adapter.Fill(dt);

                // نوقف مؤقتًا الحدث عشان ما يعيد نفسه داخل نفسه
                cmbClient.TextUpdate -= cmbClient_TextUpdate;

                cmbClient.DataSource = dt;
                cmbClient.DisplayMember = "FullName";
                cmbClient.ValueMember = "ClientID";

                cmbClient.DroppedDown = true;
                cmbClient.Text = searchText;
                cmbClient.SelectionStart = searchText.Length;

                cmbClient.TextUpdate += cmbClient_TextUpdate;
            }
        }
        public void scrollGridView()
        {
            DgvContracts.ScrollBars = ScrollBars.Both;
            DgvContracts.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.None;

            int colCount = DgvContracts.Columns.Count; // عدد الأعمدة الفعلي
            for (int i = 0; i < colCount; i++)
            {
                DgvContracts.Columns[i].Width = 150;
            }
        }

        private void button2_Click_1(object sender, EventArgs e)
        {
            ExcelExporter.Export(DgvContracts);
        }
    }

}


