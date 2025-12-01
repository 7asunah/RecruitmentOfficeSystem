
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.Linq;
using System.Net.NetworkInformation;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;
using Npgsql;   // ← المهم
using NpgsqlTypes;

namespace RecruitmentOfficeSystem
{
    public partial class Form9 : Form

    {
        string connectionString =
          "Host=db.cpkbrmjiomjgdnnotbnb.supabase.co;" +
              "Port=5432;" +
              "Database=postgres;" +
              "Username=postgres;" +
              "Password=@@@R19ec27@@@;" +
              "SSL Mode=Require;" +
              "Trust Server Certificate=true;";
        private System.Windows.Forms.Timer timer2;
        private bool isEditing = false; // هذا لمنع التحديث أثناء التعديل

        public Form9()
        {
            InitializeComponent();
            LoadComboBoxes();
            ClearFields();
            LoadPayments();
            txtSearch.TextChanged += (s, e) => ApplyFilters();
            // فلترة تلقائية عند تغيير التواريخ
            dtpFrom.ValueChanged += (s, e2) => ApplyFilters();
            dtpTo.ValueChanged += (s, e2) => ApplyFilters();
        }

        DataTable paymentsTable;
        private BindingSource bsBonds = new BindingSource();
        private bool isClearing = false;





        // --------------------- تحميل السندات ---------------------
        private void LoadPayments()
        {
            using (var conn = new NpgsqlConnection(connectionString))
            {
                conn.Open();
                var da = new NpgsqlDataAdapter(@"
                    SELECT id, type, amunt, transtype, handler, recep, date, note
                    FROM bonds
                    ORDER BY id ASC", conn);

                if (paymentsTable == null)
                    paymentsTable = new DataTable();
                else
                    paymentsTable.Clear();

                da.Fill(paymentsTable);

                bsBonds.DataSource = paymentsTable;
                dgvPayments.DataSource = bsBonds;

                dgvPayments.ClearSelection();
                dgvPayments.CurrentCell = null;

                dgvPayments.Columns["id"].HeaderText = "رقم السند";
                dgvPayments.Columns["type"].HeaderText = "طريقة الدفع";
                dgvPayments.Columns["amunt"].HeaderText = "المبلغ";
                dgvPayments.Columns["transtype"].HeaderText = "النوع";
                dgvPayments.Columns["handler"].HeaderText = "المستلم";
                dgvPayments.Columns["recep"].HeaderText = "المناول";
                dgvPayments.Columns["date"].HeaderText = "التاريخ";
                dgvPayments.Columns["note"].HeaderText = "الملاحظات";

                dgvPayments.Columns["amunt"].DefaultCellStyle.Format = "0";
            }
        }

        // --------------------- فلترة ---------------------
        private void ApplyFilters()
        {
            if (paymentsTable == null) return;

            List<string> filters = new List<string>();
            string search = txtSearch.Text.Trim().Replace("'", "''");

            if (!string.IsNullOrEmpty(search))
            {
                filters.Add($@"
                    (Convert(id, 'System.String') LIKE '%{search}%'
                    OR type LIKE '%{search}%'
                    OR transtype LIKE '%{search}%'
                    OR handler LIKE '%{search}%'
                    OR recep LIKE '%{search}%'
                    OR Convert(date, 'System.String') LIKE '%{search}%'
                    OR note LIKE '%{search}%')");
            }

            string fromStr = dtpFrom.Value.Date.ToString("yyyy-MM-dd");
            string toStr = dtpTo.Value.Date.AddDays(1).ToString("yyyy-MM-dd");

            filters.Add($"date >= '{fromStr}' AND date < '{toStr}'");

            bsBonds.Filter = filters.Count > 0 ? string.Join(" AND ", filters) : "";
        }

        // --------------------- إضافة ---------------------
        private void btnSave_Click(object sender, EventArgs e)
        {
            string recipient = txtRecip.Text.Trim();
            string handler = txtHand.Text.Trim();
            string tranType = cmbType.SelectedItem?.ToString();
            string paymentMethod = cmbPaymentMethod.SelectedItem?.ToString();

            if (string.IsNullOrEmpty(recipient) || string.IsNullOrEmpty(handler)
                || string.IsNullOrEmpty(paymentMethod) || string.IsNullOrEmpty(tranType))
            {
                MessageBox.Show("⚠️ يرجى تعبئة جميع الحقول المطلوبة.", "تنبيه", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (!decimal.TryParse(txtAmount.Text.Trim(), out decimal amount))
            {
                MessageBox.Show("⚠️ المبلغ غير صالح.", "تنبيه", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            string notes = txtNotes.Text.Trim();
            DateTime paymentDate = dtpDate.Value;

            using (var conn = new NpgsqlConnection(connectionString))
            {
                conn.Open();
                using (var tran = conn.BeginTransaction())
                {
                    try
                    {
                        var cmd = new NpgsqlCommand(@"
                            INSERT INTO bonds(type, amunt, transtype, handler, recep, date, note)
                            VALUES(@type, @amunt, @transtype, @handler, @recep, @date, @note)
                            RETURNING id;", conn, tran);

                        cmd.Parameters.AddWithValue("type", paymentMethod ?? (object)DBNull.Value);
                        cmd.Parameters.AddWithValue("amunt", amount);
                        cmd.Parameters.AddWithValue("transtype", tranType ?? (object)DBNull.Value);
                        cmd.Parameters.AddWithValue("handler", recipient ?? (object)DBNull.Value);
                        cmd.Parameters.AddWithValue("recep", handler ?? (object)DBNull.Value);
                        cmd.Parameters.AddWithValue("date", paymentDate);
                        cmd.Parameters.AddWithValue("note", notes ?? (object)DBNull.Value);

                        int newId = Convert.ToInt32(cmd.ExecuteScalar());
                        tran.Commit();
                        MessageBox.Show("✅ تم إضافة السند.", "تم");
                        LoadPayments();
                        ClearFields();
                    }
                    catch (Exception ex)
                    {
                        tran.Rollback();
                        MessageBox.Show("❌ حدث خطأ أثناء الإضافة:\n" + ex.Message, "خطأ");
                    }
                }
            }
        }

        // --------------------- تعديل ---------------------
        private void btnEdit_Click(object sender, EventArgs e)
        {
            if (dgvPayments.SelectedRows.Count == 0) return;

            DataGridViewRow row = dgvPayments.SelectedRows[0];
            int id = Convert.ToInt32(row.Cells["id"].Value);

            if (!decimal.TryParse(txtAmount.Text.Trim(), out decimal amount))
            {
                MessageBox.Show("⚠️ المبلغ غير صالح.", "تنبيه", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            string recipient = txtRecip.Text.Trim();
            string handler = txtHand.Text.Trim();
            string tranType = cmbType.SelectedItem?.ToString();
            string paymentMethod = cmbPaymentMethod.SelectedItem?.ToString();
            string notes = txtNotes.Text.Trim();
            DateTime paymentDate = dtpDate.Value;

            using (var conn = new NpgsqlConnection(connectionString))
            {
                conn.Open();
                using (var tran = conn.BeginTransaction())
                {
                    try
                    {
                        var cmd = new NpgsqlCommand(@"
                            UPDATE bonds
                            SET type=@type, handler=@handler,
                                recep=@recep, date=@date, note=@note
                            WHERE id=@id;", conn, tran);

                        cmd.Parameters.AddWithValue("type", paymentMethod ?? (object)DBNull.Value);
                        cmd.Parameters.AddWithValue("handler", recipient ?? (object)DBNull.Value);
                        cmd.Parameters.AddWithValue("recep", handler ?? (object)DBNull.Value);
                        cmd.Parameters.AddWithValue("date", paymentDate);
                        cmd.Parameters.AddWithValue("note", notes ?? (object)DBNull.Value);
                        cmd.Parameters.AddWithValue("id", id);

                        cmd.ExecuteNonQuery();
                        tran.Commit();
                        MessageBox.Show("✅ تم تعديل السند.", "تم");
                        LoadPayments();
                        ClearFields();
                    }
                    catch (Exception ex)
                    {
                        tran.Rollback();
                        MessageBox.Show("❌ حدث خطأ أثناء التعديل:\n" + ex.Message, "خطأ");
                    }
                }
            }
        }

        // --------------------- حذف ---------------------
        private void btnDelete_Click(object sender, EventArgs e)
        {
            if (dgvPayments.SelectedRows.Count == 0) return;

            int id = Convert.ToInt32(dgvPayments.SelectedRows[0].Cells["id"].Value);

            DialogResult confirm = MessageBox.Show("هل تريد حذف هذا السند؟", "تأكيد الحذف", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
            if (confirm != DialogResult.Yes) return;

            using (var conn = new NpgsqlConnection(connectionString))
            {
                conn.Open();
                using (var tran = conn.BeginTransaction())
                {
                    try
                    {
                        var cmd = new NpgsqlCommand("DELETE FROM bonds WHERE id=@id;", conn, tran);
                        cmd.Parameters.AddWithValue("id", id);
                        cmd.ExecuteNonQuery();
                        tran.Commit();
                        MessageBox.Show("✅ تم حذف السند.", "تم");
                        LoadPayments();
                        ClearFields();
                    }
                    catch (Exception ex)
                    {
                        tran.Rollback();
                        MessageBox.Show("❌ حدث خطأ أثناء الحذف:\n" + ex.Message, "خطأ");
                    }
                }
            }
        }

        // --------------------- مسح الحقول ---------------------
        private void ClearFields()
        {
            txtAmount.Clear();
            txtRecip.Clear();
            txtHand.Clear();
            txtNotes.Clear();
            txtSearch.Clear();

            cmbType.SelectedIndex = -1;
            cmbType.Enabled = true;
            cmbPaymentMethod.SelectedIndex = -1;

            dtpDate.Value = DateTime.Now;
            dtpFrom.Value = DateTime.Now;
            dtpTo.Value = DateTime.Now;

           

            bsBonds.Filter = string.Empty;

        }
        // --------------------- عند اختيار صف ---------------------
        private void dgvPayments_SelectionChanged(object sender, EventArgs e)
        {
            // منع التفاعل أثناء المسح
            if (isClearing) return;

            // إذا لا يوجد أي صف محدد فعليًا → لا تعمل شيء
            if (dgvPayments.CurrentCell == null ||
                dgvPayments.SelectedRows.Count == 0 ||
                dgvPayments.SelectedRows[0].IsNewRow)
            {
                return;
            }

            DataGridViewRow row = dgvPayments.SelectedRows[0];

            object SafeValue(string col)
            {
                if (!dgvPayments.Columns.Contains(col)) return null;
                var val = row.Cells[col]?.Value;
                return val == null || val == DBNull.Value ? null : val;
            }
            decimal amount = 0;

            // جلب القيمة بأمان
            var value = SafeValue("amunt");
            if (value != null && decimal.TryParse(value.ToString(), out decimal temp))
            {
                amount = temp;
            }

            // عرض المبلغ بدون فواصل
            txtAmount.Text = amount.ToString("0"); // فقط الجزء الصحيح


            // الحقول النصية

            txtRecip.Text = SafeValue("handler")?.ToString() ?? "";
            txtHand.Text = SafeValue("recep")?.ToString() ?? "";
            txtNotes.Text = SafeValue("note")?.ToString() ?? "";

            // التاريخ
            if (SafeValue("date") != null)
                dtpDate.Value = Convert.ToDateTime(SafeValue("date"));
            else
                dtpDate.Value = DateTime.Now;

            // طريقة الدفع (Type)
            string paymentMethod = SafeValue("type")?.ToString() ?? "";
            if (!string.IsNullOrEmpty(paymentMethod) && cmbPaymentMethod.Items.Contains(paymentMethod))
                cmbPaymentMethod.SelectedItem = paymentMethod;
            else
                cmbPaymentMethod.SelectedIndex = -1;

            // نوع العملية (TranType)
            string tranType = SafeValue("transtype")?.ToString() ?? "";
            if (!string.IsNullOrEmpty(tranType) && cmbType.Items.Contains(tranType))
                cmbType.SelectedItem = tranType;
            else
                cmbType.SelectedIndex = -1;

            btnEdit.Enabled = true;
            btnDelete.Enabled = true;
        }

        private void Form9_Load(object sender, EventArgs e)
        {
            ClearFields();
            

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
            if (!row.DataGridView.Columns.Contains("id")) return false;

            object idValue = row.Cells["id"].Value;
            if (idValue == null || idValue == DBNull.Value) return false;
            if (!int.TryParse(idValue.ToString(), out int id)) return false;
            return id > 0;
        }

        private void label3_Click(object sender, EventArgs e)
        {

        }

        private void btnPaymentReport_Click(object sender, EventArgs e)
        {
            ReportsForm reportForm = new ReportsForm();
            reportForm.ShowDialog();
        }

        

        private void txtSearch_TextChanged(object sender, EventArgs e)
        {

        }

        private void panel1_Paint(object sender, PaintEventArgs e)
        {

        }

        private void btnClear_Click(object sender, EventArgs e)
        {
            isClearing = true; // يمنع SelectionChanged من العمل

            ClearFields();

            dgvPayments.ClearSelection();
            dgvPayments.CurrentCell = null;

            isClearing = false;

        }

        private void button1_Click(object sender, EventArgs e)
        {
            ExcelExporter.Export(dgvPayments);
        }
    }
}



