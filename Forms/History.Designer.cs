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
				listView1.BackColor = Color.Black;
				listView1.Columns.AddRange(new ColumnHeader[] { favicon, date, title });
				listView1.Dock = DockStyle.Fill;
				listView1.ForeColor = Color.White;
				listView1.Location = new Point(0, 0);
				listView1.Name = "listView1";
				listView1.Size = new Size(800, 450);
				listView1.SmallImageList = imageList1;
				listView1.TabIndex = 0;
				listView1.UseCompatibleStateImageBehavior = false;
				listView1.View = View.Details;
				listView1.MouseDoubleClick += History_MouseDoubleClick;
				// 
				// favicon
				// 
				favicon.Text = "Favicon";
				// 
				// date
				// 
				date.Text = "Date";
				date.Width = 140;
				// 
				// title
				// 
				title.Text = "Title";
				title.Width = 450;
				// 
				// History
				// 
				AutoScaleDimensions = new SizeF(7F, 15F);
				AutoScaleMode = AutoScaleMode.Font;
				ClientSize = new Size(800, 450);
				Controls.Add(listView1);
				Name = "History";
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