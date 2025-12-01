using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.Linq;
using System.Net.NetworkInformation;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using Npgsql;   // ← المهم
using NpgsqlTypes;


namespace RecruitmentOfficeSystem
{
    public partial class Form8 : Form

    {
        string connectionString =
          "Host=db.cpkbrmjiomjgdnnotbnb.supabase.co;" +
              "Port=5432;" +
              "Database=postgres;" +
              "Username=postgres;" +
              "Password=@@@R19ec27@@@;" +
              "SSL Mode=Require;" +
              "Trust Server Certificate=true;";

        public Form8()
        {
            InitializeComponent();
            LoadContracts();
            LoadComboBoxes();
            ClearFields();
            LoadPayments();
            txtSearch.TextChanged += (s, e) => ApplyFilters();
            chbin.CheckedChanged += (s, e) => ApplyFilters();
            chbout.CheckedChanged += (s, e) => ApplyFilters();
            cmbAmountType.Items.Clear();
            cmbAmountType.Items.Add("مبلغ الإستقدام");
            cmbAmountType.Items.Add("مبلغ التأشيرة");
            cmbAmountType.Items.Add("مبلغ الخدمات");
            cmbAmountType.SelectedIndex = -1; // افتراضي







            // تشغيل التايمر

        }

        DataTable paymentsTable;
        private BindingSource bsPayments = new BindingSource();






        // --------------------- تحميل العقود ---------------------
        private void LoadContracts()
        {
            using (var conn = new NpgsqlConnection(connectionString))
            {
                conn.Open();

                // تعديل التجميع إلى PostgreSQL (|| و CAST to varchar)
                var sql = @"
            SELECT 
                c.contractid AS ContractID, 
                'رقم العقد: ' || CAST(c.contractid AS varchar) || ' - ' || cl.fullname || ' / ' || w.fullname AS ContractDisplay
            FROM contracts c
            INNER JOIN clients cl ON c.clientid = cl.clientid
            INNER JOIN workers w ON c.workerid = w.workerid
        ";

                using (var da = new NpgsqlDataAdapter(sql, conn))
                {
                    DataTable dt = new DataTable();
                    da.Fill(dt);

                    cmbContract.DataSource = dt;
                    cmbContract.DisplayMember = "ContractDisplay";
                    cmbContract.ValueMember = "ContractID";
                    cmbContract.SelectedIndex = -1;
                }
            }
        }

