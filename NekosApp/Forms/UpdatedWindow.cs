namespace AnimeImages.Forms;

internal partial class UpdatedWindow : Form
{
	internal UpdatedWindow()
	{
		InitializeComponent();
		LoadImage();

		Program.Logger.Info("Update window displayed to user");
	}

	private void LoadImage()
	{
		try
		{
			var imagePath = Path.Combine(Application.StartupPath, "assets", "256.jpg");
			if (File.Exists(imagePath))
			{
				pictureBox1.Image = Image.FromFile(imagePath);
				pictureBox1.SizeMode = PictureBoxSizeMode.Zoom;
			}
			else
			{
				Program.Logger.Warn($"Update window image not found: {imagePath}");
			}
		}
		catch (Exception ex)
		{
			Program.Logger.Error(ex, "Failed to load update window image");
			MessageBox.Show($"Error loading image: {ex.Message}", Resources.Error, MessageBoxButtons.OK, MessageBoxIcon.Error);
		}
	}
}
