namespace AnimeImages.Forms
{
	partial class UpdatedWindow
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
			pictureBox1 = new PictureBox();
			label1 = new Label();
			label2 = new Label();
			((System.ComponentModel.ISupportInitialize)pictureBox1).BeginInit();
			SuspendLayout();
			// 
			// pictureBox1
			// 
			pictureBox1.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left;
			pictureBox1.Location = new Point(12, 12);
			pictureBox1.Name = "pictureBox1";
			pictureBox1.Size = new Size(200, 200);
			pictureBox1.TabIndex = 0;
			pictureBox1.TabStop = false;
			// 
			// label1
			// 
			label1.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left;
			label1.AutoSize = true;
			label1.BackColor = Color.Transparent;
			label1.Font = new Font("Segoe UI", 15.75F, FontStyle.Regular, GraphicsUnit.Point, 238);
			label1.ForeColor = Color.White;
			label1.Location = new Point(224, 66);
			label1.Name = "label1";
			label1.Size = new Size(207, 30);
			label1.TabIndex = 1;
			label1.Text = "Successfully updated";
			// 
			// label2
			// 
			label2.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left;
			label2.AutoSize = true;
			label2.BackColor = Color.Transparent;
			label2.Font = new Font("Segoe UI", 11.25F, FontStyle.Regular, GraphicsUnit.Point, 238);
			label2.ForeColor = Color.White;
			label2.Location = new Point(224, 104);
			label2.Name = "label2";
			label2.Size = new Size(504, 60);
			label2.TabIndex = 2;
			label2.Text = "The application has been successfully updated to the latest version {0}.\r\nYou can find the list of changes on the product page in the Microsoft Store.\r\nEnjoy!";
			// 
			// UpdatedWindow
			// 
			AutoScaleDimensions = new SizeF(96F, 96F);
			AutoScaleMode = AutoScaleMode.Dpi;
			BackColor = Color.FromArgb(5, 5, 5);
			ClientSize = new Size(788, 224);
			Controls.Add(label2);
			Controls.Add(label1);
			Controls.Add(pictureBox1);
			DoubleBuffered = true;
			FormBorderStyle = FormBorderStyle.FixedDialog;
			Name = "UpdatedWindow";
			ShowIcon = false;
			StartPosition = FormStartPosition.CenterScreen;
			Text = "Update";
			((System.ComponentModel.ISupportInitialize)pictureBox1).EndInit();
			ResumeLayout(false);
			PerformLayout();
		}

		#endregion

		private PictureBox pictureBox1;
		private Label label1;
		private Label label2;
	}
}