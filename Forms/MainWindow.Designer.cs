namespace NekoImages.Forms
{
    partial class MainWindow
    {
        /// <summary>
        ///  Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        ///  Clean up any resources being used.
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
		  ///  Required method for Designer support - do not modify
		  ///  the contents of this method with the code editor.
		  /// </summary>
		  private void InitializeComponent()
		  {
				webView21 = new Microsoft.Web.WebView2.WinForms.WebView2();
				rjButton1 = new RjButton();
				rjButton2 = new RjButton();
				rjButton3 = new RjButton();
				((System.ComponentModel.ISupportInitialize)webView21).BeginInit();
				SuspendLayout();
				// 
				// webView21
				// 
				webView21.AllowExternalDrop = true;
				webView21.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
				webView21.BackColor = Color.FromArgb(17, 17, 17);
				webView21.CreationProperties = null;
				webView21.DefaultBackgroundColor = Color.White;
				webView21.ForeColor = Color.White;
				webView21.Location = new Point(0, 0);
				webView21.Name = "webView21";
				webView21.Size = new Size(1290, 924);
				webView21.TabIndex = 0;
				webView21.ZoomFactor = 1D;
				// 
				// rjButton1
				// 
				rjButton1.Anchor = AnchorStyles.Top | AnchorStyles.Right;
				rjButton1.BackColor = Color.MediumSlateBlue;
				rjButton1.BackgroundColor = Color.MediumSlateBlue;
				rjButton1.BorderColor = Color.PaleVioletRed;
				rjButton1.BorderRadius = 5;
				rjButton1.BorderSize = 0;
				rjButton1.FlatAppearance.BorderSize = 0;
				rjButton1.FlatStyle = FlatStyle.Flat;
				rjButton1.ForeColor = Color.White;
				rjButton1.Location = new Point(1296, 12);
				rjButton1.Name = "rjButton1";
				rjButton1.Size = new Size(149, 32);
				rjButton1.TabIndex = 2;
				rjButton1.Text = "Fetch neko";
				rjButton1.TextColor = Color.White;
				rjButton1.UseVisualStyleBackColor = false;
				rjButton1.Click += FetchNeko_Click;
				// 
				// rjButton2
				// 
				rjButton2.Anchor = AnchorStyles.Top | AnchorStyles.Right;
				rjButton2.BackColor = Color.MediumSlateBlue;
				rjButton2.BackgroundColor = Color.MediumSlateBlue;
				rjButton2.BorderColor = Color.PaleVioletRed;
				rjButton2.BorderRadius = 5;
				rjButton2.BorderSize = 0;
				rjButton2.FlatAppearance.BorderSize = 0;
				rjButton2.FlatStyle = FlatStyle.Flat;
				rjButton2.ForeColor = Color.White;
				rjButton2.Location = new Point(1451, 12);
				rjButton2.Name = "rjButton2";
				rjButton2.Size = new Size(149, 32);
				rjButton2.TabIndex = 3;
				rjButton2.Text = "Fetch foxgirl";
				rjButton2.TextColor = Color.White;
				rjButton2.UseVisualStyleBackColor = false;
				rjButton2.Click += FetchFoxGirl_Click;
				// 
				// rjButton3
				// 
				rjButton3.Anchor = AnchorStyles.Top | AnchorStyles.Right;
				rjButton3.BackColor = Color.MediumSlateBlue;
				rjButton3.BackgroundColor = Color.MediumSlateBlue;
				rjButton3.BorderColor = Color.PaleVioletRed;
				rjButton3.BorderRadius = 5;
				rjButton3.BorderSize = 0;
				rjButton3.FlatAppearance.BorderSize = 0;
				rjButton3.FlatStyle = FlatStyle.Flat;
				rjButton3.ForeColor = Color.White;
				rjButton3.Location = new Point(1606, 12);
				rjButton3.Name = "rjButton3";
				rjButton3.Size = new Size(149, 32);
				rjButton3.TabIndex = 4;
				rjButton3.Text = "Fetch nekos";
				rjButton3.TextColor = Color.White;
				rjButton3.UseVisualStyleBackColor = false;
				// 
				// MainWindow
				// 
				AutoScaleDimensions = new SizeF(96F, 96F);
				AutoScaleMode = AutoScaleMode.Dpi;
				BackColor = SystemColors.Desktop;
				ClientSize = new Size(1767, 924);
				Controls.Add(rjButton3);
				Controls.Add(rjButton2);
				Controls.Add(rjButton1);
				Controls.Add(webView21);
				DoubleBuffered = true;
				Name = "MainWindow";
				StartPosition = FormStartPosition.CenterScreen;
				Text = "Cute Neko Images";
				((System.ComponentModel.ISupportInitialize)webView21).EndInit();
				ResumeLayout(false);
		  }

		  #endregion

		  private Microsoft.Web.WebView2.WinForms.WebView2 webView21;
		  private RjButton rjButton1;
		  private RjButton rjButton2;
		  private RjButton rjButton3;
	 }
}
