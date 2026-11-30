namespace KnowledgeSystem.Views._03_DepartmentManage._11_ExpenseReimbursement
{
    partial class uc311_ContractorReimbursementInfo
    {
        private System.ComponentModel.IContainer components;
        private DevExpress.XtraLayout.LayoutControl layoutControl;
        private DevExpress.XtraLayout.LayoutControlGroup root;
        private DevExpress.XtraEditors.TextEdit txbRelatedNumber;
        private DevExpress.XtraEditors.TextEdit txbDescription;
        private DevExpress.XtraLayout.LayoutControlItem lcRelatedNumber;
        private DevExpress.XtraLayout.LayoutControlItem lcDescription;

        protected override void Dispose(bool disposing)
        {
            if (disposing && components != null) components.Dispose();
            base.Dispose(disposing);
        }

        private void InitializeComponent()
        {
            this.layoutControl = new DevExpress.XtraLayout.LayoutControl();
            this.root = new DevExpress.XtraLayout.LayoutControlGroup();
            this.txbRelatedNumber = new DevExpress.XtraEditors.TextEdit();
            this.txbDescription = new DevExpress.XtraEditors.TextEdit();
            this.lcRelatedNumber = new DevExpress.XtraLayout.LayoutControlItem();
            this.lcDescription = new DevExpress.XtraLayout.LayoutControlItem();
            ((System.ComponentModel.ISupportInitialize)(this.layoutControl)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.root)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.txbRelatedNumber.Properties)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.txbDescription.Properties)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.lcRelatedNumber)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.lcDescription)).BeginInit();
            this.layoutControl.SuspendLayout();
            this.SuspendLayout();
            this.layoutControl.Controls.Add(this.txbRelatedNumber);
            this.layoutControl.Controls.Add(this.txbDescription);
            this.layoutControl.Dock = System.Windows.Forms.DockStyle.Fill;
            this.layoutControl.Name = "layoutControl";
            this.layoutControl.Root = this.root;
            this.layoutControl.Size = new System.Drawing.Size(560, 96);
            this.layoutControl.Appearance.Control.Font = new System.Drawing.Font("Microsoft JhengHei UI", 14.25F);
            this.layoutControl.Appearance.Control.ForeColor = System.Drawing.Color.Black;
            this.layoutControl.Appearance.Control.Options.UseFont = true;
            this.layoutControl.Appearance.Control.Options.UseForeColor = true;
            this.layoutControl.Appearance.DisabledLayoutItem.ForeColor = System.Drawing.Color.Black;
            this.layoutControl.Appearance.DisabledLayoutItem.Options.UseForeColor = true;
            this.root.EnableIndentsWithoutBorders = DevExpress.Utils.DefaultBoolean.True;
            this.root.GroupBordersVisible = false;
            this.root.Padding = new DevExpress.XtraLayout.Utils.Padding(10, 10, 10, 10);
            this.root.Items.AddRange(new DevExpress.XtraLayout.BaseLayoutItem[] { this.lcRelatedNumber, this.lcDescription });
            this.root.Name = "root";
            this.root.Size = new System.Drawing.Size(560, 96);
            this.root.TextVisible = false;
            this.txbRelatedNumber.Name = "txbRelatedNumber";
            this.txbRelatedNumber.StyleController = this.layoutControl;
            this.txbRelatedNumber.TabIndex = 0;
            this.txbRelatedNumber.Properties.MaxLength = 100;
            this.txbDescription.Name = "txbDescription";
            this.txbDescription.StyleController = this.layoutControl;
            this.txbDescription.TabIndex = 1;
            this.txbDescription.Properties.MaxLength = 255;
            this.lcRelatedNumber.Name = "lcRelatedNumber";
            this.lcRelatedNumber.Control = this.txbRelatedNumber;
            this.lcRelatedNumber.Text = "相關編號<color=red>*</color>";
            this.lcRelatedNumber.AllowHtmlStringInCaption = true;
            this.lcRelatedNumber.AppearanceItemCaption.Font = new System.Drawing.Font("Microsoft JhengHei UI", 14.25F);
            this.lcRelatedNumber.AppearanceItemCaption.ForeColor = System.Drawing.Color.Black;
            this.lcRelatedNumber.AppearanceItemCaption.Options.UseFont = true;
            this.lcRelatedNumber.AppearanceItemCaption.Options.UseForeColor = true;
            this.lcRelatedNumber.Padding = new DevExpress.XtraLayout.Utils.Padding(2, 2, 2, 2);
            this.lcRelatedNumber.TextToControlDistance = 4;
            this.lcRelatedNumber.Location = new System.Drawing.Point(0, 0);
            this.lcRelatedNumber.Size = new System.Drawing.Size(540, 38);
            this.lcDescription.Name = "lcDescription";
            this.lcDescription.Control = this.txbDescription;
            this.lcDescription.Text = "說明<color=red>*</color>";
            this.lcDescription.AllowHtmlStringInCaption = true;
            this.lcDescription.AppearanceItemCaption.Font = new System.Drawing.Font("Microsoft JhengHei UI", 14.25F);
            this.lcDescription.AppearanceItemCaption.ForeColor = System.Drawing.Color.Black;
            this.lcDescription.AppearanceItemCaption.Options.UseFont = true;
            this.lcDescription.AppearanceItemCaption.Options.UseForeColor = true;
            this.lcDescription.Padding = new DevExpress.XtraLayout.Utils.Padding(2, 2, 2, 2);
            this.lcDescription.TextToControlDistance = 4;
            this.lcDescription.Location = new System.Drawing.Point(0, 38);
            this.lcDescription.Size = new System.Drawing.Size(540, 38);
            this.AutoScaleDimensions = new System.Drawing.SizeF(7F, 17F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.BackColor = System.Drawing.Color.FromArgb(244, 244, 244);
            this.Controls.Add(this.layoutControl);
            this.Font = new System.Drawing.Font("Microsoft JhengHei UI", 9.75F);
            this.Name = "uc311_ContractorReimbursementInfo";
            this.Size = new System.Drawing.Size(560, 96);
            ((System.ComponentModel.ISupportInitialize)(this.lcDescription)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.lcRelatedNumber)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.txbDescription.Properties)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.txbRelatedNumber.Properties)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.root)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.layoutControl)).EndInit();
            this.layoutControl.ResumeLayout(false);
            this.ResumeLayout(false);
        }
    }
}
