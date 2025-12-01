using ClosedXML.Excel;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace RecruitmentOfficeSystem
{
    internal class ExcelExporter
    {
        public static void Export(DataGridView dgv)
        {
            // تحويل الداتا قريد إلى DataTable
            DataTable dt = new DataTable();

            foreach (DataGridViewColumn col in dgv.Columns)
                dt.Columns.Add(col.HeaderText);

            foreach (DataGridViewRow row in dgv.Rows)
            {
                if (!row.IsNewRow)
                {
                    DataRow dRow = dt.NewRow();
                    for (int i = 0; i < dgv.Columns.Count; i++)
                        dRow[i] = row.Cells[i].Value?.ToString();

                    dt.Rows.Add(dRow);
                }
            }

            // حفظ الملف
            SaveFileDialog sfd = new SaveFileDialog();
            sfd.Filter = "Excel File (*.xlsx)|*.xlsx";
            sfd.FileName = "Export.xlsx";

            if (sfd.ShowDialog() == DialogResult.OK)
            {
                using (XLWorkbook wb = new XLWorkbook())
                {
                    var ws = wb.Worksheets.Add(dt, "Sheet1");

                    // تنسيق الهيدر
                    var headerRange = ws.Range(1, 1, 1, dt.Columns.Count);
                    headerRange.Style.Font.Bold = true;
                    headerRange.Style.Fill.BackgroundColor = XLColor.FromHtml("#4a90e2");
                    headerRange.Style.Font.FontColor = XLColor.White;
                    headerRange.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                    headerRange.Style.Border.BottomBorder = XLBorderStyleValues.Thick;

                    // جميع الخلايا وسط
                    ws.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

                    // أسطر متناوبة
                    for (int i = 2; i <= dt.Rows.Count + 1; i++)
                    {
                        if (i % 2 == 0)
                            ws.Row(i).Style.Fill.BackgroundColor = XLColor.FromHtml("#f7f7f7");
                    }

                    // الحدود
                    ws.RangeUsed().Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
                    ws.RangeUsed().Style.Border.InsideBorder = XLBorderStyleValues.Thin;

                    // ضبط عرض الأعمدة
                    ws.Columns().AdjustToContents();

                    // حفظ
                    wb.SaveAs(sfd.FileName);
                }

                MessageBox.Show("تم التصدير بنجاح!", "نجاح", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }
    }
}