        // --------------------- تحميل الدفعات ---------------------
        private void LoadPayments()
        {
            using (var conn = new NpgsqlConnection(connectionString))
            {
                conn.Open();

                var sql = @"
            SELECT 
                p.paymentid AS PaymentID,
                c.contractid AS ContractID,
                'رقم العقد: ' || CAST(c.contractid AS varchar) AS ContractDisplay,
                p.amount AS Amount,
                p.amounttype AS AmountType,
                p.recipient AS Recipient,
                p.handler AS Handler,
                wlt.description AS Description,
                p.paymenttype AS PaymentType,
                p.paymentmethod AS PaymentMethod,
                p.paymentdate AS PaymentDate,
                p.operationtime AS OperationTime,
                wlt.notes AS Notes,
                p.fromwallet AS FromWallet
            FROM payments p
            LEFT JOIN wallet wlt ON p.paymentid = wlt.paymentid
            LEFT JOIN contracts c ON p.contractid = c.contractid
            LEFT JOIN clients cl ON c.clientid = cl.clientid
            LEFT JOIN workers w ON c.workerid = w.workerid
ORDER BY paymentid DESC
        ";

                if (paymentsTable == null)
                    paymentsTable = new DataTable();
                else
                    paymentsTable.Clear();

                using (var da = new NpgsqlDataAdapter(sql, conn))
                {
                    da.Fill(paymentsTable);
                }

                if (bsPayments.DataSource == null)
                    bsPayments.DataSource = paymentsTable;

                dgvPayments.DataSource = bsPayments;

                if (dgvPayments.Columns.Contains("ContractID"))
                    dgvPayments.Columns["ContractID"].Visible = false;
                if (dgvPayments.Columns.Contains("FromWallet"))
                    dgvPayments.Columns["FromWallet"].Visible = true;

                // ترتيب وأسماء الأعمدة كما في النسخة الأصلية
                dgvPayments.Columns["PaymentID"].DisplayIndex = 0;
                dgvPayments.Columns["ContractDisplay"].DisplayIndex = 1;
                dgvPayments.Columns["Amount"].DisplayIndex = 2;
                dgvPayments.Columns["AmountType"].DisplayIndex = 3;
                dgvPayments.Columns["Recipient"].DisplayIndex = 4;
                dgvPayments.Columns["Handler"].DisplayIndex = 5;
                dgvPayments.Columns["Description"].DisplayIndex = 6;
                dgvPayments.Columns["PaymentType"].DisplayIndex = 7;
                dgvPayments.Columns["PaymentMethod"].DisplayIndex = 8;
                dgvPayments.Columns["FromWallet"].DisplayIndex = 9;
                dgvPayments.Columns["PaymentDate"].DisplayIndex = 10;
                dgvPayments.Columns["OperationTime"].DisplayIndex = 11;
                dgvPayments.Columns["Notes"].DisplayIndex = 12;

                dgvPayments.Columns["PaymentID"].HeaderText = "رقم الدفعة";
                dgvPayments.Columns["ContractDisplay"].HeaderText = "العقد";
                dgvPayments.Columns["Amount"].HeaderText = "المبلغ";
                dgvPayments.Columns["AmountType"].HeaderText = "فئة الدفع";
                dgvPayments.Columns["Recipient"].HeaderText = "المستلم";
                dgvPayments.Columns["Handler"].HeaderText = "المناول";
                dgvPayments.Columns["Description"].HeaderText = "الوصف";
                dgvPayments.Columns["PaymentType"].HeaderText = "نوع العملية";
                dgvPayments.Columns["PaymentMethod"].HeaderText = "طريقة الدفع";
                dgvPayments.Columns["FromWallet"].HeaderText = "من المحفظة  ";
                dgvPayments.Columns["PaymentDate"].HeaderText = "تاريخ الدفع";
                dgvPayments.Columns["OperationTime"].HeaderText = "وقت العملية";
                dgvPayments.Columns["Notes"].HeaderText = "الملاحظات";

                dgvPayments.Columns["Amount"].DefaultCellStyle.Format = "0";
                dgvPayments.AutoResizeColumns();
            }
        }
        private void FilterPayments()
        {
            
        }

        private void ApplyFilters()
        {
            if (paymentsTable == null) return;

            List<string> filters = new List<string>();

            string search = txtSearch.Text.Trim().Replace("'", "''");
            if (!string.IsNullOrEmpty(search))
            {
                string textFilter = $@"
        Convert(PaymentID, 'System.String') LIKE '%{search}%' OR
        ContractDisplay LIKE '%{search}%' OR
        Recipient LIKE '%{search}%' OR
        Handler LIKE '%{search}%' OR
        Description LIKE '%{search}%' OR
        PaymentType LIKE '%{search}%' OR
        PaymentMethod LIKE '%{search}%' OR
        Convert(Amount, 'System.String') LIKE '%{search}%' OR
        Convert(PaymentDate, 'System.String') LIKE '%{search}%' OR
        Notes LIKE '%{search}%'";
                filters.Add("(" + textFilter + ")");
            }

            if (chbin.Checked && !chbout.Checked)
                filters.Add("(PaymentType = 'قبض')");
            else if (!chbin.Checked && chbout.Checked)
                filters.Add("(PaymentType = 'صرف')");

            if (chkDateFilter.Checked)
            {
                DateTime from = dtpFrom.Value.Date;
                DateTime to = dtpTo.Value.Date.AddDays(1);
                // هذا فلتر DataView، استخدمت نفس الصيغة كي يبقى العمل على الكلاينت سايد
                string dateFilter = $"PaymentDate >= #{from:MM/dd/yyyy}# AND PaymentDate < #{to:MM/dd/yyyy}#";
                filters.Add(dateFilter);
            }

            string finalFilter = filters.Count > 0 ? string.Join(" AND ", filters) : "";
            bsPayments.Filter = finalFilter;
        }

