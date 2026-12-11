namespace CeyizTakip.App.Controls;

/// <summary>
/// Altı açık yay biçiminde ilerleme göstergesi (ana sayfadaki "%29 tamamlandı").
/// Renkler XAML'de {toolkit:AppThemeResource ...} ile verilir; böylece açık / koyu temaya uyar.
/// </summary>
public sealed class ProgressArc : GraphicsView, IDrawable
{
    /// <summary>Yayın kapladığı açı (derece). 240° = altta 120°'lik boşluk.</summary>
    private const float SweepDegrees = 240f;
    private const float StartDegrees = 90f + SweepDegrees / 2f;   // sol alt (210°)

    public static readonly BindableProperty ProgressProperty = BindableProperty.Create(
        nameof(Progress), typeof(double), typeof(ProgressArc), 0d, propertyChanged: Redraw);

    public static readonly BindableProperty ArcColorProperty = BindableProperty.Create(
        nameof(ArcColor), typeof(Color), typeof(ProgressArc), Colors.Gray, propertyChanged: Redraw);

    public static readonly BindableProperty TrackColorProperty = BindableProperty.Create(
        nameof(TrackColor), typeof(Color), typeof(ProgressArc), Colors.LightGray, propertyChanged: Redraw);

    public static readonly BindableProperty ThicknessProperty = BindableProperty.Create(
        nameof(Thickness), typeof(float), typeof(ProgressArc), 18f, propertyChanged: Redraw);

    public ProgressArc()
    {
        Drawable = this;
        BackgroundColor = Colors.Transparent;
    }

    /// <summary>0–1 arası oran.</summary>
    public double Progress
    {
        get => (double)GetValue(ProgressProperty);
        set => SetValue(ProgressProperty, value);
    }

    public Color ArcColor
    {
        get => (Color)GetValue(ArcColorProperty);
        set => SetValue(ArcColorProperty, value);
    }

    public Color TrackColor
    {
        get => (Color)GetValue(TrackColorProperty);
        set => SetValue(TrackColorProperty, value);
    }

    public float Thickness
    {
        get => (float)GetValue(ThicknessProperty);
        set => SetValue(ThicknessProperty, value);
    }

    public void Draw(ICanvas canvas, RectF dirtyRect)
    {
        float inset = Thickness / 2f;
        float size = Math.Min(dirtyRect.Width, dirtyRect.Height) - Thickness;
        if (size <= 0) return;

        float x = dirtyRect.Center.X - size / 2f;
        float y = inset;

        canvas.StrokeSize = Thickness;
        canvas.StrokeLineCap = LineCap.Round;

        // Arka iz: tam yay
        canvas.StrokeColor = TrackColor;
        canvas.DrawArc(x, y, size, size, StartDegrees, StartDegrees - SweepDegrees, clockwise: true, closed: false);

        // İlerleme
        float progress = (float)Math.Clamp(Progress, 0d, 1d);
        if (progress <= 0f) return;

        canvas.StrokeColor = ArcColor;
        canvas.DrawArc(x, y, size, size, StartDegrees, StartDegrees - SweepDegrees * progress, clockwise: true, closed: false);
    }

    private static void Redraw(BindableObject bindable, object oldValue, object newValue)
        => ((ProgressArc)bindable).Invalidate();
}
