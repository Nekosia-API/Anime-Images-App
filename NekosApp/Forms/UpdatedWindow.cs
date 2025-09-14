namespace AnimeImages.Forms;

internal partial class UpdatedWindow : Form
{
	internal UpdatedWindow()
	{
		InitializeComponent();
		LoadImage();

		Program.Logger.Info($"Loaded {Text}");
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
				Program.Logger.Info($"File {imagePath} not found");
			}
		}
		catch (Exception ex)
		{
			Program.Logger.Info(ex);
			MessageBox.Show($"Error loading image: {ex.Message}", Resources.Error, MessageBoxButtons.OK, MessageBoxIcon.Error);
		}
	}
}
