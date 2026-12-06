using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace ViewDesignerUserControls.Views;

public partial class SimpleCar : UserControl
{
    public static readonly DependencyProperty ImageSourceProperty = DependencyProperty.Register(
        nameof(ImageSource), typeof(ImageSource), typeof(SimpleCar), new PropertyMetadata(null));

    public static readonly DependencyProperty HeadingProperty = DependencyProperty.Register(
        nameof(Heading), typeof(CatoriUCLibrary.Views.CarHeading), typeof(SimpleCar), new PropertyMetadata(CatoriUCLibrary.Views.CarHeading.Right));
    public static readonly DependencyProperty FollowPathDirectionProperty = DependencyProperty.Register(
        nameof(FollowPathDirection), typeof(bool), typeof(SimpleCar), new PropertyMetadata(true));
    public CatoriUCLibrary.Views.CarHeading Heading
    {
        get => (CatoriUCLibrary.Views.CarHeading)GetValue(HeadingProperty);
        set => SetValue(HeadingProperty, value);
    }
    public bool FollowPathDirection
    {
        get => (bool)GetValue(FollowPathDirectionProperty);
        set => SetValue(FollowPathDirectionProperty, value);
    }
    public SimpleCar()
    {
        InitializeComponent();
        ImageSource = new BitmapImage(new Uri("C:/Development/Gaming/Images/Vechicles/CarRed.png", UriKind.Absolute));
    }

    public ImageSource ImageSource
    {
        get => (ImageSource)GetValue(ImageSourceProperty);
        set => SetValue(ImageSourceProperty, value);
    }
}
