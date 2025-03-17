namespace AnimeImages.Forms
{
	partial class Settings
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
			System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(Settings));
			checkBox1 = new CheckBox();
			comboBox1 = new ComboBox();
			label1 = new Label();
			label2 = new Label();
			rjButton1 = new RjButton();
			label3 = new Label();
			rjButton2 = new RjButton();
			rjButton3 = new RjButton();
			SuspendLayout();
			// 
			// checkBox1
			// 
			resources.ApplyResources(checkBox1, "checkBox1");
			checkBox1.BackColor = Color.Transparent;
			checkBox1.ForeColor = Color.White;
			checkBox1.Name = "checkBox1";
			checkBox1.UseVisualStyleBackColor = false;
			checkBox1.CheckedChanged += CompressedImages_CheckedChanged;
			// 
			// comboBox1
			// 
			comboBox1.BackColor = SystemColors.MenuText;
			comboBox1.DropDownStyle = ComboBoxStyle.DropDownList;
			comboBox1.ForeColor = Color.White;
			comboBox1.FormattingEnabled = true;
			comboBox1.Items.AddRange(new object[] { resources.GetString("comboBox1.Items"), resources.GetString("comboBox1.Items1"), resources.GetString("comboBox1.Items2") });
			resources.ApplyResources(comboBox1, "comboBox1");
			comboBox1.Name = "comboBox1";
			comboBox1.SelectedIndexChanged += SessionType_SelectedIndexChanged;
			// 
			// label1
			// 
			label1.BackColor = Color.Transparent;
			label1.ForeColor = Color.White;
			resources.ApplyResources(label1, "label1");
			label1.Name = "label1";
			// 
			// label2
			// 
			resources.ApplyResources(label2, "label2");
			label2.BackColor = Color.Transparent;
			label2.ForeColor = Color.White;
			label2.Name = "label2";
			// 
			// rjButton1
			// 
			rjButton1.BackColor = Color.MediumSlateBlue;
			rjButton1.BackgroundColor = Color.MediumSlateBlue;
			rjButton1.BorderColor = Color.PaleVioletRed;
			rjButton1.BorderRadius = 0;
			rjButton1.BorderSize = 0;
			rjButton1.Cursor = Cursors.Hand;
			rjButton1.FlatAppearance.BorderSize = 0;
			resources.ApplyResources(rjButton1, "rjButton1");
			rjButton1.ForeColor = Color.White;
			rjButton1.Name = "rjButton1";
			rjButton1.TextColor = Color.White;
			rjButton1.UseVisualStyleBackColor = false;
			rjButton1.Click += ClearBrowserCache_Click;
			// 
			// label3
			// 
			label3.BackColor = Color.Transparent;
			label3.ForeColor = Color.White;
			resources.ApplyResources(label3, "label3");
			label3.Name = "label3";
			// 
			// rjButton2
			// 
			rjButton2.BackColor = Color.MediumSlateBlue;
			rjButton2.BackgroundColor = Color.MediumSlateBlue;
			rjButton2.BorderColor = Color.PaleVioletRed;
			rjButton2.BorderRadius = 0;
			rjButton2.BorderSize = 0;
			rjButton2.Cursor = Cursors.Hand;
			rjButton2.FlatAppearance.BorderSize = 0;
			resources.ApplyResources(rjButton2, "rjButton2");
			rjButton2.ForeColor = Color.White;
			rjButton2.Name = "rjButton2";
			rjButton2.TextColor = Color.White;
			rjButton2.UseVisualStyleBackColor = false;
			rjButton2.Click += DeleteFavicons_Click;
			// 
			// rjButton3
			// 
			rjButton3.BackColor = Color.MediumSlateBlue;
			rjButton3.BackgroundColor = Color.MediumSlateBlue;
			rjButton3.BorderColor = Color.PaleVioletRed;
			rjButton3.BorderRadius = 0;
			rjButton3.BorderSize = 0;
			rjButton3.Cursor = Cursors.Hand;
			rjButton3.FlatAppearance.BorderSize = 0;
			resources.ApplyResources(rjButton3, "rjButton3");
			rjButton3.ForeColor = Color.White;
			rjButton3.Name = "rjButton3";
			rjButton3.TextColor = Color.White;
			rjButton3.UseVisualStyleBackColor = false;
			rjButton3.Click += Clear_History;
			// 
			// Settings
			// 
			resources.ApplyResources(this, "$this");
			AutoScaleMode = AutoScaleMode.Dpi;
			BackColor = Color.Black;
			Controls.Add(rjButton3);
			Controls.Add(rjButton2);
			Controls.Add(label3);
			Controls.Add(rjButton1);
			Controls.Add(label2);
			Controls.Add(label1);
			Controls.Add(comboBox1);
			Controls.Add(checkBox1);
			FormBorderStyle = FormBorderStyle.FixedSingle;
			MaximizeBox = false;
			Name = "Settings";
			ShowIcon = false;
			ResumeLayout(false);
			PerformLayout();
		}

		#endregion

		private CheckBox checkBox1;
		private ComboBox comboBox1;
		private Label label1;
		private Label label2;
		private RjButton rjButton1;
		private Label label3;
		private RjButton rjButton2;
		private RjButton rjButton3;
	}
}
