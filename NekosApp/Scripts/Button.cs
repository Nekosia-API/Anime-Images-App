using System.ComponentModel;
using System.Drawing.Drawing2D;

namespace AnimeImages.Scripts;

[DesignerCategory("Code")]
[ToolboxItem(true)]
public sealed class RjButton : Button
{
	private Color _borderColor = Color.PaleVioletRed;
	private int _borderRadius;
	private int _borderSize;

	public RjButton()
	{
		FlatStyle = FlatStyle.Flat;
		FlatAppearance.BorderSize = 0;
		Size = new Size(150, 40);
		BackColor = Color.MediumSlateBlue;
		ForeColor = Color.White;
		Resize += Button_Resize;
	}

	[Category("RJ Button")]
	[DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
	public int BorderSize
	{
		get => _borderSize;
		set
		{
			_borderSize = value;
			Invalidate();
		}
	}

	[Category("RJ Button")]
	[DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
	public int BorderRadius
	{
		get => _borderRadius;
		set
		{
			_borderRadius = value;
			Invalidate();
		}
	}

	[Category("RJ Button")]
	[DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
	public Color BorderColor
	{
		get => _borderColor;
		set
		{
			_borderColor = value;
			Invalidate();
		}
	}

	[Category("RJ Button")]
	[DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
	public Color BackgroundColor
	{
		get => BackColor;
		set => BackColor = value;
	}

	[Category("RJ Button")]
	[DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
	public Color TextColor
	{
		get => ForeColor;
		set => ForeColor = value;
	}

	private static GraphicsPath GetFigurePath(Rectangle rect, int radius)
	{
		GraphicsPath path = new();
		var curveSize = radius * 1.8f;

		path.StartFigure();
		path.AddArc(rect.X, rect.Y, curveSize, curveSize, 180, 90);
		path.AddArc(rect.Right - curveSize, rect.Y, curveSize, curveSize, 270, 90);
		path.AddArc(rect.Right - curveSize, rect.Bottom - curveSize, curveSize, curveSize, 0, 90);
		path.AddArc(rect.X, rect.Bottom - curveSize, curveSize, curveSize, 90, 90);
		path.CloseFigure();

		return path;
	}

	protected override void OnPaint(PaintEventArgs e)
	{
		base.OnPaint(e);
		if (LicenseManager.UsageMode == LicenseUsageMode.Designtime) return;

		Rectangle rectSurface = ClientRectangle;
		Rectangle rectBorder = Rectangle.Inflate(rectSurface, -_borderSize, -_borderSize);
		var smoothSize = _borderSize > 0 ? _borderSize : 2;
		var adjustedRadius = Math.Max(0, _borderRadius - _borderSize);

		e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;

		if (_borderRadius > 2)
		{
			using GraphicsPath pathSurface = GetFigurePath(rectSurface, _borderRadius);
			using GraphicsPath pathBorder = GetFigurePath(rectBorder, adjustedRadius);
			using Pen penSurface = new(Parent?.BackColor ?? Color.Transparent, smoothSize);
			using Pen penBorder = new(_borderColor, _borderSize);

			Region = new Region(pathSurface);
			e.Graphics.DrawPath(penSurface, pathSurface);
			if (_borderSize >= 1)
				e.Graphics.DrawPath(penBorder, pathBorder);
		}
		else
		{
			Region = new Region(rectSurface);
			if (_borderSize < 1) return;

			using Pen penBorder = new(_borderColor, _borderSize);
			penBorder.Alignment = PenAlignment.Inset;
			e.Graphics.DrawRectangle(penBorder, 0, 0, Width - 1, Height - 1);
		}
	}

	protected override void OnHandleCreated(EventArgs e)
	{
		base.OnHandleCreated(e);
		if (Parent != null)
			Parent.BackColorChanged += (_, _) => Invalidate();
	}

	private void Button_Resize(object? sender, EventArgs e)
	{
		_borderRadius = Math.Min(_borderRadius, Height);
	}
}

// Source: https://github.com/RJCodeAdvance/Custom-Button-WinForm/blob/main/RJButton.cs
