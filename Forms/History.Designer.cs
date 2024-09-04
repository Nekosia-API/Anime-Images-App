namespace AnimeImages.Forms
{
	 partial class History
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
				components = new System.ComponentModel.Container();
				imageList1 = new ImageList(components);
				listView1 = new ListView();
				favicon = new ColumnHeader();
				date = new ColumnHeader();
				title = new ColumnHeader();
				SuspendLayout();
				// 
				// imageList1
				// 
				imageList1.ColorDepth = ColorDepth.Depth32Bit;
				imageList1.ImageSize = new Size(16, 16);
				imageList1.TransparentColor = Color.Transparent;
				// 
				// listView1
				// 
				listView1.BackColor = Color.FromArgb(9, 9, 9);
				listView1.Columns.AddRange(new ColumnHeader[] { favicon, date, title });
				listView1.Dock = DockStyle.Fill;
				listView1.ForeColor = Color.White;
				listView1.FullRowSelect = true;
				listView1.Location = new Point(0, 0);
				listView1.Name = "listView1";
				listView1.Size = new Size(539, 584);
				listView1.SmallImageList = imageList1;
				listView1.TabIndex = 0;
				listView1.UseCompatibleStateImageBehavior = false;
				listView1.View = View.Details;
				listView1.DoubleClick += History_DoubleClick;
				// 
				// favicon
				// 
				favicon.Text = "";
				favicon.Width = 28;
				// 
				// date
				// 
				date.Text = "Date";
				date.Width = 125;
				// 
				// title
				// 
				title.Text = "Title";
				title.Width = 360;
				// 
				// History
				// 
				AutoScaleDimensions = new SizeF(96F, 96F);
				AutoScaleMode = AutoScaleMode.Dpi;
				ClientSize = new Size(539, 584);
				Controls.Add(listView1);
				DoubleBuffered = true;
				Name = "History";
				ShowIcon = false;
				StartPosition = FormStartPosition.CenterScreen;
				Text = "History";
				ResumeLayout(false);
		  }

		  #endregion

		  private ImageList imageList1;
		  private ListView listView1;
		  private ColumnHeader favicon;
		  private ColumnHeader date;
		  private ColumnHeader title;
	 }
}
