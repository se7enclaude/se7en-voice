using System.Globalization;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace Se7enVoice.Controls;

/// <summary>Propriétés attachées utilisées par les gabarits du thème (icône d'un bouton, sous-titre d'un module, libellé en capitales).</summary>
public static class Ui
{
    /// <summary>Glyphe Segoe Fluent Icons affiché devant le texte.</summary>
    public static readonly DependencyProperty IconProperty =
        DependencyProperty.RegisterAttached("Icon", typeof(string), typeof(Ui), new PropertyMetadata(""));
    public static string GetIcon(DependencyObject o) => (string)o.GetValue(IconProperty);
    public static void SetIcon(DependencyObject o, string v) => o.SetValue(IconProperty, v);

    /// <summary>Sous-titre d'un module (sous le titre, en gris).</summary>
    public static readonly DependencyProperty SubtitleProperty =
        DependencyProperty.RegisterAttached("Subtitle", typeof(string), typeof(Ui), new PropertyMetadata(""));
    public static string GetSubtitle(DependencyObject o) => (string)o.GetValue(SubtitleProperty);
    public static void SetSubtitle(DependencyObject o, string v) => o.SetValue(SubtitleProperty, v);

    /// <summary>Texte d'un TextBlock en capitales espacées : &lt;TextBlock c:Ui.Caps="Table de mixage" /&gt;.</summary>
    public static readonly DependencyProperty CapsProperty =
        DependencyProperty.RegisterAttached("Caps", typeof(string), typeof(Ui), new PropertyMetadata("", (o, e) =>
        {
            if (o is TextBlock t) t.Text = Caps.Space((string)e.NewValue);
        }));
    public static string GetCaps(DependencyObject o) => (string)o.GetValue(CapsProperty);
    public static void SetCaps(DependencyObject o, string v) => o.SetValue(CapsProperty, v);

    /// <summary>Couleur de l'ombre pleine sous une touche (le « 0 3px 0 » des boutons de la console).</summary>
    public static readonly DependencyProperty KeyShadowProperty =
        DependencyProperty.RegisterAttached("KeyShadow", typeof(Brush), typeof(Ui), new PropertyMetadata(Brushes.Transparent));
    public static Brush GetKeyShadow(DependencyObject o) => (Brush)o.GetValue(KeyShadowProperty);
    public static void SetKeyShadow(DependencyObject o, Brush v) => o.SetValue(KeyShadowProperty, v);

    /// <summary>
    /// Focus façon console : l'élément grossit un peu (ex. 1.04) au survol ou quand il a le focus clavier.
    /// Animation sur une ScaleTransform seulement (rendu GPU, 60 i/s), coupée si Windows demande moins d'animations.
    /// </summary>
    public static readonly DependencyProperty LiftProperty =
        DependencyProperty.RegisterAttached("Lift", typeof(double), typeof(Ui), new PropertyMetadata(0.0, OnLiftChanged));
    public static double GetLift(DependencyObject o) => (double)o.GetValue(LiftProperty);
    public static void SetLift(DependencyObject o, double v) => o.SetValue(LiftProperty, v);

    private static void OnLiftChanged(DependencyObject o, DependencyPropertyChangedEventArgs e)
    {
        if (o is not FrameworkElement el || (double)e.OldValue > 0) return;
        el.RenderTransformOrigin = new Point(0.5, 0.5);
        el.RenderTransform = new ScaleTransform(1, 1);
        el.MouseEnter += (_, _) => Lift(el);
        el.MouseLeave += (_, _) => Lift(el);
        el.IsKeyboardFocusWithinChanged += (_, _) => Lift(el);
    }

    private static void Lift(FrameworkElement el)
    {
        if (el.RenderTransform is not ScaleTransform st || st.IsFrozen) return;
        bool on = el.IsMouseOver || (el.IsKeyboardFocusWithin && FocusFromKeyboard);
        double to = on ? GetLift(el) : 1.0;
        if (!Motion)
        {
            st.BeginAnimation(ScaleTransform.ScaleXProperty, null);
            st.BeginAnimation(ScaleTransform.ScaleYProperty, null);
            st.ScaleX = st.ScaleY = to;
            return;
        }
        var anim = new DoubleAnimation(to, TimeSpan.FromMilliseconds(on ? 260 : 180))
        {
            EasingFunction = on ? SpringEase : OutEase,
        };
        st.BeginAnimation(ScaleTransform.ScaleXProperty, anim);
        st.BeginAnimation(ScaleTransform.ScaleYProperty, anim);
    }

    /// <summary>Le dernier geste vient-il du clavier ? (comme :focus-visible : pas de « focus » grossi après un clic).</summary>
    public static bool FocusFromKeyboard { get; set; }

    /// <summary>Faux si Windows demande de réduire les animations (prefers-reduced-motion).</summary>
    public static bool Motion => SystemParameters.ClientAreaAnimation;

    private static readonly IEasingFunction OutEase = Freeze(new CubicEase { EasingMode = EasingMode.EaseOut });
    private static readonly IEasingFunction SpringEase = Freeze(new BackEase { EasingMode = EasingMode.EaseOut, Amplitude = 0.45 });
    private static IEasingFunction Freeze<T>(T f) where T : Freezable, IEasingFunction { f.Freeze(); return f; }

