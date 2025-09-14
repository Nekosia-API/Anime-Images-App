namespace AnimeImages.Forms
{
	partial class SettingsWindow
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
			var resources = new System.ComponentModel.ComponentResourceManager(typeof(SettingsWindow));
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
			checkBox1.AutoSize = true;
			checkBox1.BackColor = Color.Transparent;
			checkBox1.ForeColor = Color.White;
			checkBox1.Location = new Point(12, 99);
			checkBox1.Name = "checkBox1";
			checkBox1.Size = new Size(547, 19);
			checkBox1.TabIndex = 0;
			checkBox1.Text = "Do you want to receive compressed images? Check this box if you have a slow internet connection.";
			checkBox1.UseVisualStyleBackColor = false;
			checkBox1.CheckedChanged += CompressedImages_CheckedChanged;
			// 
			// comboBox1
			// 
			comboBox1.Anchor = AnchorStyles.Top | AnchorStyles.Right;
			comboBox1.BackColor = SystemColors.MenuText;
			comboBox1.DropDownStyle = ComboBoxStyle.DropDownList;
			comboBox1.ForeColor = Color.White;
			comboBox1.FormattingEnabled = true;
			comboBox1.Items.AddRange(new object[] { "Without", "by ID (default)", "by IP address" });
			comboBox1.Location = new Point(473, 9);
			comboBox1.Name = "comboBox1";
			comboBox1.Size = new Size(174, 23);
			comboBox1.TabIndex = 1;
			comboBox1.SelectedIndexChanged += SessionType_SelectedIndexChanged;
			// 
			// label1
			// 
			label1.BackColor = Color.Transparent;
			label1.ForeColor = Color.White;
			label1.Location = new Point(12, 9);
			label1.Name = "label1";
			label1.Size = new Size(459, 23);
			label1.TabIndex = 2;
			label1.Text = "Session type to prevent the repetition of the same images frequently:";
			label1.TextAlign = ContentAlignment.MiddleLeft;
			// 
			// label2
			// 
			label2.AutoSize = true;
			label2.BackColor = Color.Transparent;
			label2.ForeColor = Color.White;
			label2.Location = new Point(12, 39);
			label2.Name = "label2";
			label2.Size = new Size(502, 45);
			label2.TabIndex = 3;
			label2.Text = resources.GetString("label2.Text");
			// 
			// rjButton1
			// 
			rjButton1.Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
			rjButton1.BackColor = Color.MediumSlateBlue;
			rjButton1.BackgroundColor = Color.MediumSlateBlue;
			rjButton1.BorderColor = Color.PaleVioletRed;
			rjButton1.BorderRadius = 0;
			rjButton1.BorderSize = 0;
			rjButton1.Cursor = Cursors.Hand;
			rjButton1.FlatAppearance.BorderSize = 0;
			rjButton1.FlatStyle = FlatStyle.Flat;
			rjButton1.ForeColor = Color.White;
			rjButton1.Location = new Point(12, 197);
			rjButton1.Name = "rjButton1";
			rjButton1.Size = new Size(150, 29);
			rjButton1.TabIndex = 4;
			rjButton1.Text = "Clear browser cache";
			rjButton1.TextColor = Color.White;
			rjButton1.UseVisualStyleBackColor = false;
			rjButton1.Click += ClearBrowserCache_Click;
			// 
			// label3
			// 
			label3.Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
			label3.BackColor = Color.Transparent;
			label3.ForeColor = Color.White;
			label3.Location = new Point(12, 140);
			label3.Name = "label3";
			label3.Size = new Size(635, 51);
			label3.TabIndex = 5;
			label3.Text = "Log";
			label3.TextAlign = ContentAlignment.BottomLeft;
			label3.Visible = false;
			// 
			// rjButton2
			// 
			rjButton2.Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
			rjButton2.BackColor = Color.MediumSlateBlue;
			rjButton2.BackgroundColor = Color.MediumSlateBlue;
			rjButton2.BorderColor = Color.PaleVioletRed;
			rjButton2.BorderRadius = 0;
			rjButton2.BorderSize = 0;
			rjButton2.Cursor = Cursors.Hand;
			rjButton2.FlatAppearance.BorderSize = 0;
			rjButton2.FlatStyle = FlatStyle.Flat;
			rjButton2.ForeColor = Color.White;
			rjButton2.Location = new Point(168, 197);
			rjButton2.Name = "rjButton2";
			rjButton2.Size = new Size(175, 29);
			rjButton2.TabIndex = 6;
			rjButton2.Text = "Delete downloaded favicons";
			rjButton2.TextColor = Color.White;
			rjButton2.UseVisualStyleBackColor = false;
			rjButton2.Click += DeleteFavicons_Click;
			// 
			// rjButton3
			// 
			rjButton3.Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
			rjButton3.BackColor = Color.MediumSlateBlue;
			rjButton3.BackgroundColor = Color.MediumSlateBlue;
			rjButton3.BorderColor = Color.PaleVioletRed;
			rjButton3.BorderRadius = 0;
			rjButton3.BorderSize = 0;
			rjButton3.Cursor = Cursors.Hand;
			rjButton3.FlatAppearance.BorderSize = 0;
			rjButton3.FlatStyle = FlatStyle.Flat;
			rjButton3.ForeColor = Color.White;
			rjButton3.Location = new Point(349, 197);
			rjButton3.Name = "rjButton3";
			rjButton3.Size = new Size(122, 29);
			rjButton3.TabIndex = 7;
			rjButton3.Text = "Clear history";
			rjButton3.TextColor = Color.White;
			rjButton3.UseVisualStyleBackColor = false;
			rjButton3.Click += Clear_History;
			// 
			// Settings
			// 
			AutoScaleDimensions = new SizeF(96F, 96F);
			AutoScaleMode = AutoScaleMode.Dpi;
			BackColor = Color.Black;
			ClientSize = new Size(659, 238);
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
			StartPosition = FormStartPosition.CenterScreen;
			Text = "Settings";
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
