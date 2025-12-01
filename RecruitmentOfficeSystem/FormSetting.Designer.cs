namespace RecruitmentOfficeSystem
{
    partial class FormSetting
    {
        /// <summary>
        /// Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        /// Clean up any resources being used.
        /// </summary>
        /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        /// <summary>
        /// Required method for Designer support - do not modify
        /// the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            System.Windows.Forms.DataGridViewCellStyle dataGridViewCellStyle1 = new System.Windows.Forms.DataGridViewCellStyle();
            System.Windows.Forms.DataGridViewCellStyle dataGridViewCellStyle2 = new System.Windows.Forms.DataGridViewCellStyle();
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(FormSetting));
            this.btnDeleteNationality = new System.Windows.Forms.Button();
            this.btnEditNationality = new System.Windows.Forms.Button();
            this.btnAddNationality = new System.Windows.Forms.Button();
            this.txtUID = new System.Windows.Forms.TextBox();
            this.label1 = new System.Windows.Forms.Label();
            this.dgvNationalities = new System.Windows.Forms.DataGridView();
            this.groupBox1 = new System.Windows.Forms.GroupBox();
            this.label2 = new System.Windows.Forms.Label();
            this.txtPass = new System.Windows.Forms.TextBox();
            ((System.ComponentModel.ISupportInitialize)(this.dgvNationalities)).BeginInit();
            this.groupBox1.SuspendLayout();
            this.SuspendLayout();
            // 
            // btnDeleteNationality
            // 
            this.btnDeleteNationality.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnDeleteNationality.ForeColor = System.Drawing.Color.Red;
            this.btnDeleteNationality.Location = new System.Drawing.Point(30, 215);
            this.btnDeleteNationality.Name = "btnDeleteNationality";
            this.btnDeleteNationality.Size = new System.Drawing.Size(100, 50);
            this.btnDeleteNationality.TabIndex = 4;
            this.btnDeleteNationality.Text = "حذف";
            this.btnDeleteNationality.UseVisualStyleBackColor = true;
            this.btnDeleteNationality.Click += new System.EventHandler(this.btndeleteNationality_Click);
            // 
            // btnEditNationality
            // 
            this.btnEditNationality.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnEditNationality.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(192)))), ((int)(((byte)(192)))), ((int)(((byte)(0)))));
            this.btnEditNationality.Location = new System.Drawing.Point(217, 215);
            this.btnEditNationality.Name = "btnEditNationality";
            this.btnEditNationality.Size = new System.Drawing.Size(100, 50);
            this.btnEditNationality.TabIndex = 3;
            this.btnEditNationality.Text = "تعديل";
            this.btnEditNationality.UseVisualStyleBackColor = true;
            this.btnEditNationality.Click += new System.EventHandler(this.btnEditNationality_Click);
            // 
            // btnAddNationality
            // 
            this.btnAddNationality.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnAddNationality.ForeColor = System.Drawing.Color.ForestGreen;
            this.btnAddNationality.Location = new System.Drawing.Point(406, 215);
            this.btnAddNationality.Name = "btnAddNationality";
            this.btnAddNationality.Size = new System.Drawing.Size(100, 50);
            this.btnAddNationality.TabIndex = 2;
            this.btnAddNationality.Text = "إضافة";
            this.btnAddNationality.UseVisualStyleBackColor = true;
            this.btnAddNationality.Click += new System.EventHandler(this.btnAddNationality_Click);
            // 
            // txtUID
            // 
            this.txtUID.Location = new System.Drawing.Point(75, 49);
            this.txtUID.Name = "txtUID";
            this.txtUID.Size = new System.Drawing.Size(295, 32);
            this.txtUID.TabIndex = 1;
            // 
            // label1
            // 
            this.label1.AutoSize = true;
            this.label1.Location = new System.Drawing.Point(396, 49);
            this.label1.Name = "label1";
            this.label1.Size = new System.Drawing.Size(105, 24);
            this.label1.TabIndex = 0;
            this.label1.Text = "إسم المستخدم";
            // 
            // dgvNationalities
            // 
            this.dgvNationalities.AutoSizeColumnsMode = System.Windows.Forms.DataGridViewAutoSizeColumnsMode.Fill;
            this.dgvNationalities.BackgroundColor = System.Drawing.Color.White;
            this.dgvNationalities.CellBorderStyle = System.Windows.Forms.DataGridViewCellBorderStyle.Raised;
            dataGridViewCellStyle1.Alignment = System.Windows.Forms.DataGridViewContentAlignment.MiddleCenter;
            dataGridViewCellStyle1.BackColor = System.Drawing.Color.White;
            dataGridViewCellStyle1.Font = new System.Drawing.Font("Times New Roman", 12F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            dataGridViewCellStyle1.ForeColor = System.Drawing.Color.Black;
            dataGridViewCellStyle1.SelectionBackColor = System.Drawing.SystemColors.ActiveCaption;
            dataGridViewCellStyle1.SelectionForeColor = System.Drawing.Color.Black;
            dataGridViewCellStyle1.WrapMode = System.Windows.Forms.DataGridViewTriState.True;
            this.dgvNationalities.ColumnHeadersDefaultCellStyle = dataGridViewCellStyle1;
            this.dgvNationalities.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            dataGridViewCellStyle2.Alignment = System.Windows.Forms.DataGridViewContentAlignment.MiddleCenter;
            dataGridViewCellStyle2.BackColor = System.Drawing.Color.White;
            dataGridViewCellStyle2.Font = new System.Drawing.Font("Times New Roman", 14.25F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            dataGridViewCellStyle2.ForeColor = System.Drawing.Color.Black;
            dataGridViewCellStyle2.SelectionBackColor = System.Drawing.SystemColors.ActiveCaption;
            dataGridViewCellStyle2.SelectionForeColor = System.Drawing.Color.Black;
            dataGridViewCellStyle2.WrapMode = System.Windows.Forms.DataGridViewTriState.False;
            this.dgvNationalities.DefaultCellStyle = dataGridViewCellStyle2;
            this.dgvNationalities.GridColor = System.Drawing.Color.Black;
            this.dgvNationalities.Location = new System.Drawing.Point(26, 348);
            this.dgvNationalities.Name = "dgvNationalities";
            this.dgvNationalities.Size = new System.Drawing.Size(535, 179);
            this.dgvNationalities.TabIndex = 1;
            this.dgvNationalities.CellClick += new System.Windows.Forms.DataGridViewCellEventHandler(this.dgvNationalities_CellClick);
            // 
            // groupBox1
            // 
            this.groupBox1.Controls.Add(this.label2);
            this.groupBox1.Controls.Add(this.txtPass);
            this.groupBox1.Controls.Add(this.btnDeleteNationality);
            this.groupBox1.Controls.Add(this.label1);
            this.groupBox1.Controls.Add(this.btnEditNationality);
            this.groupBox1.Controls.Add(this.txtUID);
            this.groupBox1.Controls.Add(this.btnAddNationality);
            this.groupBox1.Font = new System.Drawing.Font("Times New Roman", 15.75F, System.Drawing.FontStyle.Bold);
            this.groupBox1.ForeColor = System.Drawing.SystemColors.ActiveCaption;
            this.groupBox1.Location = new System.Drawing.Point(26, 12);
            this.groupBox1.Name = "groupBox1";
            this.groupBox1.Size = new System.Drawing.Size(535, 306);
            this.groupBox1.TabIndex = 2;
            this.groupBox1.TabStop = false;
            // 
            // label2
            // 
            this.label2.AutoSize = true;
            this.label2.Location = new System.Drawing.Point(396, 128);
            this.label2.Name = "label2";
            this.label2.Size = new System.Drawing.Size(92, 24);
            this.label2.TabIndex = 5;
            this.label2.Text = "كلمة المرور";
            // 
            // txtPass
            // 
            this.txtPass.Location = new System.Drawing.Point(75, 128);
            this.txtPass.Name = "txtPass";
            this.txtPass.Size = new System.Drawing.Size(295, 32);
            this.txtPass.TabIndex = 6;
            // 
            // FormSetting
            // 
            this.AcceptButton = this.btnAddNationality;
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.BackColor = System.Drawing.Color.White;
            this.ClientSize = new System.Drawing.Size(584, 561);
            this.Controls.Add(this.groupBox1);
            this.Controls.Add(this.dgvNationalities);
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog;
            this.Icon = ((System.Drawing.Icon)(resources.GetObject("$this.Icon")));
            this.MaximizeBox = false;
            this.Name = "FormSetting";
            this.RightToLeft = System.Windows.Forms.RightToLeft.Yes;
            this.RightToLeftLayout = true;
            this.Text = "إعدادات المستخدمين";
            this.Load += new System.EventHandler(this.FormSetting_Load);
            ((System.ComponentModel.ISupportInitialize)(this.dgvNationalities)).EndInit();
            this.groupBox1.ResumeLayout(false);
            this.groupBox1.PerformLayout();
            this.ResumeLayout(false);

        }

        #endregion
        private System.Windows.Forms.Label label1;
        private System.Windows.Forms.Button btnDeleteNationality;
        private System.Windows.Forms.Button btnEditNationality;
        private System.Windows.Forms.Button btnAddNationality;
        private System.Windows.Forms.TextBox txtUID;
        private System.Windows.Forms.DataGridView dgvNationalities;
        private System.Windows.Forms.GroupBox groupBox1;
        private System.Windows.Forms.Label label2;
        private System.Windows.Forms.TextBox txtPass;
    }
}