        private void btnSave_Click(object sender, EventArgs e)
        {
            string recipient = txtRecip.Text.Trim();
            string handler = txtHand.Text.Trim();
            string paymentMethod = cmbPaymentMethod.SelectedItem?.ToString();
            string transactionType = cmbType.SelectedItem?.ToString();
            string amountType = cmbAmountType.SelectedItem?.ToString();

            if (string.IsNullOrEmpty(recipient) || string.IsNullOrEmpty(handler)
                || string.IsNullOrEmpty(paymentMethod) || string.IsNullOrEmpty(transactionType))
            {
                MessageBox.Show("⚠️ يرجى تعبئة جميع الحقول المطلوبة.", "تنبيه", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            int? contractId = cmbContract.SelectedValue != null ? (int?)cmbContract.SelectedValue : null;

            if (!decimal.TryParse(txtAmount.Text.Trim(), out decimal amount))
            {
                MessageBox.Show("⚠️ المبلغ غير صالح.", "تنبيه", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            bool fromWallet = chkFromWallet.Checked;
            string description = txtDec.Text.Trim();
            string notes = txtNotes.Text.Trim();
            DateTime paymentDate = dtpDate.Value;

            using (var conn = new Npgsql.NpgsqlConnection(connectionString))
            {
                conn.Open();
                using (var tran = conn.BeginTransaction())
                {
                    try
                    {
                        // ترتيب المعاملات مطابق لتعريف الفنكشن في PostgreSQL
                        var cmdText = @"SELECT public.addpaymentandupdatewalletandbalance(
                    @p_contractid, @p_amount, @p_paymentdate, @p_paymentmethod,
                    @p_description, @p_transactiontype, @p_notes, @p_paymentcategory,
                    @p_amounttype, @p_fromwallet, @p_recipient, @p_handler
                );";

                        using (var cmd = new Npgsql.NpgsqlCommand(cmdText, conn, tran))
                        {
                            cmd.Parameters.AddWithValue("p_contractid", contractId.HasValue ? (object)contractId.Value : DBNull.Value);
                            cmd.Parameters.AddWithValue("p_amount", amount);
                            cmd.Parameters.Add("p_paymentdate", NpgsqlTypes.NpgsqlDbType.Timestamp).Value = paymentDate;
                            cmd.Parameters.AddWithValue("p_paymentmethod", (object)paymentMethod ?? DBNull.Value);
                            cmd.Parameters.AddWithValue("p_description", (object)description ?? DBNull.Value);
                            cmd.Parameters.AddWithValue("p_transactiontype", (object)transactionType ?? DBNull.Value);
                            cmd.Parameters.AddWithValue("p_notes", (object)notes ?? DBNull.Value);
                            cmd.Parameters.AddWithValue("p_paymentcategory", "All");
                            cmd.Parameters.AddWithValue("p_amounttype", (object)amountType ?? DBNull.Value);
                            cmd.Parameters.AddWithValue("p_fromwallet", fromWallet);
                            cmd.Parameters.AddWithValue("p_recipient", (object)recipient ?? DBNull.Value);
                            cmd.Parameters.AddWithValue("p_handler", (object)handler ?? DBNull.Value);

                            cmd.ExecuteNonQuery();
                        }

                        tran.Commit();
                        MessageBox.Show("✅ تم إضافة الدفعة بنجاح.", "تم");
                        LoadPayments();
                        ClearFields();
                    }
                    catch (Exception ex)
                    {
                        try { tran.Rollback(); } catch { }
                        MessageBox.Show("❌ حدث خطأ أثناء الإضافة:\n" + ex.Message, "خطأ");
                    }
                }
            }
        }

        // --------------------- تعديل الدفعة المبسط ---------------------
        private void btnEdit_Click(object sender, EventArgs e)
        {
            if (dgvPayments.SelectedRows.Count == 0)
            {
                MessageBox.Show("⚠️ الرجاء الاختيار قبل التعديل.", "تنبيه", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            DataGridViewRow row = dgvPayments.SelectedRows[0];
            if (row.Cells["PaymentID"].Value == null || row.Cells["PaymentID"].Value == DBNull.Value)
            {
                MessageBox.Show("⚠️ الرجاء الاختيار قبل التعديل.", "تنبيه", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            int paymentId = Convert.ToInt32(row.Cells["PaymentID"].Value);

            DateTime paymentDate = dtpDate.Value;
            string recipient = txtRecip.Text.Trim();
            string handler = txtHand.Text.Trim();
            string paymentMethod = cmbPaymentMethod.SelectedItem?.ToString() ?? "نقدي";
            string notes = txtNotes.Text.Trim();
            string description = txtDec.Text.Trim();

            using (var conn = new NpgsqlConnection(connectionString))
            {
                conn.Open();
                using (var tran = conn.BeginTransaction())
                {
                    try
                    {
                        var updatePayment = @"
                UPDATE payments
                SET paymentdate=@date,
                    recipient=@recipient,
                    handler=@handler,
                    paymentmethod=@method
                WHERE paymentid=@paymentId";

                        using (var cmd = new NpgsqlCommand(updatePayment, conn, tran))
                        {
                            cmd.Parameters.AddWithValue("date", paymentDate);
                            cmd.Parameters.AddWithValue("recipient", recipient);
                            cmd.Parameters.AddWithValue("handler", handler);
                            cmd.Parameters.AddWithValue("method", paymentMethod);
                            cmd.Parameters.AddWithValue("paymentId", paymentId);
                            cmd.ExecuteNonQuery();
                        }

                        var updateWallet = @"
                UPDATE wallet
                SET transactiondate=@date,
                    description=@desc,
                    notes=@notes,
                    paymentmethod=@method
                WHERE paymentid=@paymentId";

                        using (var cmd2 = new NpgsqlCommand(updateWallet, conn, tran))
                        {
                            cmd2.Parameters.AddWithValue("date", paymentDate);
                            cmd2.Parameters.AddWithValue("desc", description);
                            cmd2.Parameters.AddWithValue("notes", notes);
                            cmd2.Parameters.AddWithValue("method", paymentMethod);
                            cmd2.Parameters.AddWithValue("paymentId", paymentId);
                            cmd2.ExecuteNonQuery();
                        }

                        tran.Commit();
                        MessageBox.Show("✅ تم تعديل العملية بنجاح", "تم");
                        LoadPayments();
                        ClearFields();
                    }
                    catch (Exception ex)
                    {
                        try { tran.Rollback(); } catch { }
                        MessageBox.Show("❌ حدث خطأ أثناء تعديل العملية:\n" + ex.Message);
                    }
                }
            }
        }

        // --------------------- الحذف ---------------------
        private void btnDelete_Click(object sender, EventArgs e)
        {
            if (dgvPayments.SelectedRows.Count == 0)
            {
                MessageBox.Show("⚠️ الرجاء الاختيار قبل الحذف.", "تنبيه", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            DataGridViewRow row = dgvPayments.SelectedRows[0];
            if (row.Cells["PaymentID"].Value == null || row.Cells["PaymentID"].Value == DBNull.Value)
            {
                MessageBox.Show("⚠️ الرجاء الاختيار قبل الحذف.", "تنبيه", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            int paymentId = Convert.ToInt32(row.Cells["PaymentID"].Value);
            int? contractId = row.Cells["ContractID"].Value != DBNull.Value ? (int?)Convert.ToInt32(row.Cells["ContractID"].Value) : null;
            decimal amount = Convert.ToDecimal(row.Cells["Amount"].Value);
            string transactionType = row.Cells["PaymentType"].Value?.ToString() ?? "قبض";
            string amountType = row.Cells["AmountType"].Value?.ToString();
            bool fromWallet = row.Cells["FromWallet"].Value != DBNull.Value ? Convert.ToBoolean(row.Cells["FromWallet"].Value) : false;

            DialogResult confirm = MessageBox.Show(
                contractId != null
                ? "⚠️ هذه الدفعة مرتبطة بعقد!\nسيتم تعديل مبالغ العقد بعد الحذف.\nهل أنت متأكد؟"
                : "هل تريد حذف هذه العملية؟",
                "تأكيد الحذف",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning);

            if (confirm != DialogResult.Yes) return;

            using (var conn = new NpgsqlConnection(connectionString))
            {
                conn.Open();
                using (var tran = conn.BeginTransaction())
                {
                    try
                    {
                        decimal signedAmount = transactionType == "قبض" ? -amount : amount;
                        decimal signedAmountForPaid = transactionType == "قبض" ? -amount : amount;

                        if (contractId != null)
                        {
                            if (!string.IsNullOrEmpty(amountType))
                            {
                                string column = null;
                                if (amountType == "مبلغ الإستقدام") column = "recruitmentfee";
                                else if (amountType == "مبلغ التأشيرة") column = "visafee";
                                else if (amountType == "مبلغ الخدمات") column = "servicefee";

                                if (!string.IsNullOrEmpty(column))
                                {
                                    var updateCategory = $@"
                                UPDATE contracts
                                SET {column} = COALESCE({column},0) + @amount
                                WHERE contractid=@contractId";
                                    using (var cmd = new NpgsqlCommand(updateCategory, conn, tran))
                                    {
                                        cmd.Parameters.AddWithValue("amount", signedAmount);
                                        cmd.Parameters.AddWithValue("contractId", contractId.Value);
                                        cmd.ExecuteNonQuery();
                                    }
                                }
                            }

                            if (string.IsNullOrEmpty(amountType) || (transactionType == "قبض" && !fromWallet))
                            {
                                var updatePaid = @"
                        UPDATE contracts
                        SET paidamount = COALESCE(paidamount,0) + @amount
                        WHERE contractid=@contractId";
                                using (var cmd = new NpgsqlCommand(updatePaid, conn, tran))
                                {
                                    cmd.Parameters.AddWithValue("amount", signedAmountForPaid);
                                    cmd.Parameters.AddWithValue("contractId", contractId.Value);
                                    cmd.ExecuteNonQuery();
                                }
                            }

                            var recalcTotal = @"
                    UPDATE contracts
                    SET totalamount = COALESCE(visafee,0)+COALESCE(recruitmentfee,0)+COALESCE(servicefee,0)
                    WHERE contractid=@contractId";
                            using (var cmd = new NpgsqlCommand(recalcTotal, conn, tran))
                            {
                                cmd.Parameters.AddWithValue("contractId", contractId.Value);
                                cmd.ExecuteNonQuery();
                            }
                        }

                        var deleteWallet = new NpgsqlCommand("DELETE FROM wallet WHERE paymentid=@id", conn, tran);
                        deleteWallet.Parameters.AddWithValue("id", paymentId);
                        deleteWallet.ExecuteNonQuery();

                        var deletePayment = new NpgsqlCommand("DELETE FROM payments WHERE paymentid=@id", conn, tran);
                        deletePayment.Parameters.AddWithValue("id", paymentId);
                        deletePayment.ExecuteNonQuery();

                        if (contractId == null)
                        {
                            var updateBalance = new NpgsqlCommand(@"
                    UPDATE balance
                    SET currentbalance = currentbalance + @amount
                    WHERE balanceid=1", conn, tran);
                            updateBalance.Parameters.AddWithValue("amount", signedAmount);
                            updateBalance.ExecuteNonQuery();
                        }
                        else
                        {
                            var updateBalanceFromContracts = new NpgsqlCommand(@"
                    UPDATE balance
                    SET currentbalance = COALESCE((SELECT SUM(paidamount - totalamount) FROM contracts),0)
                    WHERE balanceid=1", conn, tran);
                            updateBalanceFromContracts.ExecuteNonQuery();
                        }

                        tran.Commit();
                        MessageBox.Show("✅ تم حذف العملية بنجاح", "تم");
                        LoadPayments();
                        ClearFields();
                    }
                    catch (Exception ex)
                    {
                        try { tran.Rollback(); } catch { }
                        MessageBox.Show("❌ حدث خطأ أثناء الحذف:\n" + ex.Message);
                    }
                }
            }
        }
        // --------------------- مسح الحقول ---------------------
        private void ClearFields()
        {
            // 🧹 أولاً: مسح الحقول النصية
            txtAmount.Clear();
            txtRecip.Clear();
            txtHand.Clear();
            txtDec.Clear();
            txtNotes.Clear();

            // 🧾 إعادة القوائم
            cmbContract.SelectedIndex = -1;
            cmbPaymentMethod.SelectedIndex = -1;
            cmbType.SelectedIndex = -1;
            cmbAmountType.SelectedIndex = -1;
            cmbType.Enabled = true;
            
            // 🗓️ إعادة التواريخ
            dtpDate.Value = DateTime.Now;
            dtpFrom.Value = DateTime.Now;
            dtpTo.Value = DateTime.Now;

            // 🔍 مسح البحث والفلاتر
            txtSearch.Clear();
            chbin.Checked = false;
            chbout.Checked = false;


            // لو عندك Checkbox لتفعيل الفلترة بالتاريخ (مثل chkDateFilter)
            if (chkDateFilter != null) chkDateFilter.Checked = false;

            // 🧭 إعادة النص أو التنبيه
            lblRemaining.Text = "";

            // ❌ إلغاء الفلتر تمامًا
            bsPayments.Filter = string.Empty;

            // ✅ تطبيق تحديث لعرض كل البيانات
            //ApplyFilters(); // ← أهم خطوة: ترجع الوضع الافتراضي المنسّق

           


        }
        // --------------------- عند اختيار صف ---------------------
        private void dgvPayments_SelectionChanged(object sender, EventArgs e)
        {
            if (dgvPayments.CurrentRow == null || !IsRowValid(dgvPayments.CurrentRow))
            {
                ClearFields();
                return;
            }

            DataGridViewRow row = dgvPayments.CurrentRow;

            object SafeValue(string columnName)
            {
                if (!dgvPayments.Columns.Contains(columnName))
                    return null;
                return row.Cells[columnName]?.Value == DBNull.Value ? null : row.Cells[columnName]?.Value;
            }
            decimal amount = 0;

            var value = SafeValue("Amount");
            if (value != null && decimal.TryParse(value.ToString(), out decimal temp))
            {
                amount = temp;
            }

            txtAmount.Text = amount.ToString("0");

            txtRecip.Text = SafeValue("Recipient")?.ToString() ?? "";
            txtHand.Text = SafeValue("Handler")?.ToString() ?? "";
            txtDec.Text = SafeValue("Description")?.ToString() ?? "";
            txtNotes.Text = SafeValue("Notes")?.ToString() ?? "";

            if (SafeValue("PaymentDate") != null)
                dtpDate.Value = Convert.ToDateTime(SafeValue("PaymentDate"));
            else
                dtpDate.Value = DateTime.Now;

            string type = SafeValue("TransactionType")?.ToString() ?? "";
            cmbType.SelectedItem = type;
            cmbType.Enabled = false;

            string amountType = SafeValue("AmountType")?.ToString() ?? "";
            if (!string.IsNullOrEmpty(amountType))
                cmbAmountType.SelectedItem = amountType;
            else
                cmbAmountType.SelectedIndex = -1;

            string method = SafeValue("PaymentMethod")?.ToString() ?? "";
            cmbPaymentMethod.SelectedItem = method;

            bool fromWallet = false;
            if (SafeValue("FromWallet") != null)
                bool.TryParse(SafeValue("FromWallet").ToString(), out fromWallet);
            chkFromWallet.Checked = fromWallet;

            string contractDisplay = SafeValue("ContractDisplay")?.ToString() ?? "";
            if (!string.IsNullOrEmpty(contractDisplay))
            {
                foreach (DataRowView drv in cmbContract.Items)
                {
                    if (drv["ContractDisplay"].ToString() == contractDisplay)
                    {
                        cmbContract.SelectedValue = drv["ContractID"];
                        break;
                    }
                }
            }
            else
            {
                cmbContract.SelectedIndex = -1;
            }

            int? contractId = SafeValue("ContractID") != null ? Convert.ToInt32(SafeValue("ContractID")) : (int?)null;
            if (contractId != null)
            {
                using (var conn = new NpgsqlConnection(connectionString))
                {
                    conn.Open();
                    using (var cmd = new NpgsqlCommand("SELECT totalamount, paidamount FROM contracts WHERE contractid=@id", conn))
                    {
                        cmd.Parameters.AddWithValue("id", contractId.Value);
                        using (var dr = cmd.ExecuteReader())
                        {
                            if (dr.Read())
                            {
                                decimal total = dr["totalamount"] == DBNull.Value ? 0 : Convert.ToDecimal(dr["totalamount"]);
                                decimal paid = dr["paidamount"] == DBNull.Value ? 0 : Convert.ToDecimal(dr["paidamount"]);
                                decimal remaining = total - paid;
                                lblRemaining.Text = $"المتبقي على العقد: {Math.Abs(remaining):C}";

                                lblRemaining.ForeColor =
                                    remaining > 0 ? Color.Red :
                                    remaining == 0 ? Color.Black : Color.Green;
                            }
                        }
                    }
                }
            }
            else
            {
                lblRemaining.Text = "";
            }

            btnEdit.Enabled = true;
            btnDelete.Enabled = true;
        }

        private void Form8_Load(object sender, EventArgs e)
        {
            ClearFields();
            cmbType.Enabled = true; // ✋ يتعطل عند اختيار سجل

        }

        private void LoadComboBoxes()
        {
            // طريقة الدفع
            cmbPaymentMethod.Items.Clear();
            cmbPaymentMethod.Items.AddRange(new string[] { "نقدي", "تحويل بنكي", "شيك", "بطاقة" });

            // نوع العملية
            cmbType.Items.Clear();
            cmbType.Items.AddRange(new string[] { "قبض", "صرف" });
        }

        private bool IsRowValid(DataGridViewRow row)
        {
            if (row == null) return false;
            if (row.IsNewRow) return false;
            if (row.DataGridView == null) return false;
            if (!row.DataGridView.Columns.Contains("PaymentID")) return false;

            object idValue = row.Cells["PaymentID"].Value;
            if (idValue == null || idValue == DBNull.Value) return false;
            if (!int.TryParse(idValue.ToString(), out int id)) return false;
            return id > 0;
        }
        private void label3_Click(object sender, EventArgs e)
        {

        }

        private void chbin_CheckedChanged(object sender, EventArgs e)
        {
            if (chbin.Checked)
                chbout.Checked = false;
            FilterPayments();
        }

        private void chbout_CheckedChanged(object sender, EventArgs e)
        {
            if (chbout.Checked)
                chbin.Checked = false;
            FilterPayments();
        }
        private void btnPaymentReport_Click(object sender, EventArgs e)
        {
            if (bsPayments == null || bsPayments.Count == 0)
            {
                MessageBox.Show("⚠️ لا توجد بيانات لعرضها في التقرير.", "تنبيه", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            DataTable data = null;

            // إذا كان هناك BindingSource مع DataView (فلترة)
            if (bsPayments.List is DataView dv)
                data = dv.ToTable();
            else if (bsPayments.DataSource is DataTable dt)
                data = dt.Copy();

            // إزالة الأعمدة الداخلية لو موجودة
            if (data.Columns.Contains("RemainingMinutes"))
                data.Columns.Remove("RemainingMinutes");

            // حفظ البيانات المفلترة مؤقتًا
            SharedData.FilteredPaymentsData = data;

            // فتح الفورم الخاص بالتقرير
            ReportForm4 reportForm = new ReportForm4();
            reportForm.ShowDialog();
        }

        private void btnFilterByDate_Click(object sender, EventArgs e)
        {
            if (!chkDateFilter.Checked)
            {
                MessageBox.Show("⚠️ لتفعيل الفلترة بالتاريخ، الرجاء تفعيل الشيك بوكس.", "تنبيه", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            ApplyFilters();
        }

        private void txtSearch_TextChanged(object sender, EventArgs e)
        {

        }

        private void panel1_Paint(object sender, PaintEventArgs e)
        {

        }

        private void btnClear_Click(object sender, EventArgs e)
        {
            ClearFields();

        }

        private void button1_Click(object sender, EventArgs e)
        {
            ExcelExporter.Export(dgvPayments);
        }
    }
}