    /// <summary>Transition d'écran de la console : glissé de 28 px + fondu, 300 ms.</summary>
    public static void SlideIn(FrameworkElement page, double dx = 28)
    {
        if (!Motion) { page.Opacity = 1; page.RenderTransform = Transform.Identity; return; }
        var tt = new TranslateTransform(dx, 0);
        page.RenderTransform = tt;
        var d = TimeSpan.FromMilliseconds(300);
        tt.BeginAnimation(TranslateTransform.XProperty, new DoubleAnimation(dx, 0, d) { EasingFunction = OutEase });
        page.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(220)) { EasingFunction = OutEase });
    }
}

/// <summary>
/// Capitales espacées (tracking .16em du design). WPF n'a pas d'espacement des lettres :
/// on glisse une espace ultrafine (U+200A) entre chaque caractère.
/// </summary>
public sealed class Caps : IValueConverter
{
    public static Caps Instance { get; } = new();

    public static string Space(string? s)
    {
        if (string.IsNullOrEmpty(s)) return "";
        var up = s.ToUpper(CultureInfo.GetCultureInfo("fr-FR"));
        var sb = new StringBuilder(up.Length * 2);
        for (int i = 0; i < up.Length; i++)
        {
            if (i > 0 && up[i] != ' ' && up[i - 1] != ' ') sb.Append(' ');
            sb.Append(up[i] == ' ' ? " " : up[i].ToString());
        }
        return sb.ToString();
    }

    /// <summary>ConverterParameter="tight" : capitales sans espacement, pour les libellés étroits (noms de tranches).</summary>
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) =>
        value is not string s ? value : parameter as string == "tight" ? s.ToUpper(CultureInfo.GetCultureInfo("fr-FR")) : Space(s);

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => throw new NotSupportedException();
}

/// <summary>
/// Rayon « pilule » = moitié de la hauteur. WPF ne borne pas les rayons trop grands (999 donne un ovale),
/// on le calcule donc à partir de la hauteur réelle.
/// </summary>
public sealed class PillRadius : IValueConverter
{
    public static PillRadius Instance { get; } = new();

    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) =>
        new CornerRadius(value is double h && h > 0 ? h / 2 : 0);

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => throw new NotSupportedException();
}

/// <summary>Cadre HUD : coins coupés à 45° (haut gauche, bas droit) et filet blanc fin. Réservé aux dialogues et diagnostics.</summary>
public sealed class HudFrame : Decorator
{
    public static readonly DependencyProperty ChamferProperty = Ink.Dp<HudFrame, double>(nameof(Chamfer), 18);
    public static readonly DependencyProperty FillProperty = Ink.Dp<HudFrame, Brush?>(nameof(Fill), null);
    public static readonly DependencyProperty StrokeProperty = Ink.Dp<HudFrame, Brush?>(nameof(Stroke), null);
    public static readonly DependencyProperty PaddingProperty = DependencyProperty.Register(nameof(Padding), typeof(Thickness), typeof(HudFrame),
        new FrameworkPropertyMetadata(new Thickness(20), FrameworkPropertyMetadataOptions.AffectsMeasure));

    public double Chamfer { get => (double)GetValue(ChamferProperty); set => SetValue(ChamferProperty, value); }
    public Brush? Fill { get => (Brush?)GetValue(FillProperty); set => SetValue(FillProperty, value); }
    public Brush? Stroke { get => (Brush?)GetValue(StrokeProperty); set => SetValue(StrokeProperty, value); }
    public Thickness Padding { get => (Thickness)GetValue(PaddingProperty); set => SetValue(PaddingProperty, value); }

    protected override Size MeasureOverride(Size constraint)
    {
        var p = Padding;
        var inner = new Size(Math.Max(0, constraint.Width - p.Left - p.Right), Math.Max(0, constraint.Height - p.Top - p.Bottom));
        Child?.Measure(inner);
        var d = Child?.DesiredSize ?? default;
        return new Size(d.Width + p.Left + p.Right, d.Height + p.Top + p.Bottom);
    }

    protected override Size ArrangeOverride(Size size)
    {
        var p = Padding;
        Child?.Arrange(new Rect(p.Left, p.Top, Math.Max(0, size.Width - p.Left - p.Right), Math.Max(0, size.Height - p.Top - p.Bottom)));
        return size;
    }

    protected override void OnRender(DrawingContext dc)
    {
        // DA console : coque arrondie (Chamfer = rayon), ombre portée douce, reflet 1 px en haut.
        double w = ActualWidth, h = ActualHeight, r = Math.Min(Chamfer + 4, Math.Min(w, h) / 3);
        if (w <= 0 || h <= 0) return;
        var outer = new Rect(0.5, 0.5, w - 1, h - 1);
        if (Fill != null) dc.DrawRoundedRectangle(Shadow, null, new Rect(0, 6, w, h), r, r);
        dc.DrawRoundedRectangle(Fill, Stroke is null ? null : new Pen(Stroke, 1), outer, r, r);
        dc.DrawLine(Sheen, new Point(r, 1.5), new Point(w - r, 1.5));
    }

    private static readonly Brush Shadow = Ink.Freeze(new SolidColorBrush(Color.FromArgb(0x8C, 0, 0, 0)));
    private static readonly Pen Sheen = Ink.FreezePen(new Pen(new SolidColorBrush(Color.FromArgb(0x1A, 0xFF, 0xFF, 0xFF)), 1));
}
